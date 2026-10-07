using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OrderAndAlignmentMission : MonoBehaviour
{
    [SerializeField] private float duration = 60f;
    private Camera playerCamera;
    private ArrangementItem held;
    private PlacementMarker[] markers;
    private ArrangementItem[] items;
    private float remaining;
    private int score;
    private bool complete;
    private bool active;

    private void Start()
    {
        playerCamera = Camera.main;
        markers = FindObjectsByType<PlacementMarker>(FindObjectsSortMode.None);
        items = FindObjectsByType<ArrangementItem>(FindObjectsSortMode.None);
        remaining = duration;
        MissionHUD.Instance?.SetTitle("01  /  규격과 정리정돈");
        RefreshObjective();
        MissionHUD.Instance?.SetTimer(remaining, duration);
        MissionHUD.Instance?.SetAffinity(0);
        MissionHUD.Instance?.ShowQuestBriefing("서정일 교수님의 연구실", "연구의 기본은 규격과 정리정돈이다!", "흩어진 실험 도구 6개를 제자리에 정렬하세요.",
            "• 중앙 조준 + 왼쪽 클릭으로 집고 이동\n• Q / E로 각도 조절 · 왼쪽 클릭으로 배치\n• 오른쪽 클릭으로 내려놓기 · 바닥 낙하는 감점\n• 주황색 가이드가 정답 위치입니다 · 제한 시간 60초", "난이도  ★★★☆☆", "♡ 0 / 100", BeginQuest);
    }

    private void BeginQuest() { active = true; remaining = duration; MissionHUD.Instance?.Feedback("퀘스트 시작! 형광 가이드부터 확인하세요.", true); }

    private void Update()
    {
        if (complete || !active) return;
        remaining -= Time.deltaTime;
        MissionHUD.Instance?.SetTimer(remaining, duration);
        if (remaining <= 0) { Finish(false); return; }
        if (playerCamera == null || Mouse.current == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        if (Mouse.current.leftButton.wasPressedThisFrame && held == null)
        {
            if (Physics.Raycast(ray, out RaycastHit hit, 6f))
            {
                held = hit.collider.GetComponentInParent<ArrangementItem>();
                if (held != null && !held.placed)
                {
                    HighlightTarget(held.itemId);
                    MissionHUD.Instance?.Feedback(held.itemId + " 선택됨 · 주황색 가이드에 맞추세요", true);
                }
            }
        }
        if (held != null)
        {
            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                DropHeldItem();
                return;
            }
            Plane tablePlane = new Plane(Vector3.up, new Vector3(0, 1.02f, 0));
            if (tablePlane.Raycast(ray, out float enter))
            {
                Vector3 point = ray.GetPoint(enter);
                held.transform.position = new Vector3(point.x, 1.02f, point.z);
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.qKey.wasPressedThisFrame) held.transform.Rotate(Vector3.up, -15f, Space.World);
                if (Keyboard.current.eKey.wasPressedThisFrame) held.transform.Rotate(Vector3.up, 15f, Space.World);
            }
            if (Mouse.current.leftButton.wasReleasedThisFrame) TryPlace(held);
        }
    }

    private void DropHeldItem()
    {
        ArrangementItem dropped = held;
        held = null;
        ClearTargetHighlight();
        dropped.transform.position = new Vector3(dropped.transform.position.x, 0.12f, dropped.transform.position.z);
        score = Mathf.Max(0, score - 15);
        MissionHUD.Instance?.SetAffinity(score);
        MissionHUD.Instance?.Feedback("앗, 바닥에 떨어뜨렸네… 호감도 -15", false);
        RefreshObjective();
    }

    private void TryPlace(ArrangementItem item)
    {
        held = null;
        ClearTargetHighlight();
        PlacementMarker best = null;
        float bestDistance = float.MaxValue;
        foreach (PlacementMarker marker in markers)
        {
            if (marker.occupied) continue;
            float distance = Vector3.Distance(new Vector3(item.transform.position.x, 0, item.transform.position.z), new Vector3(marker.transform.position.x, 0, marker.transform.position.z));
            if (distance < bestDistance) { bestDistance = distance; best = marker; }
        }
        bool correctZone = best != null && best.expectedItemId == item.itemId && bestDistance <= best.snapRadius;
        bool aligned = correctZone && Quaternion.Angle(item.transform.rotation, best.transform.rotation) <= 14f;
        if (correctZone && aligned)
        {
            item.transform.position = best.transform.position;
            item.transform.rotation = best.transform.rotation;
            item.placed = true; best.occupied = true; score = Mathf.Min(100, score + 17);
            MissionHUD.Instance?.SetAffinity(score);
            MissionHUD.Instance?.Feedback("음, 자네 제법 기본기가 되어있군!", true);
            if (AllPlaced()) Finish(true);
            else RefreshObjective();
        }
        else
        {
            item.transform.position = item.originalPosition;
            item.transform.rotation = item.originalRotation;
            score = Mathf.Max(0, score - (correctZone ? 12 : 8));
            MissionHUD.Instance?.SetAffinity(score);
            MissionHUD.Instance?.Feedback(correctZone ? "흠흠… 모서리 각도까지 맞추게. Q / E로 회전할 수 있네." : "흠흠… 지정 구역과 규격을 다시 확인하게.", false);
        }
    }

    private void HighlightTarget(string itemId)
    {
        foreach (PlacementMarker marker in markers)
            if (marker != null) marker.SetTargeted(!marker.occupied && marker.expectedItemId == itemId);
    }

    private void ClearTargetHighlight()
    {
        foreach (PlacementMarker marker in markers)
            if (marker != null) marker.SetTargeted(false);
    }

    private bool AllPlaced()
    {
        foreach (ArrangementItem item in items) if (!item.placed) return false;
        return items.Length > 0;
    }

    private void RefreshObjective()
    {
        int placed = 0;
        foreach (ArrangementItem item in items) if (item.placed) placed++;
        MissionHUD.Instance?.SetObjective("정렬 " + placed + "/" + items.Length + "  ·  조준해 드래그, Q/E로 방향을 황동 가이드에 맞추세요.");
    }

    private void Finish(bool success)
    {
        complete = true;
        GameProgress.Complete("Seo", score);
        MissionHUD.Instance?.SetObjective(success ? "미션 완료 · 복도로 나가 다음 연구실을 선택하세요." : "시간 종료 · 배치 점수를 기록했습니다. 복도로 돌아가세요.");
        MissionHUD.Instance?.Feedback(success ? "정리 완료  ·  " + score + "점" : "시간 종료", success);
    }
}
