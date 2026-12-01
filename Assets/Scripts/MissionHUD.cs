using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

[ExecuteAlways]
public sealed class MissionHUD : MonoBehaviour
{
    public static MissionHUD Instance { get; private set; }
    public TMP_FontAsset koreanFont;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI objectiveText;
    private TextMeshProUGUI timerText;
    private TextMeshProUGUI sceneTimerText;
    private TextMeshProUGUI centerStageTimerText;
    private string sceneTimerPrefix = string.Empty;
    private bool sceneTimerUsesUnpaddedMinutes;
    private TextMeshProUGUI feedbackText;
    private Image timerFill;
    private float feedbackUntil;
    private GameObject modalRoot;
    private TextMeshProUGUI interactionText;
    private TextMeshProUGUI affinityText;
    private Image affinityFill;
    private bool modalOpen;
    private bool vrHudLayoutApplied;
    private Action pendingAccept;
    private RectTransform acceptRect;
    private bool rapidReplyOpen;
    private int rapidReplyOpenedFrame = -1;
    private int modalOpenedFrame = -1;
    private GameObject rapidReplyRoot;
    private TextMeshProUGUI rapidReplyTimerText;
    private Action<bool> rapidReplyCallback;
    private GameObject qteKeyPromptRoot;
    private TextMeshProUGUI qteKeyPromptText;
    private GameObject shieldVisualRoot;
    private GameObject worldInteractionPromptRoot;
    private TextMeshProUGUI worldInteractionPromptText;
    private Transform worldInteractionPromptTarget;
    private RectTransform timeOverStamp;
    private GameObject timeOverRoot;
    private float timeOverStarted;
    private float timeOverUntil;

    private const float VrHudPositionMultiplier = 1.5f;

    private static readonly Color Navy = new Color32(18, 31, 47, 235);
    private static readonly Color Blue = new Color32(54, 133, 193, 255);
    private static readonly Color Ivory = new Color32(247, 242, 226, 255);
    private static readonly Color Gold = new Color32(224, 186, 101, 255);

