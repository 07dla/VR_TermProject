using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Adds slow patrols and a nearby Q interaction to the corridor students.</summary>
public sealed class HallwayStudentInteraction : MonoBehaviour
{
    private Camera playerCamera;
    private TextMeshProUGUI prompt;
    private TextMeshProUGUI dialogue;
    private float dialogueUntil;
    private Transform nearest;
    private float scanAt;

    private void Start()
    {
        playerCamera = GetComponent<Camera>();
        BuildOverlay();
        AttachWalkers();
    }

    private void Update()
    {
        if (Time.time >= scanAt)
        {
            scanAt = Time.time + 0.25f;
            FindNearestStudent();
        }
        bool inRange = nearest != null && playerCamera != null && Vector3.Distance(playerCamera.transform.position, nearest.position) < 2.8f;
        if (prompt != null) prompt.text = inRange ? "[ Q ] 학생에게 말을 걸기" : string.Empty;
        if (inRange && Keyboard.current?.qKey.wasPressedThisFrame == true)
        {
            if (dialogue != null) dialogue.text = "이 복도에는 세 분의 전설적인 교수님이 계세요!\n연구실에 들어가 특별 미션을 공략해 보세요.";
            dialogueUntil = Time.unscaledTime + 4f;
        }
        if (dialogue != null && Time.unscaledTime > dialogueUntil) dialogue.text = string.Empty;
    }

    private void FindNearestStudent()
    {
        nearest = null;
        float best = float.MaxValue;
        GameObject[] students = GameObject.FindGameObjectsWithTag("Untagged");
        foreach (GameObject candidate in students)
        {
            if (!candidate.name.StartsWith("Background student ·")) continue;
            float distance = Vector3.Distance(transform.position, candidate.transform.position);
            if (distance >= best) continue;
            best = distance;
            nearest = candidate.transform;
        }
    }

    private static void AttachWalkers()
    {
        GameObject[] objects = GameObject.FindGameObjectsWithTag("Untagged");
        foreach (GameObject candidate in objects)
        {
            if (!candidate.name.StartsWith("Background student ·") || candidate.GetComponent<HallwayStudentWalker>() != null) continue;
            candidate.AddComponent<HallwayStudentWalker>();
        }
    }

    private void BuildOverlay()
    {
        GameObject canvasObject = new GameObject("Hallway student prompts", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        prompt = MakeText(canvasObject.transform, "Student interaction prompt", 25, new Vector2(0, -192), new Vector2(750, 54));
        dialogue = MakeText(canvasObject.transform, "Student dialogue", 25, new Vector2(0, -105), new Vector2(900, 100));
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, float size, Vector2 position, Vector2 dimensions)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = dimensions;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }
}
