using System.Collections.Generic;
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
    private readonly List<Transform> students = new List<Transform>();

    private void Start()
    {
        playerCamera = GetComponent<Camera>();
        BuildOverlay();
        CacheStudentsAndAttachWalkers();
    }

    private void Update()
    {
        if (Time.time >= scanAt)
        {
            scanAt = Time.time + 0.25f;
            FindNearestStudent();
        }
        bool inRange = nearest != null && playerCamera != null && (playerCamera.transform.position - nearest.position).sqrMagnitude < 7.84f;
        string promptText = inRange ? "[ Q / B ] 학생에게 말을 걸기" : string.Empty;
        if (prompt != null && prompt.text != promptText) prompt.text = promptText;
        if ((inRange && Keyboard.current?.qKey.wasPressedThisFrame == true) || (inRange && PlayerMove.IsVRInteractPressed()))
        {
            const string message = "이 복도에는 세 분의 전설적인 교수님이 계세요!\n연구실에 들어가 특별 미션을 공략해 보세요.";
            if (dialogue != null && dialogue.text != message) dialogue.text = message;
            dialogueUntil = Time.unscaledTime + 4f;
        }
        if (dialogue != null && dialogueUntil > 0f && Time.unscaledTime >= dialogueUntil)
        {
            dialogueUntil = 0f;
            if (dialogue.text.Length > 0) dialogue.text = string.Empty;
        }
    }

    private void FindNearestStudent()
    {
        nearest = null;
        float bestSqrDistance = float.MaxValue;
        Vector3 playerPosition = playerCamera != null ? playerCamera.transform.position : transform.position;
        for (int i = 0; i < students.Count; i++)
        {
            Transform candidate = students[i];
            if (candidate == null) continue;
            float sqrDistance = (playerPosition - candidate.position).sqrMagnitude;
            if (sqrDistance >= bestSqrDistance) continue;
            bestSqrDistance = sqrDistance;
            nearest = candidate;
        }
    }

    private void CacheStudentsAndAttachWalkers()
    {
        GameObject[] objects = GameObject.FindGameObjectsWithTag("Untagged");
        for (int i = 0; i < objects.Length; i++)
        {
            GameObject candidate = objects[i];
            if (!candidate.name.StartsWith("Background student ·")) continue;
            students.Add(candidate.transform);
            if (candidate.GetComponent<HallwayStudentWalker>() == null)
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