    private static readonly HashSet<string> SolidFurnitureParts = new HashSet<string>
    {
        "Desk top", "Desk drawer", "Desk modesty panel", "Desk leg",
        "Chair cushion", "Chair back", "Chair base", "Chair column",
        "Shelf board", "Shelf upright", "Door leaf",
        "Corridor bench seat", "Fire safety cabinet", "Research refrigerator",
        "Reception stone counter", "Waiting side table", "Advisor chair"
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterFurnitureCollisionSetup()
    {
        SceneManager.sceneLoaded -= EnsureFurnitureColliders;
        SceneManager.sceneLoaded += EnsureFurnitureColliders;
        EnsureFurnitureColliders(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void EnsureFurnitureColliders(Scene scene, LoadSceneMode mode)
    {
        int added = 0;
        foreach (GameObject part in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (part.scene != scene || !SolidFurnitureParts.Contains(part.name) || part.GetComponent<Collider>() != null) continue;
            MeshFilter meshFilter = part.GetComponent<MeshFilter>();
            if (meshFilter == null || meshFilter.sharedMesh == null || part.GetComponent<MeshRenderer>() == null) continue;

            BoxCollider collider = part.AddComponent<BoxCollider>();
            collider.center = meshFilter.sharedMesh.bounds.center;
            collider.size = meshFilter.sharedMesh.bounds.size;
            added++;
        }

        if (added > 0) Debug.Log("[FurnitureCollision] Added " + added + " solid furniture colliders in " + scene.name + ".");
    }

    private void Awake()
    {
        if (!Application.isPlaying) return;
        Instance = this;
        if (SceneManager.GetActiveScene().name == "04_Ending_Office")
        {
            foreach (MissionHUD hud in FindObjectsByType<MissionHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (Canvas existingCanvas in hud.GetComponentsInChildren<Canvas>(true))
                    existingCanvas.enabled = false;
            return;
        }
        ProfessorCharacterFactory.ApplyToStage(SceneManager.GetActiveScene().name);
        GameObject sceneTimer = GameObject.Find("Text_Timer");
        if (sceneTimer != null)
        {
            sceneTimerText = sceneTimer.GetComponent<TextMeshProUGUI>();
            if (sceneTimerText != null)
            {
                Match timeSuffix = Regex.Match(sceneTimerText.text, @"\d{1,2}:\d{2}\s*$");
                if (timeSuffix.Success) sceneTimerPrefix = sceneTimerText.text.Substring(0, timeSuffix.Index);
            }
        }
        string activeSceneName = SceneManager.GetActiveScene().name;
        if (activeSceneName == "01_Stage_Seo")
        {
            sceneTimerUsesUnpaddedMinutes = sceneTimerText != null;
            if (sceneTimerText != null) sceneTimerText.color = Color.red;
        }
        else if (activeSceneName == "02_Stage_Lee" || activeSceneName == "03_Stage_Ock")
        {
            if (sceneTimerText != null) sceneTimerText.enabled = false;
            sceneTimerText = null;
            sceneTimerPrefix = string.Empty;
        }
        BuildCanvas();
    }

    public void SetTitle(string title) { if (titleText != null) titleText.text = title; }
    public void SetObjective(string objective) { if (objectiveText != null) objectiveText.text = objective; }
    public void SetTimer(float remaining, float total)
    {
        int secondsRemaining = Mathf.Max(0, Mathf.CeilToInt(remaining));
        string time = (secondsRemaining / 60).ToString("00") + ":" + (secondsRemaining % 60).ToString("00");
        if (timerText != null) timerText.text = time;
        if (sceneTimerText != null)
        {
            string sceneTime = sceneTimerUsesUnpaddedMinutes
                ? (secondsRemaining / 60).ToString() + ":" + (secondsRemaining % 60).ToString("00")
                : time;
            sceneTimerText.text = sceneTimerPrefix + sceneTime;
        }
        if (centerStageTimerText != null)
            centerStageTimerText.text = "Timer " + (secondsRemaining / 60).ToString() + ":" + (secondsRemaining % 60).ToString("00");
        if (timerFill != null) timerFill.fillAmount = total <= 0 ? 0 : Mathf.Clamp01(remaining / total);
    }
    public void SetAffinity(float value)
    {
        float v = Mathf.Clamp(value, 0, 100);
        if (affinityText != null) affinityText.text = "호감도  " + Mathf.RoundToInt(v) + " / 100";
        if (affinityFill != null) affinityFill.fillAmount = v / 100f;
    }

    public void HideTimerDisplay()
    {
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas != null)
        {
            string[] timerElements = { "Timer plate", "Timer caption", "Timer value", "Timer progress" };
            foreach (string elementName in timerElements)
            {
                Transform element = canvas.transform.Find(elementName);
                if (element != null) element.gameObject.SetActive(false);
            }
        }
        if (centerStageTimerText != null) centerStageTimerText.gameObject.SetActive(false);
        if (sceneTimerText != null) sceneTimerText.gameObject.SetActive(false);
        timerText = null;
        timerFill = null;
    }
    public void Feedback(string message, bool positive)
    {
        if (feedbackText == null) return;
        feedbackText.text = message;
        feedbackText.color = positive ? Gold : new Color32(255, 150, 127, 255);
        feedbackUntil = Time.unscaledTime + 2.5f;
    }

    private void Update()
    {
        bool confirmPressed = (UnityEngine.InputSystem.Keyboard.current?.enterKey.wasPressedThisFrame == true ||
            UnityEngine.InputSystem.Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true) || PlayerMove.IsVRConfirmPressed();

        if (rapidReplyOpen && Time.frameCount > rapidReplyOpenedFrame && confirmPressed)
        {
            ResolveRapidReply(true);
            return;
        }
        if (modalOpen && Time.frameCount > modalOpenedFrame && confirmPressed) AcceptQuest(pendingAccept);
        if (modalOpen && Time.frameCount > modalOpenedFrame && UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true && acceptRect != null && RectTransformUtility.RectangleContainsScreenPoint(acceptRect, UnityEngine.InputSystem.Mouse.current.position.ReadValue())) AcceptQuest(pendingAccept);
        if (feedbackText != null && Time.unscaledTime > feedbackUntil) feedbackText.text = string.Empty;
        if (timeOverStamp != null)
        {
            float age = Time.unscaledTime - timeOverStarted;
            float t = Mathf.Clamp01(age / 0.34f);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            timeOverStamp.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, eased);
            if (Time.unscaledTime >= timeOverUntil)
            {
                if (timeOverRoot != null) Destroy(timeOverRoot);
                timeOverStamp = null;
                timeOverRoot = null;
            }
        }
    }
    public void ShowTimeOver()
    {
        if (timeOverRoot != null) Destroy(timeOverRoot);
        Canvas sourceCanvas = GetComponentInChildren<Canvas>();
        if (sourceCanvas == null) return;
        GameObject overlay = new GameObject("Time Over stamp", typeof(RectTransform), typeof(CanvasGroup));
        timeOverRoot = overlay;
        overlay.transform.SetParent(sourceCanvas.transform, false);
        Stretch(overlay.GetComponent<RectTransform>());
        Panel(overlay.transform, "Time Over flash", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(850, 190), new Color32(95, 26, 30, 220));
        TextMeshProUGUI label = Label(overlay.transform, "Time Over text", "TIME OVER", 84, new Color32(255, 225, 207, 255), TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(820, 150));
        timeOverStamp = label.rectTransform;
        timeOverStamp.localScale = Vector3.one * 2.2f;
        timeOverStarted = Time.unscaledTime;
        timeOverUntil = timeOverStarted + 1.8f;
    }

    public void ShowMissionClear(int score)
    {
        Canvas sourceCanvas = GetComponentInChildren<Canvas>();
        if (sourceCanvas == null) return;

        GameObject overlay = new GameObject("Mission Clear overlay", typeof(RectTransform));
        overlay.transform.SetParent(sourceCanvas.transform, false);
        Stretch(overlay.GetComponent<RectTransform>());
        Panel(overlay.transform, "Mission Clear background", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            Vector2.zero, Vector2.zero, new Color32(8, 16, 26, 205));
        Label(overlay.transform, "Mission Clear title", "MISSION CLEAR!", 76, Gold, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 70), new Vector2(1200, 120));
        Label(overlay.transform, "Mission Clear score", "SCORE  " + score + " / 100", 42, Ivory, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -35), new Vector2(900, 80));
    }

