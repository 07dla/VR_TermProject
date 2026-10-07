using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LostUSBMission : MonoBehaviour
{
    [SerializeField] private float duration = 60f;
    private Camera playerCamera;
    private float remaining;
    private int score = 100;
    private bool complete;
    private void Start()
    {
        playerCamera = Camera.main; remaining = duration;
        MissionHUD.Instance?.SetTitle("03  /  국제 학회 발표 · USB 수색");
        MissionHUD.Instance?.SetObjective("60초 안에 동아대 로고가 새겨진 황금 USB를 찾아 클릭하세요.");
        MissionHUD.Instance?.SetTimer(remaining, duration);
    }
    private void Update()
    {
        if (complete) return;
        remaining -= Time.deltaTime; MissionHUD.Instance?.SetTimer(remaining, duration);
        if (remaining <= 0) { Finish(false); return; }
        if (playerCamera == null || Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        if (!Physics.Raycast(ray, out RaycastHit hit, 7f)) return;
        SearchableUSB usb = hit.collider.GetComponentInParent<SearchableUSB>();
        if (usb == null) return;
        if (usb.isAuthentic)
        {
            MissionHUD.Instance?.Feedback("찾았군! 자네는 우리 과의 구원자야!", true);
            Finish(true);
        }
        else
        {
            score = Mathf.Max(0, score - 18);
            MissionHUD.Instance?.Feedback(usb.description + " · 가짜 USB입니다.", false);
            usb.gameObject.SetActive(false);
        }
    }
    private void Finish(bool success)
    {
        complete = true;
        GameProgress.Complete("Ock", score);
        MissionHUD.Instance?.SetObjective(success ? "미션 완료 · 복도로 나가 학과사무실로 향하세요." : "시간 종료 · 점수를 기록했습니다. 복도로 돌아가세요.");
        if (!success) MissionHUD.Instance?.Feedback("시간이 다 됐습니다.", false);
    }
}
