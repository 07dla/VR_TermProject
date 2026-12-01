using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Shows the story setup once before the player enters the corridor.</summary>
public sealed class HubLandingStory : MonoBehaviour
{
    private const string SeenKey = "VR_TermProject_OpeningStorySeen";
    private GameObject overlay;
    private TextMeshProUGUI controllerStatusText;
    private InputAction continueAction;
    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (PlayerPrefs.GetInt(SeenKey, 0) == 1) return;
        continueAction = new InputAction("Continue", InputActionType.Button);
        continueAction.AddBinding("<Keyboard>/enter");
        continueAction.AddBinding("<Keyboard>/numpadEnter");
        continueAction.AddBinding("<Keyboard>/e");
        continueAction.AddBinding("<XRController>{RightHand}/primaryButton");
        continueAction.Enable();
        IsOpen = true;
        BuildOverlay();
    }

    private void Update()
    {
        if (!IsOpen) return;
        bool confirmPressed = continueAction != null && continueAction.WasPressedThisFrame();
        bool vrInteractPressed = PlayerMove.IsVRInteractPressed();
        if (controllerStatusText != null) controllerStatusText.text = PlayerMove.VRInputDiagnostic;
        if (confirmPressed || vrInteractPressed) Close();
    }

    private void OnDestroy()
    {
        if (continueAction == null) return;
        continueAction.Disable();
        continueAction.Dispose();
        continueAction = null;
    }

    private void BuildOverlay()
    {
        GameObject canvasObject = new GameObject("Opening story · A+ route", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        overlay = canvasObject;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image shade = Panel(canvasObject.transform, "Story backdrop", new Color32(7, 14, 25, 238), Vector2.zero, new Vector2(1920, 1080));
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        shade.rectTransform.offsetMin = Vector2.zero;
        shade.rectTransform.offsetMax = Vector2.zero;
        Panel(canvasObject.transform, "Story card", new Color32(23, 39, 56, 255), Vector2.zero, new Vector2(1240, 790));

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        Label(canvasObject.transform, "Eyebrow", "DONG-A UNIVERSITY  /  COMPUTER ENGINEERING", 23, new Color32(224, 186, 101, 255), new Vector2(0, 286), new Vector2(1000, 42), font);
        Label(canvasObject.transform, "Title", "학점의 노예: 교수님, A+를 주십시오!", 52, new Color32(247, 242, 226, 255), new Vector2(0, 205), new Vector2(1080, 90), font);
        Label(canvasObject.transform, "Opening hook", "이번 학기, 수강 신청 실패와 과제 폭탄으로\n내 평점은 1.8... 이대로 가면 학사경고에 직면한다.", 31, new Color32(255, 205, 143, 255), new Vector2(0, 86), new Vector2(1050, 115), font);
        Label(canvasObject.transform, "Story", "절망에 빠진 동아대 컴퓨터공학과 학생에게 마지막 구원의 소식이 들려온다.\n\n전설적인 교수님 세 분의 특별 보충 연구 미션을 완수하면 A+를 받을 수 있다!\n\n익숙한 학과 복도를 지나 세 연구실의 문을 두드려라.\n까다로운 취향과 미션을 모두 통과하고 꿈에 그리던 4.5 만점 성적표를 손에 넣을 수 있을까?", 26, new Color32(222, 230, 234, 255), new Vector2(0, -80), new Vector2(1030, 300), font);
        Label(canvasObject.transform, "Controls", "WASD 이동   ·   마우스 시점   ·   E 상호작용", 22, new Color32(134, 206, 218, 255), new Vector2(0, -255), new Vector2(900, 44), font);
        Label(canvasObject.transform, "Continue", "복도로 들어가기  [ A / Enter ]", 25, Color.white, new Vector2(0, -335), new Vector2(520, 60), font);
        controllerStatusText = Label(canvasObject.transform, "XR input diagnostic", PlayerMove.VRInputDiagnostic, 15,
            new Color32(164, 178, 190, 255), new Vector2(0, -372), new Vector2(1120, 28), font);
    }

    private void Close()
    {
        IsOpen = false;
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
        if (overlay != null) Destroy(overlay);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private static Image Panel(Transform parent, string name, Color color, Vector2 position, Vector2 size)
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

    private static TextMeshProUGUI Label(Transform parent, string name, string value, float size, Color color, Vector2 position, Vector2 dimensions, TMP_FontAsset font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = dimensions;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }
}
