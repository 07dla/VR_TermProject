using UnityEngine;
using UnityEngine.InputSystem;

public sealed class OrderAndAlignmentMission : MonoBehaviour
{
    [SerializeField] private float duration = 60f;
    [SerializeField] private Animator professorAnimator; // [추가] 서정일 교수님 Animator 연결 칸

    private Camera playerCamera;
    private ArrangementItem held;
    private PlacementMarker[] markers;
    private ArrangementItem[] items;
    private float remaining;
    private int score;
    private bool complete;
    private bool active;
    private Vector2 deskMinimum;
    private Vector2 deskMaximum;
    private bool hasDeskBounds;

    private void Start()
    {
        if (GameProgress.SeoComplete)
        {
            complete = true;
            MissionHUD.Instance?.ShowAlreadyCompleted("서정일 교수님의 정리정돈 미션", GameProgress.SeoScore);
            return;
        }

        playerCamera = Camera.main;
        markers = FindObjectsByType<PlacementMarker>(FindObjectsSortMode.None);
        CacheDeskBounds();
        items = FindObjectsByType<ArrangementItem>(FindObjectsSortMode.None);
        remaining = duration;
        MissionHUD.Instance?.SetTitle("01  /  규격과 정리정돈");
        RefreshObjective();
        MissionHUD.Instance?.SetTimer(remaining, duration);
        MissionHUD.Instance?.SetAffinity(0);
        MissionHUD.Instance?.ShowQuestBriefing("서정일 교수님의 연구실", "연구의 기본은 정리정돈이다!", "흩어진 실험 도구 6개를 각각 알맞은 위치에 놓으세요.",
            "• 푸르게 빛나는 물체를 조준하고 왼쪽 클릭으로 집기\n• 집으면 주황색 가이드가 놓을 위치를 알려줍니다\n• 물체를 해당 위치에 놓으면 정리 완료\n• 오른쪽 클릭으로 내려놓기 · 제한 시간 60초 (VR Grip: hold to pick, release to place)", "난이도  ★★★☆☆", "♡ 0 / 100", BeginQuest);
    }

    private void BeginQuest()
    {
        active = true;
        remaining = duration;
        foreach (ArrangementItem item in items) if (item != null) item.SetQuestGlow(true);
        MissionHUD.Instance?.Feedback("퀘스트 시작! 푸르게 빛나는 물체를 정리하세요.", true);
    }

    private void Update()
    {
        if (complete || !active) return;
        remaining -= Time.deltaTime;
        MissionHUD.Instance?.SetTimer(remaining, duration);
        if (remaining <= 0) { Finish(false); return; }
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        bool mousePickPressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool gripPickPressed = PlayerMove.IsVRGripPressed();
        if ((mousePickPressed || gripPickPressed) && held == null)
        {
            if (Physics.Raycast(ray, out RaycastHit hit, 6f))
            {
                held = hit.collider.GetComponentInParent<ArrangementItem>();
                if (held != null && !held.placed)
                {
                    HighlightTarget(held.itemId);
                    held.SetSelected(true);
                    MissionHUD.Instance?.Feedback(held.itemId + " 선택됨 · 주황색 가이드에 맞추세요", true);
                }
            }
        }
        if (held != null)
        {
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
            {
                DropHeldItem();
                return;
            }
            if (PlayerMove.IsVRShieldHeld() &&
                PlayerMove.TryGetVRRightControllerPose(playerCamera, out Vector3 handPosition, out Quaternion handRotation))
            {
                held.transform.position = handPosition + handRotation * Vector3.forward * 0.75f - playerCamera.transform.right * 0.15f + playerCamera.transform.up * 0.18f;
            }
            else
            {
                Plane tablePlane = new Plane(Vector3.up, new Vector3(0, 1.02f, 0));
                if (tablePlane.Raycast(ray, out float enter) && enter >= 0f && enter <= 6f)
                {
                    Vector3 point = ray.GetPoint(enter);
                    if (hasDeskBounds)
                    {
                        point.x = Mathf.Clamp(point.x, deskMinimum.x, deskMaximum.x);
                        point.z = Mathf.Clamp(point.z, deskMinimum.y, deskMaximum.y);
                    }
                    held.transform.position = new Vector3(point.x, 1.02f, point.z);
                }
            }
            bool mouseReleased = Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
            if (mouseReleased || PlayerMove.IsVRGripReleased()) TryPlace(held);
        }
    }