    public void ShowAlreadyCompleted(string missionTitle, int score)
    {
        Canvas sourceCanvas = GetComponentInChildren<Canvas>();
        if (sourceCanvas == null) return;

        HideTimerDisplay();
        SetObjective(string.Empty);
        SetInteractionPrompt(string.Empty);
        SetWorldInteractionPrompt(null, string.Empty);
        SetQTEKeyPrompt(string.Empty);
        SetShieldVisible(false);
        SetAffinity(score);

        if (modalRoot != null) Destroy(modalRoot);
        modalOpen = true;
        modalOpenedFrame = Time.frameCount;
        pendingAccept = null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;

        modalRoot = new GameObject("Mission already completed · " + missionTitle, typeof(RectTransform));
        modalRoot.transform.SetParent(sourceCanvas.transform, false);
        Stretch(modalRoot.GetComponent<RectTransform>());
        GameObject shade = new GameObject("Completion scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        shade.transform.SetParent(modalRoot.transform, false);
        Stretch(shade.GetComponent<RectTransform>());
        shade.GetComponent<Image>().color = new Color32(6, 12, 21, 232);

        Panel(modalRoot.transform, "Completion card", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            Vector2.zero, new Vector2(880, 540), new Color32(22, 35, 51, 250));
        Label(modalRoot.transform, "Completion eyebrow", "MISSION ALREADY COMPLETED", 20, Gold, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 183), new Vector2(780, 42));
        Label(modalRoot.transform, "Completion title", missionTitle, 38, Ivory, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 112), new Vector2(780, 70));
        Label(modalRoot.transform, "Completion message", "이미 완료한 미션입니다. 이번 실행에서는 다시 도전할 수 없습니다.", 23,
            new Color32(203, 215, 226, 255), TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 42), new Vector2(760, 72));
        Label(modalRoot.transform, "Completion score", "최종 점수   " + score + " / 100", 42, Gold, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -52), new Vector2(760, 76));
        Label(modalRoot.transform, "Completion direction", "복도로 돌아가 다른 연구실을 선택하세요.", 22, Ivory, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -126), new Vector2(760, 48));

        GameObject buttonObject = Panel(modalRoot.transform, "Completion acknowledge button", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            new Vector2(0, -214), new Vector2(300, 62), new Color32(43, 126, 139, 255));
        acceptRect = buttonObject.GetComponent<RectTransform>();
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.raycastTarget = true;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        Label(buttonObject.transform, "Completion acknowledge label", "확인  [ A / Enter ]", 20, Color.white, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(290, 54));
        button.onClick.AddListener(() => AcceptQuest(null));
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("HUD · Campus field notes");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        string activeSceneName = SceneManager.GetActiveScene().name;
        if (activeSceneName == "02_Stage_Lee" || activeSceneName == "03_Stage_Ock")
        {
            centerStageTimerText = Label(canvasObject.transform, "Centered red stage timer", "Timer 1:00", 50, Color.red, TextAlignmentOptions.Center,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(1000, 80));
            centerStageTimerText.fontStyle = FontStyles.Bold;
        }

        if (activeSceneName == "02_Stage_Lee")
        {
            qteKeyPromptRoot = Panel(canvasObject.transform, "Lee QTE key prompt", new Vector2(1, .5f), new Vector2(1, .5f),
                new Vector2(-292, -205), new Vector2(216, 76), new Color32(35, 92, 176, 150));
            qteKeyPromptText = Label(qteKeyPromptRoot.transform, "Lee QTE key prompt text", "", 28,
                new Color32(255, 239, 92, 220), TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                Vector2.zero, new Vector2(204, 68));
            qteKeyPromptRoot.SetActive(false);
        }

        Panel(canvasObject.transform, "Top rail", new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -32), new Vector2(500, 84), Navy);
        titleText = Label(canvasObject.transform, "Mission title", "DONG-A  /  CSE FIELDWORK", 21, Ivory, TextAlignmentOptions.Left,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -42), new Vector2(460, 32));
        objectiveText = Label(canvasObject.transform, "Mission objective", "", 16, new Color32(202, 215, 223, 255), TextAlignmentOptions.Left,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -72), new Vector2(460, 30));
        if (sceneTimerText == null || sceneTimerUsesUnpaddedMinutes)
        {
            Panel(canvasObject.transform, "Timer plate", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-52, -48), new Vector2(180, 94), Navy);
            Label(canvasObject.transform, "Timer caption", "남은 시간", 16, Ivory, TextAlignmentOptions.Center,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-72, -18), new Vector2(140, 24));
            timerText = Label(canvasObject.transform, "Timer value", "01:00", 32, Gold, TextAlignmentOptions.Center,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-72, -55), new Vector2(140, 40));
            GameObject fillObj = Panel(canvasObject.transform, "Timer progress", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-52, -90), new Vector2(140, 7), Blue);
            timerFill = fillObj.GetComponent<Image>(); timerFill.type = Image.Type.Filled; timerFill.fillMethod = Image.FillMethod.Horizontal; timerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        }
        affinityText = Label(canvasObject.transform, "Professor affinity", "호감도  0 / 100", 15, Gold, TextAlignmentOptions.Center, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-52, -118), new Vector2(180, 26));
        GameObject affBg = Panel(canvasObject.transform, "Affinity gauge plate", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-52, -145), new Vector2(142, 7), Navy);
        GameObject affBar = Panel(affBg.transform, "Affinity gauge", new Vector2(0, 0), new Vector2(0, 0), Vector2.zero, new Vector2(142, 7), new Color32(255, 130, 167, 255));
        affinityFill = affBar.GetComponent<Image>(); affinityFill.type = Image.Type.Filled; affinityFill.fillMethod = Image.FillMethod.Horizontal; affinityFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        BuildProfessorCard(canvasObject.transform);
        Panel(canvasObject.transform, "Objective plate", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(740, 116), Navy);
        interactionText = Label(canvasObject.transform, "Interaction prompt", "", 25, Ivory, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(720, 54));
        feedbackText = Label(canvasObject.transform, "Feedback", "", 29, Gold, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 63), new Vector2(700, 82));
        GameObject reticle = Panel(canvasObject.transform, "Reticle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9), Ivory);
        reticle.GetComponent<Image>().color = new Color(1, 1, 1, 0.85f);
    }

    public void ApplyVRHudLayout()
    {
        if (vrHudLayoutApplied) return;
        Canvas hudCanvas = transform.Find("HUD · Campus field notes")?.GetComponent<Canvas>();
        if (hudCanvas == null) return;
        vrHudLayoutApplied = true;
        if (!hudCanvas.gameObject.activeSelf) hudCanvas.gameObject.SetActive(true);
        hudCanvas.enabled = true;
        string[] rightHudElements =
        {
            "Timer plate",
            "Timer caption",
            "Timer value",
            "Timer progress",
            "Professor affinity",
            "Affinity gauge plate"
        };

        foreach (string elementName in rightHudElements)
        {
            Transform element = hudCanvas.transform.Find(elementName);
            if (element != null)
                element.gameObject.SetActive(false);
        }

        PlaceVRHudElement(hudCanvas, "Top rail", new Vector2(-200f, 140f));
        PlaceVRHudElement(hudCanvas, "Mission title", new Vector2(-200f, 150f));
        PlaceVRHudElement(hudCanvas, "Mission objective", new Vector2(-200f, 130f));
        PlaceVRHudElement(hudCanvas, "Centered red stage timer", new Vector2(0f, 205f));
        PlaceVRHudElement(hudCanvas, "Lee QTE key prompt", new Vector2(0f, -145f), 0.74f);

        PlaceVRHudElement(hudCanvas, "Timer plate", new Vector2(150f, 180f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Timer caption", new Vector2(150f, 190f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Timer value", new Vector2(150f, 175f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Timer progress", new Vector2(150f, 165f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor affinity", new Vector2(150f, 110f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Affinity gauge plate", new Vector2(150f, 80f), 0.74f);

        PlaceVRHudElement(hudCanvas, "Professor portrait frame · 서정일 교수", new Vector2(260f, -25f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor portrait · 서정일 교수", new Vector2(260f, -9f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor card name · 서정일 교수", new Vector2(260f, -60f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor card specialty · 서정일 교수", new Vector2(260f, -80f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor portrait frame · 이양민 교수", new Vector2(260f, -25f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor portrait frame · 옥수열 교수", new Vector2(260f, -25f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor portrait · 이양민 교수", new Vector2(260f, -9f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor portrait · 옥수열 교수", new Vector2(260f, -9f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor card name · 이양민 교수", new Vector2(260f, -60f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor card name · 옥수열 교수", new Vector2(260f, -60f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor card specialty · 이양민 교수", new Vector2(260f, -80f), 0.74f);
        PlaceVRHudElement(hudCanvas, "Professor card specialty · 옥수열 교수", new Vector2(260f, -80f), 0.74f);

        PlaceVRHudElement(hudCanvas, "Objective plate", new Vector2(0f, -205f));
        PlaceVRHudElement(hudCanvas, "Feedback", new Vector2(0f, -205));
        PlaceVRHudElement(hudCanvas, "Interaction prompt", new Vector2(0f, -145f));
        PlaceVRHudElement(hudCanvas, "Lee shield visual", new Vector2(280f, -210f));

        EnsureVRHudElementVisible(hudCanvas, "Top rail");
        EnsureVRHudElementVisible(hudCanvas, "Mission title");
        EnsureVRHudElementVisible(hudCanvas, "Mission objective");
        //EnsureVRHudElementVisible(hudCanvas, "Professor affinity");
        //EnsureVRHudElementVisible(hudCanvas, "Affinity gauge plate");
        EnsureVRHudElementVisible(hudCanvas, "Objective plate");
        EnsureVRHudElementVisible(hudCanvas, "Professor portrait frame · 서정일 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor portrait · 서정일 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor card name · 서정일 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor card specialty · 서정일 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor portrait frame · 이양민 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor portrait · 이양민 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor card name · 이양민 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor card specialty · 이양민 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor portrait frame · 옥수열 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor portrait · 옥수열 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor card name · 옥수열 교수");
        EnsureVRHudElementVisible(hudCanvas, "Professor card specialty · 옥수열 교수");

        if (sceneTimerText != null)
            PlaceVRHudRect(sceneTimerText.rectTransform, new Vector2(0f, 210f));
        Canvas.ForceUpdateCanvases();
    }

    private static void EnsureVRHudElementVisible(Canvas canvas, string elementName)
    {
        Transform element = canvas.transform.Find(elementName);
        if (element == null) return;
        if (!element.gameObject.activeSelf) element.gameObject.SetActive(true);
        Graphic[] graphics = element.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++)
        {
            if (graphics[i] == null) continue;
            if (!graphics[i].enabled) graphics[i].enabled = true;
            graphics[i].SetAllDirty();
        }
    }
    private static void PlaceVRHudElement(Canvas canvas, string elementName, Vector2 position, float elementScale = 0.85f)
    {
        RectTransform rect = canvas.transform.Find(elementName) as RectTransform;
        if (rect != null) PlaceVRHudRect(rect, position, elementScale);
    }

    private static void PlaceVRHudRect(RectTransform rect, Vector2 position, float elementScale = 0.85f)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        // Keep the whole in-quest HUD within the same comfortable view area as the briefing card.
        rect.anchoredPosition = position * VrHudPositionMultiplier;
        rect.localScale = Vector3.one * elementScale;
    }

    public void SetInteractionPrompt(string message) { if (interactionText != null) interactionText.text = message; }
    public bool ModalOpen => modalOpen;
    public bool RapidReplyOpen => rapidReplyOpen;

    public void SetWorldInteractionPrompt(Transform target, string message)
    {
        if (target == null || string.IsNullOrEmpty(message))
        {
            if (worldInteractionPromptRoot != null) worldInteractionPromptRoot.SetActive(false);
            worldInteractionPromptTarget = null;
            return;
        }

        if (worldInteractionPromptRoot == null)
        {
            worldInteractionPromptRoot = new GameObject("World interaction prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            worldInteractionPromptRoot.transform.SetParent(transform, false);
            Canvas canvas = worldInteractionPromptRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = Camera.main;
            canvas.sortingOrder = 40;
            CanvasScaler scaler = worldInteractionPromptRoot.GetComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 12f;
            RectTransform rootRect = worldInteractionPromptRoot.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(640f, 90f);
            worldInteractionPromptRoot.transform.localScale = Vector3.one * 0.002f;

            GameObject label = new GameObject("Prompt text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            label.transform.SetParent(worldInteractionPromptRoot.transform, false);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            Stretch(labelRect);
            labelRect.localScale = new Vector3(-1f, 1f, 1f);
            worldInteractionPromptText = label.GetComponent<TextMeshProUGUI>();
            worldInteractionPromptText.font = koreanFont != null ? koreanFont : TMP_Settings.defaultFontAsset;
            worldInteractionPromptText.fontSize = 32f;
            worldInteractionPromptText.color = Ivory;
            worldInteractionPromptText.alignment = TextAlignmentOptions.Center;
            worldInteractionPromptText.textWrappingMode = TextWrappingModes.NoWrap;
            worldInteractionPromptText.raycastTarget = false;
        }

        worldInteractionPromptTarget = target;
        worldInteractionPromptText.text = message;
        worldInteractionPromptRoot.SetActive(true);
        UpdateWorldInteractionPromptPose();
    }

    private void UpdateWorldInteractionPromptPose()
    {
        if (worldInteractionPromptRoot == null || worldInteractionPromptTarget == null) return;
        Camera viewCamera = Camera.main;
        if (viewCamera == null) return;
        Vector3 toCamera = viewCamera.transform.position - worldInteractionPromptTarget.position;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude < 0.001f) toCamera = -viewCamera.transform.forward;
        toCamera.Normalize();
        float cameraDistance = Vector3.Distance(viewCamera.transform.position, worldInteractionPromptTarget.position);
        float forwardOffset = Mathf.Clamp(cameraDistance * 0.3f, 0.45f, 0.85f);
        Vector3 position = worldInteractionPromptTarget.position + toCamera * forwardOffset;
        position.y = viewCamera.transform.position.y - 0.1f;
        worldInteractionPromptRoot.transform.position = position;
        worldInteractionPromptRoot.transform.rotation = Quaternion.LookRotation(viewCamera.transform.position - position);
    }

    public void SetQTEKeyPrompt(string message)
    {
        if (qteKeyPromptRoot == null || qteKeyPromptText == null) return;
        qteKeyPromptRoot.SetActive(!string.IsNullOrEmpty(message));
        if (!string.IsNullOrEmpty(message)) qteKeyPromptText.text = message;
    }

    public void SetShieldVisible(bool visible)
    {
        if (!visible)
        {
            if (shieldVisualRoot != null) shieldVisualRoot.SetActive(false);
            return;
        }

        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas == null) return;
        if (shieldVisualRoot == null)
        {
            shieldVisualRoot = new GameObject("Lee shield visual", typeof(RectTransform));
            shieldVisualRoot.transform.SetParent(canvas.transform, false);
            RectTransform rootRect = shieldVisualRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(.5f, 0f);
            rootRect.pivot = new Vector2(0f, .5f);
            rootRect.anchoredPosition = new Vector2(390f, 189f);
            rootRect.sizeDelta = new Vector2(236f, 284f);

            GameObject imageObject = new GameObject("Shield image", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(shieldVisualRoot.transform, false);
            Stretch(imageObject.GetComponent<RectTransform>());

            Texture2D shieldTexture = Resources.Load<Texture2D>("LeeShieldIcon");
            Image shieldImage = imageObject.GetComponent<Image>();
            if (shieldTexture != null)
            {
                shieldImage.sprite = Sprite.Create(shieldTexture,
                    new Rect(0f, 0f, shieldTexture.width, shieldTexture.height),
                    new Vector2(0.5f, 0.5f), 100f);
                shieldImage.preserveAspect = true;
                shieldImage.color = Color.white;
            }
            shieldImage.raycastTarget = false;
        }
        shieldVisualRoot.SetActive(true);
        if (vrHudLayoutApplied)
            PlaceVRHudElement(canvas, "Lee shield visual", new Vector2(280f, -210f));
    }

    public void ShowRapidReplyPrompt(Action<bool> answered)
    {
        if (modalOpen) return;
        if (rapidReplyRoot != null) Destroy(rapidReplyRoot);
        Canvas canvas = GetComponentInChildren<Canvas>();
        if (canvas == null) { answered?.Invoke(false); return; }

        rapidReplyCallback = answered;
        rapidReplyOpen = true;
        rapidReplyOpenedFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        rapidReplyRoot = new GameObject("Rapid reply QTE", typeof(RectTransform));
        rapidReplyRoot.transform.SetParent(canvas.transform, false);
        Stretch(rapidReplyRoot.GetComponent<RectTransform>());
        Panel(rapidReplyRoot.transform, "Reply card", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero,
            new Vector2(720, 310), new Color32(13, 27, 42, 245));
        Label(rapidReplyRoot.transform, "Reply urgency", "교수님 질문  /  즉시 회신", 19, Gold, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 104), new Vector2(650, 32));
        Label(rapidReplyRoot.transform, "Reply question", "지금 답장할 수 있겠나?", 30, Ivory, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 56), new Vector2(650, 48));
        rapidReplyTimerText = Label(rapidReplyRoot.transform, "Reply countdown", "응답 제한  2.0초", 18, new Color32(255, 160, 136, 255), TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 11), new Vector2(620, 30));
        AddRapidReplyButton(rapidReplyRoot.transform, new Vector2(0, -76), "네, 교수님!  [ A / Enter ]", true);
    }

    public void SetRapidReplyCountdown(float seconds)
    {
        if (rapidReplyTimerText != null) rapidReplyTimerText.text = "응답 제한  " + Mathf.Max(0f, seconds).ToString("0.0") + "초";
    }

    public void CompleteRapidReplyPrompt(bool affirmative) => ResolveRapidReply(affirmative);

    public void DismissRapidReplyPrompt()
    {
        if (!rapidReplyOpen) return;
        rapidReplyOpen = false;
        if (rapidReplyRoot != null) Destroy(rapidReplyRoot);
        rapidReplyRoot = null;
        rapidReplyTimerText = null;
        rapidReplyCallback = null;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void AddRapidReplyButton(Transform parent, Vector2 position, string text, bool affirmative)
    {
        GameObject buttonObject = Panel(parent, "Reply choice · " + text, new Vector2(.5f, .5f), new Vector2(.5f, .5f), position,
            new Vector2(360, 64), affirmative ? new Color32(40, 128, 119, 255) : new Color32(91, 71, 70, 255));
        Image image = buttonObject.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        Label(buttonObject.transform, "Reply label", text, 22, Color.white, TextAlignmentOptions.Center,
            new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(350, 56));
        button.onClick.AddListener(() => ResolveRapidReply(affirmative));
    }

    private void ResolveRapidReply(bool affirmative)
    {
        if (!rapidReplyOpen) return;
        rapidReplyOpen = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (rapidReplyRoot != null) Destroy(rapidReplyRoot);
        rapidReplyRoot = null;
        rapidReplyTimerText = null;
        Action<bool> callback = rapidReplyCallback;
        rapidReplyCallback = null;
        callback?.Invoke(affirmative);
    }

    public void ShowQuestBriefing(string professor, string tagline, string objective, string rules, string difficulty, string affinity, Action accepted)
    {
        if (modalRoot != null) Destroy(modalRoot);
        modalOpen = true; pendingAccept = accepted;
        modalOpenedFrame = Time.frameCount;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Time.timeScale = 0f;
        Canvas canvas = GetComponentInChildren<Canvas>();
        modalRoot = new GameObject("Quest briefing · " + professor, typeof(RectTransform)); modalRoot.transform.SetParent(canvas.transform, false);
        Stretch(modalRoot.GetComponent<RectTransform>());
        GameObject shade = new GameObject("Scrim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)); shade.transform.SetParent(modalRoot.transform, false); Stretch(shade.GetComponent<RectTransform>()); shade.GetComponent<Image>().color = new Color32(6, 12, 21, 225);
        Panel(modalRoot.transform, "Quest parchment", new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 650), new Color32(22, 35, 51, 250));
        Label(modalRoot.transform, "Quest eyebrow", "SPECIAL FIELDWORK  /  PROFESSOR ROUTE", 17, Gold, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 270), new Vector2(800, 30));
        Label(modalRoot.transform, "Quest professor", professor, 40, Ivory, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 218), new Vector2(800, 60));
        Label(modalRoot.transform, "Quest tagline", tagline, 23, Gold, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 166), new Vector2(800, 44));
        Label(modalRoot.transform, "Quest objective", objective, 24, Ivory, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 94), new Vector2(790, 86));
        Label(modalRoot.transform, "Quest rules", rules, 20, new Color32(203, 215, 226, 255), TextAlignmentOptions.TopLeft, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -48), new Vector2(690, 175));
        Label(modalRoot.transform, "Quest stats", difficulty + "     ·     호감도  " + affinity, 20, Gold, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -177), new Vector2(760, 38));
        GameObject buttonObj = Panel(modalRoot.transform, "Accept button", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -245), new Vector2(310, 66), new Color32(43, 126, 139, 255));
        acceptRect = buttonObj.GetComponent<RectTransform>();
        Image buttonImage = buttonObj.GetComponent<Image>(); buttonImage.raycastTarget = true; Button button = buttonObj.AddComponent<Button>(); button.targetGraphic = buttonImage;
        Label(buttonObj.transform, "Accept label", "수락하고 공략 시작  [ A / Enter ]", 19, Color.white, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 56));
        button.onClick.AddListener(() => AcceptQuest(accepted));
    }

    private void AcceptQuest(Action accepted)
    {
        if (!modalOpen) return;
        modalOpen = false; Time.timeScale = 1f; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        if (modalRoot != null) Destroy(modalRoot); modalRoot = null; acceptRect = null; if (interactionText != null) interactionText.text = string.Empty;
        pendingAccept = null; accepted?.Invoke();
    }

    private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; }

    private void BuildProfessorCard(Transform parent)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        string professorName;
        string portraitId;
        string specialty;
        if (sceneName == "01_Stage_Seo")
        {
            professorName = "서정일 교수";
            portraitId = "Seo";
            specialty = "정밀 연구 · 규격과 정리";
        }
        else if (sceneName == "02_Stage_Lee")
        {
            professorName = "이양민 교수";
            portraitId = "Lee";
            specialty = "심야 컴퓨팅 · 긴급 회신";
        }
        else if (sceneName == "03_Stage_Ock")
        {
            professorName = "옥수열 교수";
            portraitId = "Ock";
            specialty = "연구 데이터 · 국제 학회";
        }
        else return;

        Texture2D referencePortrait = Resources.Load<Texture2D>("ProfessorPortraits/" + portraitId);
        if (referencePortrait == null)
        {
            Debug.LogWarning("Missing professor portrait: " + portraitId);
            return;
        }

        Panel(parent, "Professor portrait frame · " + professorName, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, 0), new Vector2(206, 314), Navy);
        GameObject imageObject = new GameObject("Professor portrait · " + professorName, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        imageObject.transform.SetParent(parent, false);
        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.anchorMin = imageRect.anchorMax = new Vector2(1, 0.5f);
        imageRect.pivot = new Vector2(1, 0.5f);
        imageRect.anchoredPosition = new Vector2(-67, 47);
        imageRect.sizeDelta = new Vector2(150, 180);
        RawImage portrait = imageObject.GetComponent<RawImage>();
        portrait.texture = referencePortrait;
        portrait.color = Color.white;
        portrait.uvRect = new Rect(0.02f, 0.03f, 0.96f, 0.94f);
        portrait.raycastTarget = false;
        Label(parent, "Professor card name · " + professorName, professorName, 22, Ivory, TextAlignmentOptions.Center,
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, -74), new Vector2(190, 32));
        Label(parent, "Professor card specialty · " + professorName, specialty, 15, Gold, TextAlignmentOptions.Center,
            new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, -116), new Vector2(190, 24));
    }

    private GameObject Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Color color)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        g.transform.SetParent(parent, false);
        RectTransform rt = g.GetComponent<RectTransform>(); rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = new Vector2(anchorMin.x, anchorMin.y); rt.anchoredPosition = position; rt.sizeDelta = size;
        Image image = g.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        return g;
    }

    private TextMeshProUGUI Label(Transform parent, string name, string content, float size, Color color, TextAlignmentOptions align,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 rectSize)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); g.transform.SetParent(parent, false);
        RectTransform rt = g.GetComponent<RectTransform>(); rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = new Vector2(anchorMin.x, anchorMin.y); rt.anchoredPosition = position; rt.sizeDelta = rectSize;
        TextMeshProUGUI text = g.GetComponent<TextMeshProUGUI>(); text.font = koreanFont != null ? koreanFont : TMP_Settings.defaultFontAsset; text.text = content; text.fontSize = size; text.color = color; text.alignment = align; text.raycastTarget = false; text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }
}
