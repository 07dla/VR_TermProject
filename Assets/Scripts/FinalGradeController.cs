using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public sealed class FinalGradeController : MonoBehaviour
{
    private RectTransform stamp;
    private float stampTime;
    private Camera playerCamera;
    private Transform assistant;
    private bool transcriptShown;

    private void Start()
    {
        playerCamera = Camera.main;
        CreateAssistant();
        MissionHUD.Instance?.SetTitle("학과사무실  /  최종 성적표 수령");
        MissionHUD.Instance?.SetObjective("학과 조교에게 다가가 최종 성적표를 수령하세요.");
    }

    private void Update()
    {
        if (!transcriptShown)
        {
            bool near = playerCamera != null && assistant != null && Vector3.Distance(playerCamera.transform.position, assistant.position) < 3.2f;
            MissionHUD.Instance?.SetInteractionPrompt(near ? "[ E ] 최종 성적표를 수령" : string.Empty);
            if (near && Keyboard.current?.eKey.wasPressedThisFrame == true)
            {
                transcriptShown = true;
                MissionHUD.Instance?.SetInteractionPrompt(string.Empty);
                MissionHUD.Instance?.Feedback("최종 성적표가 발급되었습니다.", true);
                BuildTranscript();
            }
        }
        if (stamp != null)
        {
            stampTime += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(stampTime / 0.5f);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            stamp.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, eased);
            stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(13f, -7f, eased));
        }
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
        string score = complete
            ? GameProgress.TotalScore + " / 300    ·    평점 " + GameProgress.GradePoint.ToString("0.0") + " / 4.5"
            : "세 연구 미션을 마치면 최종 성적을 확인할 수 있습니다.";
        string ending = complete ? GameProgress.EndingLine : GameProgress.EndingLine;

        Image shade = MakePanel(canvasObject.transform, "Ink wash", new Color32(9, 17, 28, 205), Vector2.zero, new Vector2(1920, 1080));
        shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = Vector2.one; shade.rectTransform.offsetMin = Vector2.zero; shade.rectTransform.offsetMax = Vector2.zero;
        MakePanel(canvasObject.transform, "Transcript paper", new Color32(247, 243, 229, 255), Vector2.zero, new Vector2(1110, 690));
        MakeLabel(canvasObject.transform, "Institution", "DONG-A UNIVERSITY   /   COMPUTER ENGINEERING", 25, new Color32(37, 66, 91, 255), new Vector2(0, 1), new Vector2(0, 1), new Vector2(462, -190), new Vector2(900, 45), font, TextAlignmentOptions.Center);
        MakeLabel(canvasObject.transform, "Document title", "2026학년도 2학기 최종성적표", 48, new Color32(24, 39, 58, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 205), new Vector2(900, 82), font, TextAlignmentOptions.Center);
        MakeLabel(canvasObject.transform, "Student", "컴퓨터공학과   ·   특별 보충 연구 미션", 27, new Color32(80, 87, 85, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 132), new Vector2(880, 50), font, TextAlignmentOptions.Center);
        MakeLabel(canvasObject.transform, "Score", score, 30, new Color32(37, 66, 91, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 42), new Vector2(900, 58), font, TextAlignmentOptions.Center);
        MakeLabel(canvasObject.transform, "Grade", grade, 142, grade == "A+" ? new Color32(32, 105, 77, 255) : grade == "B+" ? new Color32(37, 91, 146, 255) : new Color32(158, 59, 53, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -83), new Vector2(520, 180), font, TextAlignmentOptions.Center);
        MakeLabel(canvasObject.transform, "Ending", ending, 27, new Color32(61, 62, 56, 255), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -208), new Vector2(900, 64), font, TextAlignmentOptions.Center);
        stamp = MakeLabel(canvasObject.transform, "Official stamp", complete ? "학과장\n인" : "진행\n중", 34, new Color32(176, 56, 49, 235), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-510, 275), new Vector2(150, 150), font, TextAlignmentOptions.Center).rectTransform;
        stamp.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
        stampTime = 0;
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
