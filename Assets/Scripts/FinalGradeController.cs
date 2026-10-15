using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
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
    private TextMeshProUGUI interactionPrompt;

    private void Start()
    {
        HideProfessorMissionHud();
        playerCamera = Camera.main;
        CreateAssistant();
        CreateInteractionPrompt();
    }

    private static void HideProfessorMissionHud()
    {
        foreach (MissionHUD hud in FindObjectsOfType<MissionHUD>(true))
            foreach (Canvas canvas in hud.GetComponentsInChildren<Canvas>(true))
                canvas.enabled = false;
    }

    private void Update()
    {
        if (!transcriptShown)
        {
            bool near = playerCamera != null && assistant != null && Vector3.Distance(playerCamera.transform.position, assistant.position) < 3.2f;
            if (interactionPrompt != null)
            {
                interactionPrompt.gameObject.SetActive(near);
                if (near) interactionPrompt.text = "[ E ]  최종 성적표를 수령";
            }
            if (near && Keyboard.current?.eKey.wasPressedThisFrame == true)
            {
                transcriptShown = true;
                if (interactionPrompt != null) interactionPrompt.gameObject.SetActive(false);
                BuildTranscript();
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
        GameObject panel = MakePanel(canvasObject.transform, "Prompt plate", new Color32(14, 29, 43, 238), new Vector2(0, 72), new Vector2(620, 78)).gameObject;
        TMP_FontAsset font = MissionHUD.Instance != null && MissionHUD.Instance.koreanFont != null
            ? MissionHUD.Instance.koreanFont : TMP_Settings.defaultFontAsset;
        interactionPrompt = MakeLabel(panel.transform, "Prompt text", "[ E ]  최종 성적표를 수령", 27,
            new Color32(255, 225, 170, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), Vector2.zero,
            new Vector2(590, 68), font, TextAlignmentOptions.Center);
        panel.gameObject.SetActive(false);
    }

    private void CreateAssistant()
    {
        GameObject existing = GameObject.Find("학과 조교 NPC");
        if (existing != null) { assistant = existing.transform; return; }
        GameObject person = new GameObject("학과 조교 NPC");
        person.transform.position = new Vector3(0f, 0f, 2.35f);
        assistant = person.transform;
        Material jacket = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(38, 61, 83, 255) };
        Material skin = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(224, 176, 151, 255) };
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Assistant uniform";
        body.transform.SetParent(assistant, false);
        body.transform.localPosition = new Vector3(0, 1.0f, 0);
        body.transform.localScale = new Vector3(0.62f, 0.9f, 0.38f);
        body.GetComponent<Renderer>().material = jacket;
        Collider bodyCollider = body.GetComponent<Collider>();
        if (bodyCollider != null) Destroy(bodyCollider);
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Assistant head";
        head.transform.SetParent(assistant, false);
        head.transform.localPosition = new Vector3(0, 1.95f, 0);
        head.transform.localScale = new Vector3(0.38f, 0.46f, 0.36f);
        head.GetComponent<Renderer>().material = skin;
        Collider headCollider = head.GetComponent<Collider>();
        if (headCollider != null) Destroy(headCollider);
    }

    private void BuildTranscript()
    {
        GameObject canvasObject = new GameObject("Final transcript overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        TMP_FontAsset font = MissionHUD.Instance != null ? MissionHUD.Instance.koreanFont : TMP_Settings.defaultFontAsset;
        bool complete = GameProgress.AllComplete;
        string grade = complete ? GameProgress.Grade : "미완료";
        string score = complete ? GameProgress.TotalScore + " / 300    ·    평점 " + GameProgress.GradePoint.ToString("0.0") + " / 4.5" : "세 연구 미션을 마치면 최종 성적을 확인할 수 있습니다.";
        string ending = GameProgress.EndingLine;

        Image shade = MakePanel(canvasObject.transform, "Ink wash", new Color32(7, 14, 25, 222), Vector2.zero, new Vector2(1920, 1080));
        shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = Vector2.one; shade.rectTransform.offsetMin = Vector2.zero; shade.rectTransform.offsetMax = Vector2.zero;
        Image paperShadow = MakePanel(canvasObject.transform, "Document shadow", new Color32(0, 0, 0, 110), new Vector2(13, -12), new Vector2(1180, 790));
        paper = MakePanel(canvasObject.transform, "Official transcript paper", new Color32(250, 248, 239, 255), new Vector2(0, 0), new Vector2(1180, 790)).rectTransform;
        paperHome = paper.anchoredPosition;
        MakePanel(paper, "Navy document border", new Color32(28, 52, 76, 255), new Vector2(0, 0), new Vector2(1128, 738));
        MakePanel(paper, "Ivory document inset", new Color32(250, 248, 239, 255), new Vector2(0, 0), new Vector2(1118, 728));
        MakePanel(paper, "Top gold rule", new Color32(184, 147, 68, 255), new Vector2(0, 335), new Vector2(1040, 3));
        MakeLabel(paper, "Institution", "DONG-A UNIVERSITY  ·  COMPUTER ENGINEERING", 19, new Color32(37, 66, 91, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, 326), new Vector2(900, 34), font, TextAlignmentOptions.Center);
        MakeLabel(paper, "Document title", "최 종  성 적 표", 43, new Color32(24, 39, 58, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, 274), new Vector2(850, 65), font, TextAlignmentOptions.Center);
        MakeLabel(paper, "Semester", "2026학년도  제2학기  ·  특별 보충 연구 과정", 19, new Color32(105, 98, 79, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, 226), new Vector2(850, 36), font, TextAlignmentOptions.Center);
        MakeLabel(paper, "Student record", "소속  컴퓨터공학과                       성명  도전 학생                       학적  재학", 18, new Color32(49, 57, 62, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, 174), new Vector2(1010, 40), font, TextAlignmentOptions.Center);

        // Formal course table with ruled rows and department-level scores.
        MakePanel(paper, "Transcript table header", new Color32(31, 57, 80, 255), new Vector2(0, 103), new Vector2(1015, 42));
        MakeLabel(paper, "Table heading course", "이수 과목 / 연구 미션", 17, Color.white, new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(-268, 103), new Vector2(360, 34), font, TextAlignmentOptions.Left);
        MakeLabel(paper, "Table heading score", "평가 점수", 17, Color.white, new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(195, 103), new Vector2(140, 34), font, TextAlignmentOptions.Center);
        MakeLabel(paper, "Table heading result", "이수 결과", 17, Color.white, new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(405, 103), new Vector2(130, 34), font, TextAlignmentOptions.Center);
        string[] courses = { "연구 기본기와 실험실 정돈  ·  서정일 교수", "메일 대응과 멀티태스킹  ·  이양민 교수", "국제 학회 데이터 수색  ·  옥수열 교수" };
        int[] scores = { GameProgress.SeoScore, GameProgress.LeeScore, GameProgress.OckScore };
        for (int i = 0; i < courses.Length; i++)
        {
            float y = 59 - i * 48;
            MakePanel(paper, "Transcript row rule " + i, new Color32(213, 207, 191, 255), new Vector2(0, y - 24), new Vector2(1015, 1.5f));
            MakeLabel(paper, "Transcript course " + i, courses[i], 17, new Color32(51, 58, 59, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(-250, y), new Vector2(610, 37), font, TextAlignmentOptions.Left);
            MakeLabel(paper, "Transcript score " + i, complete ? scores[i] + " / 100" : "—", 18, new Color32(37, 66, 91, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(195, y), new Vector2(140, 37), font, TextAlignmentOptions.Center);
            MakeLabel(paper, "Transcript status " + i, complete ? "이수" : "미확정", 17, new Color32(80, 104, 87, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(405, y), new Vector2(130, 37), font, TextAlignmentOptions.Center);
        }
        MakeLabel(paper, "Total score", complete ? "총점  " + score : score, 21, new Color32(37, 66, 91, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, -112), new Vector2(700, 40), font, TextAlignmentOptions.Center);
        Color gradeColor = grade == "A+" ? new Color32(34, 104, 78, 255) : grade == "B+" ? new Color32(37, 91, 146, 255) : new Color32(158, 59, 53, 255);
        MakeLabel(paper, "Grade", grade, 92, gradeColor, new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, -197), new Vector2(380, 115), font, TextAlignmentOptions.Center);
        MakeLabel(paper, "Ending", ending, 19, new Color32(61, 62, 56, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, -264), new Vector2(850, 38), font, TextAlignmentOptions.Center);
        MakePanel(paper, "Bottom gold rule", new Color32(184, 147, 68, 255), new Vector2(0, -307), new Vector2(1015, 2));
        MakeLabel(paper, "Issuing office", "동아대학교 컴퓨터공학과장  ·  위 성적을 확인함", 16, new Color32(111, 105, 91, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, -333), new Vector2(850, 30), font, TextAlignmentOptions.Center);

        GameObject seal = new GameObject("Grade seal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        seal.transform.SetParent(paper, false);
        RectTransform sealRect = seal.GetComponent<RectTransform>(); sealRect.anchorMin = sealRect.anchorMax = new Vector2(.5f,.5f); sealRect.pivot = new Vector2(.5f,.5f); sealRect.anchoredPosition = new Vector2(404,-177); sealRect.sizeDelta = new Vector2(170,170);
        Image sealImage = seal.GetComponent<Image>(); sealImage.sprite = CreateSealSprite(); sealImage.color = new Color32(177, 43, 48, 242); sealImage.raycastTarget = false;
        CanvasGroup sealGroup = seal.GetComponent<CanvasGroup>(); sealGroup.alpha = 0;
        MakeLabel(seal.transform, "Stamped grade", grade, 47, new Color32(177, 43, 48, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, 12), new Vector2(130, 66), font, TextAlignmentOptions.Center).fontStyle = FontStyles.Bold;
        MakeLabel(seal.transform, "Seal caption", "학과장 직인", 13, new Color32(177, 43, 48, 255), new Vector2(.5f,.5f), new Vector2(.5f,.5f), new Vector2(0, -48), new Vector2(125, 25), font, TextAlignmentOptions.Center);
        stamp = sealRect;
        stamp.localScale = Vector3.one * 3.2f;
        stamp.localRotation = Quaternion.Euler(0,0,-24f);

        Image restartButton = MakePanel(canvasObject.transform, "New semester button", new Color32(37, 83, 105, 255), new Vector2(0, -462), new Vector2(300, 52));
        restartButton.raycastTarget = true;
        Button button = restartButton.gameObject.AddComponent<Button>();
        button.targetGraphic = restartButton;
        MakeLabel(restartButton.transform, "New semester label", "새 학기 다시 도전하기", 18, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290, 48), font, TextAlignmentOptions.Center);
        button.onClick.AddListener(StartNewSemester);
        revealTime = 0f;
        stampTime = 0f;
        impactPlayed = false;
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
                bool ring = Mathf.Abs(radius - 78f) < 3f || Mathf.Abs(radius - 69f) < 1.7f;
                pixels[y * size + x] = ring ? new Color32(177, 43, 48, 245) : new Color32(177, 43, 48, 0);
            }
        texture.SetPixels32(pixels); texture.Apply();
        return Sprite.Create(texture, new Rect(0,0,size,size), new Vector2(.5f,.5f), 100f);
    }

    private static void StartNewSemester()
    {
        GameProgress.ResetRun();
        PlayerPrefs.SetInt("VR_TermProject_OpeningStorySeen", 0);
        PlayerPrefs.Save();
        SceneManager.LoadScene("00_Hub_Corridor");
    }

    private static Image MakePanel(Transform parent, string name, Color color, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = position; rt.sizeDelta = size;
        Image image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
    }

    private static TextMeshProUGUI MakeLabel(Transform parent, string name, string content, float size, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions, TMP_FontAsset font, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = new Vector2(anchorMin.x, anchorMin.y); rt.anchoredPosition = position; rt.sizeDelta = dimensions;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>(); text.font = font; text.text = content; text.fontSize = size; text.color = color; text.alignment = alignment; text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }
}