    private void CacheDeskBounds()
    {
        hasDeskBounds = false;
        if (markers == null || markers.Length == 0) return;

        float minX = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float minZ = float.PositiveInfinity;
        float maxZ = float.NegativeInfinity;
        foreach (PlacementMarker marker in markers)
        {
            if (marker == null) continue;
            Vector3 position = marker.transform.position;
            minX = Mathf.Min(minX, position.x);
            maxX = Mathf.Max(maxX, position.x);
            minZ = Mathf.Min(minZ, position.z);
            maxZ = Mathf.Max(maxZ, position.z);
        }

        if (float.IsInfinity(minX)) return;
        const float deskMargin = 0.6f;
        deskMinimum = new Vector2(minX - deskMargin, minZ - deskMargin);
        deskMaximum = new Vector2(maxX + deskMargin, maxZ + deskMargin);
        hasDeskBounds = true;
    }
    private void DropHeldItem()
    {
        ArrangementItem dropped = held;
        held = null;
        dropped.SetSelected(false);
        ClearTargetHighlight();
        dropped.transform.position = new Vector3(dropped.transform.position.x, 0.12f, dropped.transform.position.z);
        score = Mathf.Max(0, score - 15);
        MissionHUD.Instance?.SetAffinity(score);
        MissionHUD.Instance?.Feedback("앗, 바닥에 떨어뜨렸네… 호감도 -15", false);

        if (professorAnimator != null) professorAnimator.SetTrigger("OnFail"); // [추가] 바닥에 떨어뜨릴 때 화냄

        RefreshObjective();
    }

    private void TryPlace(ArrangementItem item)
    {
        held = null;
        item.SetSelected(false);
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
        if (correctZone)
        {
            item.transform.position = best.transform.position;
            item.placed = true; best.occupied = true; score = Mathf.Min(100, score + 17);
            item.SetQuestGlow(false);
            MissionHUD.Instance?.SetAffinity(score);
            MissionHUD.Instance?.Feedback("음, 자네 제법 기본기가 되어있군!", true);

            if (professorAnimator != null) professorAnimator.SetTrigger("OnSuccess"); // [추가] 올바른 위치에 놓았을 때 박수

            if (AllPlaced()) Finish(true);
            else RefreshObjective();
        }
        else
        {
            item.transform.position = item.originalPosition;
            item.transform.rotation = item.originalRotation;
            score = Mathf.Max(0, score - (correctZone ? 12 : 8));
            MissionHUD.Instance?.SetAffinity(score);
            MissionHUD.Instance?.Feedback("흠흠… 이 물체에 맞는 주황색 위치에 놓게.", false);

            if (professorAnimator != null) professorAnimator.SetTrigger("OnFail"); // [추가] 잘못된 위치에 놓았을 때 화냄
        }
    }

    private void HighlightTarget(string itemId)
    {
        foreach (ArrangementItem item in items) if (item != null) item.SetSelected(item == held);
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
        MissionHUD.Instance?.SetObjective("정리 " + placed + "/" + items.Length + "  ·  각 물체를 주황색 가이드 위치에 놓으세요.");
    }

    private void Finish(bool success)
    {
        complete = true;
        GameProgress.Complete("Seo", score);
        if (!success)
        {
            if (professorAnimator != null) professorAnimator.SetTrigger("OnFail"); // [추가] 시간 초과 실패 시 화냄
            MissionHUD.Instance?.ShowTimeOver();
        }
        MissionHUD.Instance?.SetObjective(success ? "미션 완료 · 복도로 나가 다음 연구실을 선택하세요." : "시간 종료 · 배치 점수를 기록했습니다. 복도로 돌아가세요.");
        if (success) MissionHUD.Instance?.ShowMissionClear(score);
        else MissionHUD.Instance?.Feedback("시간 종료", false);
    }
}