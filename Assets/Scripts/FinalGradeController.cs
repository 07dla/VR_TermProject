using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public sealed class FinalGradeController : MonoBehaviour
{
    private RectTransform stamp;
    private float stampTime;
    private Camera playerCamera;
    private Transform assistant;
    private bool transcriptShown;
    private RectTransform paper;
    private Vector2 paperHome;
    private float revealTime;
    private bool impactPlayed;
    private GameObject interactionPanel;
    private TextMeshProUGUI interactionPrompt;
    private Transform speechBubble;

    private void Start()
    {
        HideProfessorMissionHud();
        playerCamera = Camera.main;
        BindScoreCharacter();
        CreateSpeechBubble();
        CreateInteractionPrompt();
    }

    private static void HideProfessorMissionHud()
    {
        foreach (MissionHUD hud in FindObjectsByType<MissionHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (Canvas canvas in hud.GetComponentsInChildren<Canvas>(true))
                canvas.enabled = false;
    }

    private void BindScoreCharacter()
    {
        GameObject scoreChar = GameObject.Find("Score_Charac");
        if (scoreChar != null)
        {
            assistant = scoreChar.transform;
            return;
        }

        GameObject existing = GameObject.Find("학과 조교 NPC");
        if (existing != null)
            assistant = existing.transform;
    }

    private void CreateSpeechBubble()
    {
        if (assistant == null) return;

        GameObject bubbleObj = new GameObject("Assistant speech bubble", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        bubbleObj.transform.SetParent(assistant, false);
        bubbleObj.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        bubbleObj.transform.localScale = Vector3.one * 0.0022f;

        Canvas canvas = bubbleObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        RectTransform rootRect = bubbleObj.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(600f, 150f);

        TMP_FontAsset font = MissionHUD.Instance != null && MissionHUD.Instance.koreanFont != null
            ? MissionHUD.Instance.koreanFont : TMP_Settings.defaultFontAsset;

        MakePanel(bubbleObj.transform, "Bubble border", new Color32(255, 225, 170, 255), Vector2.zero, new Vector2(588f, 138f));
        MakePanel(bubbleObj.transform, "Bubble bg", new Color32(14, 29, 43, 242), Vector2.zero, new Vector2(578f, 128f));

        MakeLabel(bubbleObj.transform, "Bubble text", "최종 성적표를 받고싶다면\n나에게로 오세요!", 31,
            new Color32(255, 245, 220, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(550f, 114f), font, TextAlignmentOptions.Center);

        speechBubble = bubbleObj.transform;
    }

    private void Update()
    {
        if (speechBubble != null && speechBubble.gameObject.activeSelf && playerCamera != null)
        {
            Vector3 lookDir = speechBubble.position - playerCamera.transform.position;
            lookDir.y = 0f;
            if (lookDir.sqrMagnitude > 0.001f)
                speechBubble.rotation = Quaternion.LookRotation(lookDir);
        }

        bool vrInteractPressed = PlayerMove.IsVRInteractPressed();
        bool vrConfirmPressed = PlayerMove.IsVRConfirmPressed();

        if (!transcriptShown)
        {
            bool near = playerCamera != null && assistant != null && Vector3.Distance(playerCamera.transform.position, assistant.position) < 3.2f;

            if (speechBubble != null)
                speechBubble.gameObject.SetActive(!near);

            if (interactionPanel != null)
            {
                interactionPanel.SetActive(near);
                if (near && interactionPrompt != null)
                    interactionPrompt.text = "[E / B]을 눌러 최종 성적표를 수령하세요.";
            }

            if (near && (Keyboard.current?.eKey.wasPressedThisFrame == true || vrInteractPressed))
            {
                transcriptShown = true;
                if (interactionPanel != null) interactionPanel.SetActive(false);
                if (speechBubble != null) speechBubble.gameObject.SetActive(false);
                BuildTranscript();
            }
        }
        else
        {
            bool enterPressed = (Keyboard.current != null &&
                (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)) || vrConfirmPressed;

            if (enterPressed && stampTime > 0.45f)
            {
                StartNewSemester();
                return;
            }
        }

        if (stamp != null)
        {
            revealTime += Time.unscaledDeltaTime;
            if (paper != null)
            {
                float paperT = Mathf.Clamp01(revealTime / 0.62f);
                float paperEase = 1f - Mathf.Pow(1f - paperT, 3f);
                paper.anchoredPosition = Vector2.Lerp(new Vector2(0f, 1350f), paperHome, paperEase);
            }
            if (revealTime >= 0.32f)
            {
                stampTime += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(stampTime / 0.42f);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                float bounce = t < 0.78f ? 1f + Mathf.Sin(t * Mathf.PI / 0.78f) * 0.13f : 1f;
                stamp.localScale = Vector3.one * Mathf.Lerp(3.2f, 1f, eased) * bounce;
                stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-24f, 8f, eased));
                CanvasGroup stampGroup = stamp.GetComponent<CanvasGroup>();
                if (stampGroup != null) stampGroup.alpha = Mathf.Clamp01(t * 2.6f);
                if (!impactPlayed && t >= 0.28f)
                {
                    impactPlayed = true;
                    MissionHUD.Instance?.Feedback("쾅! 최종 성적이 확정되었습니다.", true);
                }
                if (paper != null && t < 1f)
                {
                    float shake = (1f - t) * 10f;
                    paper.anchoredPosition = paperHome + Random.insideUnitCircle * shake;
                }
            }
        }
    }

    private void CreateInteractionPrompt()
    {
        GameObject canvasObject = new GameObject("Ending · interaction prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        interactionPanel = MakePanel(canvasObject.transform, "Prompt plate", new Color32(14, 29, 43, 238), new Vector2(0, 72), new Vector2(820, 78)).gameObject;
        TMP_FontAsset font = MissionHUD.Instance != null && MissionHUD.Instance.koreanFont != null
            ? MissionHUD.Instance.koreanFont : TMP_Settings.defaultFontAsset;
        interactionPrompt = MakeLabel(interactionPanel.transform, "Prompt text", "[E / 컨트롤러 버튼]을 눌러 최종 성적표를 수령하세요.", 26,
            new Color32(255, 225, 170, 255), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero,
            new Vector2(790, 68), font, TextAlignmentOptions.Center);
        interactionPanel.SetActive(false);
    }

    private void BuildTranscript()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        GameObject canvasObject = new GameObject("Final transcript overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        TMP_FontAsset font = MissionHUD.Instance != null ? MissionHUD.Instance.koreanFont : TMP_Settings.defaultFontAsset;
        bool complete = GameProgress.AllComplete;
        string grade = complete ? GameProgress.Grade : "미완료";
        string score = complete
            ? GameProgress.TotalScore + " / 300    ·    평점 " + GameProgress.GradePoint.ToString("0.0") + " / 4.5"
            : "세 연구 미션을 마치면 최종 성적을 확인할 수 있습니다.";
        string ending = GameProgress.EndingLine;

        Color32 navyDark = new Color32(19, 39, 61, 255);
        Color32 navyMid = new Color32(34, 62, 91, 255);
        Color32 goldRich = new Color32(189, 148, 66, 255);
        Color32 goldSoft = new Color32(223, 203, 158, 255);
        Color32 ivoryPaper = new Color32(252, 249, 240, 255);
        Color32 ivoryTint = new Color32(244, 239, 226, 255);

        Image shade = MakePanel(canvasObject.transform, "Ink wash", new Color32(6, 12, 22, 228), Vector2.zero, new Vector2(1920, 1080));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = Vector2.zero;
        shade.rectTransform.offsetMax = Vector2.zero;

        MakePanel(canvasObject.transform, "Document outer shadow", new Color32(0, 0, 0, 140), new Vector2(16, -16), new Vector2(1210, 820));
        paper = MakePanel(canvasObject.transform, "Official transcript paper", ivoryPaper, new Vector2(0, 14), new Vector2(1210, 820)).rectTransform;
        paperHome = paper.anchoredPosition;

        MakePanel(paper, "Outer navy frame", navyDark, new Vector2(0, 0), new Vector2(1174, 784));
        MakePanel(paper, "Gold hairline frame", goldRich, new Vector2(0, 0), new Vector2(1162, 772));
        MakePanel(paper, "Inner ivory sheet", ivoryPaper, new Vector2(0, 0), new Vector2(1154, 764));
        MakePanel(paper, "Innermost gold rule", goldSoft, new Vector2(0, 0), new Vector2(1134, 744));
        MakePanel(paper, "Innermost ivory sheet", ivoryPaper, new Vector2(0, 0), new Vector2(1130, 740));

        DrawCornerOrnament(paper, new Vector2(-548, 353), goldRich);
        DrawCornerOrnament(paper, new Vector2(548, 353), goldRich);
        DrawCornerOrnament(paper, new Vector2(-548, -353), goldRich);
        DrawCornerOrnament(paper, new Vector2(548, -353), goldRich);

        MakeLabel(paper, "Doc serial", "DOC NO. DAU-CE-2026-02", 13, new Color32(138, 126, 102, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-395, 344), new Vector2(280, 24), font, TextAlignmentOptions.Left);
        MakeLabel(paper, "Official mark", "OFFICIAL ACADEMIC TRANSCRIPT", 13, new Color32(138, 126, 102, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(385, 344), new Vector2(300, 24), font, TextAlignmentOptions.Right);

        GameObject emblem = new GameObject("University emblem", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        emblem.transform.SetParent(paper, false);
        RectTransform emblemRect = emblem.GetComponent<RectTransform>();
        emblemRect.anchorMin = emblemRect.anchorMax = new Vector2(.5f, .5f);
        emblemRect.anchoredPosition = new Vector2(0, 326);
        emblemRect.sizeDelta = new Vector2(52, 52);
        Image emblemImg = emblem.GetComponent<Image>();
        emblemImg.sprite = CreateEmblemSprite();
        emblemImg.color = navyMid;
        emblemImg.raycastTarget = false;
        MakeLabel(emblem.transform, "Emblem text", "DAU", 13, goldRich,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(46, 24), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        MakeLabel(paper, "Institution", "DONG-A UNIVERSITY  ·  COMPUTER ENGINEERING", 17, navyMid,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 286), new Vector2(900, 30), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        MakeLabel(paper, "Document title", "최  종    성  적  표", 44, navyDark,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 242), new Vector2(850, 62), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        MakePanel(paper, "Title gold bar", goldRich, new Vector2(0, 206), new Vector2(340, 2.5f));
        MakePanel(paper, "Title diamond", goldRich, new Vector2(0, 206), new Vector2(8, 8)).rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);

        MakeLabel(paper, "Semester", "2026학년도  제2학기  ·  특별 보충 연구 과정", 18, new Color32(108, 99, 78, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 182), new Vector2(850, 32), font, TextAlignmentOptions.Center);

        MakePanel(paper, "Student card border", goldSoft, new Vector2(0, 136), new Vector2(1032, 46));
        MakePanel(paper, "Student card bg", ivoryTint, new Vector2(0, 136), new Vector2(1028, 42));
        MakeLabel(paper, "Student record",
            "소속   컴퓨터공학과          |          성명   도전 학생          |          학적   재학", 18, new Color32(38, 49, 61, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 136), new Vector2(1000, 36), font, TextAlignmentOptions.Center);

        MakePanel(paper, "Transcript table header", navyDark, new Vector2(0, 78), new Vector2(1032, 44));
        MakePanel(paper, "Header gold underline", goldRich, new Vector2(0, 56), new Vector2(1032, 2.5f));
        MakeLabel(paper, "Table heading course", "이수 과목 / 연구 미션", 17, Color.white,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-276, 78), new Vector2(360, 34), font, TextAlignmentOptions.Left).fontStyle = FontStyles.Bold;
        MakeLabel(paper, "Table heading score", "평가 점수", 17, Color.white,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(195, 78), new Vector2(140, 34), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        MakeLabel(paper, "Table heading result", "이수 결과", 17, Color.white,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(410, 78), new Vector2(130, 34), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        string[] courses = {
            "01.  연구 기본기와 실험실 정돈  ·  서정일 교수",
            "02.  메일 대응과 멀티태스킹  ·  이양민 교수",
            "03.  국제 학회 데이터 수색  ·  옥수열 교수"
        };
        int[] scores = { GameProgress.SeoScore, GameProgress.LeeScore, GameProgress.OckScore };

        for (int i = 0; i < courses.Length; i++)
        {
            float y = 31 - i * 48;
            Color32 rowBg = (i % 2 == 1) ? ivoryTint : ivoryPaper;
            MakePanel(paper, "Transcript row bg " + i, rowBg, new Vector2(0, y), new Vector2(1032, 46));
            MakePanel(paper, "Transcript row rule " + i, new Color32(216, 209, 192, 255), new Vector2(0, y - 23), new Vector2(1032, 1.5f));

            MakeLabel(paper, "Transcript course " + i, courses[i], 17, new Color32(42, 50, 56, 255),
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-258, y), new Vector2(620, 37), font, TextAlignmentOptions.Left);
            MakeLabel(paper, "Transcript score " + i, complete ? scores[i] + " / 100" : "—", 18, navyMid,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(195, y), new Vector2(140, 37), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

            Color32 badgeColor = complete ? new Color32(226, 239, 232, 255) : new Color32(238, 233, 222, 255);
            Color32 badgeText = complete ? new Color32(34, 104, 78, 255) : new Color32(120, 114, 102, 255);
            MakePanel(paper, "Status badge " + i, badgeColor, new Vector2(410, y), new Vector2(84, 28));
            MakeLabel(paper, "Transcript status " + i, complete ? "이수 완료" : "미확정", 15, badgeText,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(410, y), new Vector2(84, 28), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        }

        MakePanel(paper, "Summary bar border", goldSoft, new Vector2(0, -116), new Vector2(760, 38));
        MakePanel(paper, "Summary bar bg", ivoryTint, new Vector2(0, -116), new Vector2(756, 34));
        MakeLabel(paper, "Total score", complete ? "총점   " + score : score, 20, navyDark,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -116), new Vector2(740, 34), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        // 등급별 메인 색상 & 은은한 배경 하이라이트 색상 (A+: 붉은색, B+: 파란색, C+: 초록색, F: 검정색)
        Color32 gradeColor;
        Color32 gradeBadgeBg;
        Color32 gradeBadgeBorder;
        switch (grade)
        {
            case "A+":
                gradeColor = new Color32(204, 34, 43, 255);
                gradeBadgeBg = new Color32(254, 240, 241, 255);
                gradeBadgeBorder = new Color32(228, 152, 156, 255);
                break;
            case "B+":
                gradeColor = new Color32(24, 92, 184, 255);
                gradeBadgeBg = new Color32(238, 245, 254, 255);
                gradeBadgeBorder = new Color32(150, 184, 232, 255);
                break;
            case "C+":
                gradeColor = new Color32(24, 134, 78, 255);
                gradeBadgeBg = new Color32(237, 249, 242, 255);
                gradeBadgeBorder = new Color32(146, 208, 174, 255);
                break;
            default: // F 또는 미완료
                gradeColor = new Color32(22, 24, 28, 255);
                gradeBadgeBg = new Color32(236, 234, 228, 255);
                gradeBadgeBorder = new Color32(165, 162, 155, 255);
                break;
        }

        // 성적 강조 박스 (중앙 하이라이트 배지)
        MakePanel(paper, "Grade highlight border", gradeBadgeBorder, new Vector2(0, -198), new Vector2(330, 118));
        MakePanel(paper, "Grade highlight bg", gradeBadgeBg, new Vector2(0, -198), new Vector2(322, 110));

        MakeLabel(paper, "Grade label caption", "FINAL GRADE", 13, new Color32(118, 108, 86, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -153), new Vector2(260, 22), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        // 성적 글자 그림자 + 112pt 굵은 본문으로 시인성 극대화
        TextMeshProUGUI gradeShadow = MakeLabel(paper, "Grade shadow", grade, 112, new Color32(0, 0, 0, 32),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(3, -209), new Vector2(360, 118), font, TextAlignmentOptions.Center);
        gradeShadow.fontStyle = FontStyles.Bold;

        TextMeshProUGUI gradeLabel = MakeLabel(paper, "Grade", grade, 112, gradeColor,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -206), new Vector2(360, 118), font, TextAlignmentOptions.Center);
        gradeLabel.fontStyle = FontStyles.Bold;

        MakeLabel(paper, "Ending", "“ " + ending + " ”", 19, new Color32(56, 58, 54, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -274), new Vector2(880, 36), font, TextAlignmentOptions.Center);

        MakePanel(paper, "Bottom gold rule", goldRich, new Vector2(0, -306), new Vector2(1032, 2));
        MakeLabel(paper, "Issuing office", "동아대학교 컴퓨터공학과장   ·   위 성적을 정히 증명함", 16, new Color32(98, 92, 78, 255),
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -330), new Vector2(850, 30), font, TextAlignmentOptions.Center);

        GameObject seal = new GameObject("Grade seal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        seal.transform.SetParent(paper, false);
        RectTransform sealRect = seal.GetComponent<RectTransform>();
        sealRect.anchorMin = sealRect.anchorMax = new Vector2(.5f, .5f);
        sealRect.pivot = new Vector2(.5f, .5f);
        sealRect.anchoredPosition = new Vector2(408, -196);
        sealRect.sizeDelta = new Vector2(176, 176);

        Image sealImage = seal.GetComponent<Image>();
        sealImage.sprite = CreateSealSprite();
        sealImage.color = gradeColor;
        sealImage.raycastTarget = false;

        CanvasGroup sealGroup = seal.GetComponent<CanvasGroup>();
        sealGroup.alpha = 0;

        MakeLabel(seal.transform, "Seal top", "★  OFFICIAL  ★", 11, gradeColor,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 48), new Vector2(130, 22), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        MakeLabel(seal.transform, "Stamped grade", grade, 50, gradeColor,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 6), new Vector2(134, 66), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        MakeLabel(seal.transform, "Seal caption", "컴퓨터공학과장 인", 13, gradeColor,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -46), new Vector2(134, 25), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;

        stamp = sealRect;
        stamp.localScale = Vector3.one * 3.2f;
        stamp.localRotation = Quaternion.Euler(0, 0, -24f);

        MakePanel(canvasObject.transform, "Button border", goldRich, new Vector2(0, -456), new Vector2(560, 58));
        Image restartButton = MakePanel(canvasObject.transform, "New semester button", navyDark, new Vector2(0, -456), new Vector2(554, 52));
        restartButton.raycastTarget = true;
        Button button = restartButton.gameObject.AddComponent<Button>();
        button.targetGraphic = restartButton;
        MakeLabel(restartButton.transform, "New semester label", "새 학기 다시 도전하기  [Press Enter / 컨트롤러 버튼]", 18, new Color32(255, 243, 214, 255),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(530, 48), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        button.onClick.AddListener(StartNewSemester);

        revealTime = 0f;
        stampTime = 0f;
        impactPlayed = false;
    }

    private static void DrawCornerOrnament(Transform parent, Vector2 pos, Color32 color)
    {
        Image diamond = MakePanel(parent, "Corner ornament", color, pos, new Vector2(12, 12));
        diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45f);
    }

    private static Sprite CreateEmblemSprite()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                bool fill = r <= 56f;
                bool goldRing = Mathf.Abs(r - 51f) < 2.2f;
                if (goldRing)
                    pixels[y * size + x] = new Color32(235, 200, 120, 255);
                else if (fill)
                    pixels[y * size + x] = new Color32(255, 255, 255, 255);
                else
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
    }

    private static Sprite CreateSealSprite()
    {
        const int size = 192;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[size * size];
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                bool ring = Mathf.Abs(radius - 82f) < 3.4f || Mathf.Abs(radius - 72f) < 1.8f || Mathf.Abs(radius - 67f) < 1.0f;
                pixels[y * size + x] = ring ? new Color32(255, 255, 255, 245) : new Color32(255, 255, 255, 0);
            }
        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100f);
    }

    private static void StartNewSemester()
    {
        Time.timeScale = 1f;
        GameProgress.ResetRun();

        PlayerPrefs.SetInt("VR_TermProject_OpeningStorySeen", 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene("00_Hub_Corridor", LoadSceneMode.Single);
    }

    private static Image MakePanel(Transform parent, string name, Color color, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI MakeLabel(Transform parent, string name, string content, float size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions, TMP_FontAsset font, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(anchorMin.x, anchorMin.y);
        rt.anchoredPosition = position;
        rt.sizeDelta = dimensions;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }
}