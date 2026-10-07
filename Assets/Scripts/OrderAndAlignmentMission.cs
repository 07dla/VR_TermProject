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

    private void Start()
    {
        playerCamera = Camera.main;
        markers = FindObjectsByType<PlacementMarker>(FindObjectsSortMode.None);
        items = FindObjectsByType<ArrangementItem>(FindObjectsSortMode.None);
        remaining = duration;
        MissionHUD.Instance?.SetTitle("01  /  규격과 정리정돈");
        MissionHUD.Instance?.SetObjective("흩어진 실험 도구·논문·커피잔 6개를 책상 구역에 정렬하세요.");
        MissionHUD.Instance?.SetTimer(remaining, duration);
    }

    private void Update()
    {
        if (complete) return;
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
                if (held != null && !held.placed) MissionHUD.Instance?.Feedback(held.itemId + " 선택됨", true);
            }
        }
        if (held != null)
        {
            Plane tablePlane = new Plane(Vector3.up, new Vector3(0, 1.02f, 0));
            if (tablePlane.Raycast(ray, out float enter))
            {
                Vector3 point = ray.GetPoint(enter);
                held.transform.position = new Vector3(point.x, 1.02f, point.z);
            }
            if (Mouse.current.leftButton.wasReleasedThisFrame) TryPlace(held);
        }
    }

    private void TryPlace(ArrangementItem item)
    {
        held = null;
        PlacementMarker best = null;
        float bestDistance = float.MaxValue;
        foreach (PlacementMarker marker in markers)
        {
            if (marker.occupied) continue;
            float distance = Vector3.Distance(new Vector3(item.transform.position.x, 0, item.transform.position.z), new Vector3(marker.transform.position.x, 0, marker.transform.position.z));
            if (distance < bestDistance) { bestDistance = distance; best = marker; }
        }
        if (best != null && best.expectedItemId == item.itemId && bestDistance <= best.snapRadius)
        {
            item.transform.position = best.transform.position;
            item.transform.rotation = best.transform.rotation;
            item.placed = true; best.occupied = true; score = Mathf.Min(100, score + 17);
            MissionHUD.Instance?.Feedback("음, 자네 제법 기본기가 되어있군!", true);
            if (AllPlaced()) Finish(true);
        }
        else
        {
            item.transform.position = item.originalPosition; score = Mathf.Max(0, score - 8);
            MissionHUD.Instance?.Feedback("흠흠… 지정 구역과 규격을 다시 확인하게.", false);
        }
    }

    private bool AllPlaced()
    {
        foreach (ArrangementItem item in items) if (!item.placed) return false;
        return items.Length > 0;
    }

    private void Finish(bool success)
    {
        complete = true;
        GameProgress.Complete("Seo", score);
        MissionHUD.Instance?.SetObjective(success ? "미션 완료 · 복도로 나가 다음 연구실을 선택하세요." : "시간 종료 · 배치 점수를 기록했습니다. 복도로 돌아가세요.");
        MissionHUD.Instance?.Feedback(success ? "정리 완료  ·  " + score + "점" : "시간 종료", success);
    }
}
