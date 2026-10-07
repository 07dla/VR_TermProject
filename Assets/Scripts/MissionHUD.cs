using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[ExecuteAlways]
public sealed class MissionHUD : MonoBehaviour
{
    public static MissionHUD Instance { get; private set; }
    public TMP_FontAsset koreanFont;
    private TextMeshProUGUI titleText;
    private TextMeshProUGUI objectiveText;
    private TextMeshProUGUI timerText;
    private TextMeshProUGUI feedbackText;
    private Image timerFill;
    private float feedbackUntil;

    private static readonly Color Navy = new Color32(18, 31, 47, 235);
    private static readonly Color Blue = new Color32(54, 133, 193, 255);
    private static readonly Color Ivory = new Color32(247, 242, 226, 255);
    private static readonly Color Gold = new Color32(224, 186, 101, 255);

    private void Awake()
    {
        if (!Application.isPlaying)
        {
            ProfessorCharacterFactory.ApplyToStage(SceneManager.GetActiveScene().name);
            return;
        }
        Instance = this;
        ProfessorCharacterFactory.ApplyToStage(SceneManager.GetActiveScene().name);
        BuildCanvas();
    }

    public void SetTitle(string title) { if (titleText != null) titleText.text = title; }
    public void SetObjective(string objective) { if (objectiveText != null) objectiveText.text = objective; }
    public void SetTimer(float remaining, float total)
    {
        if (timerText != null) timerText.text = Mathf.CeilToInt(remaining).ToString("00") + "s";
        if (timerFill != null) timerFill.fillAmount = total <= 0 ? 0 : Mathf.Clamp01(remaining / total);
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
        if (feedbackText != null && Time.unscaledTime > feedbackUntil) feedbackText.text = string.Empty;
    }

    private void BuildCanvas()
    {
        GameObject canvasObject = new GameObject("HUD · Campus field notes");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        Panel(canvasObject.transform, "Top rail", new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -42), new Vector2(760, 112), Navy);
        titleText = Label(canvasObject.transform, "Mission title", "DONG-A  /  CSE FIELDWORK", 28, Ivory, TextAlignmentOptions.Left,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(78, -57), new Vector2(690, 42));
        objectiveText = Label(canvasObject.transform, "Mission objective", "", 22, new Color32(202, 215, 223, 255), TextAlignmentOptions.Left,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(78, -96), new Vector2(690, 38));
        Panel(canvasObject.transform, "Timer plate", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-52, -48), new Vector2(180, 94), Navy);
        timerText = Label(canvasObject.transform, "Timer value", "60s", 35, Gold, TextAlignmentOptions.Center,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(-142, -47), new Vector2(140, 58));
        GameObject fillObj = Panel(canvasObject.transform, "Timer progress", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-52, -93), new Vector2(140, 8), Blue);
        timerFill = fillObj.GetComponent<Image>(); timerFill.type = Image.Type.Filled; timerFill.fillMethod = Image.FillMethod.Horizontal; timerFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        BuildProfessorCard(canvasObject.transform);
        Panel(canvasObject.transform, "Objective plate", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(740, 116), Navy);
        feedbackText = Label(canvasObject.transform, "Feedback", "", 29, Gold, TextAlignmentOptions.Center,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 63), new Vector2(700, 82));
        GameObject reticle = Panel(canvasObject.transform, "Reticle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9), Ivory);
        reticle.GetComponent<Image>().color = new Color(1, 1, 1, 0.85f);
    }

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
