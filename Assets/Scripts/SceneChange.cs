using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;
// UnityEngine.UI 구문 추가
using UnityEngine.UI;

public class SceneChange : MonoBehaviour
{
    [Header("이동할 씬 이름")]
    public string targetSceneName = "01_Stage_Seo";
    [Header("진행 조건")]
    public bool requiresAllMissions = false;

    [Header("안내 팝업 설정")]
    public string promptMessage = "E키를 눌러 서정일 교수님 연구실 입장";
    public TextMeshProUGUI promptTextUI;
    public Image popupBackgroundUI; // 반투명 배경 연결용 추가

    private bool isPlayerNearby = false;
    private bool isTransitioning = false;
    private bool blockedMessage;
    private Collider proximityTrigger;
    private PlayerMove player;
    private Texture2D fadeTexture;
    private float alpha = 0.0f;

    private void Awake()
    {
        foreach (Collider candidate in GetComponents<Collider>())
            if (candidate.isTrigger) { proximityTrigger = candidate; break; }
        fadeTexture = new Texture2D(1, 1);
        fadeTexture.SetPixel(0, 0, Color.black);
        fadeTexture.Apply();

        // 시작 시 텍스트와 배경 모두 끄기
        SetActivePopup(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        isPlayerNearby = true;
        blockedMessage = false;
        
        if (promptTextUI != null) promptTextUI.text = promptMessage;
        
        // 팝업 켜기
        SetActivePopup(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        isPlayerNearby = false;
        blockedMessage = false;
        // 팝업 끄기
        SetActivePopup(false);
    }

    void Update()
    {
        // Corridor doors share one popup, so their proximity must stay event-driven;
        // polling every door would let an unrelated door hide the active prompt.
        if (promptTextUI == null && player == null) player = FindFirstObjectByType<PlayerMove>();
        if (promptTextUI == null && player != null && proximityTrigger != null)
        {
            bool wasNearby = isPlayerNearby;
            isPlayerNearby = proximityTrigger.bounds.Contains(player.transform.position);
            if (isPlayerNearby != wasNearby) blockedMessage = false;
            if (MissionHUD.Instance != null)
                MissionHUD.Instance.SetInteractionPrompt(isPlayerNearby ? (blockedMessage ? "먼저 세 연구실의 특별 보충 미션을 모두 완료하세요." : promptMessage) : string.Empty);
        }
        if (isPlayerNearby && !isTransitioning && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (requiresAllMissions && !GameProgress.AllComplete)
            {
                blockedMessage = true;
                if (promptTextUI != null) promptTextUI.text = "먼저 세 연구실의 특별 보충 미션을 모두 완료하세요.";
                else MissionHUD.Instance?.SetInteractionPrompt("먼저 세 연구실의 특별 보충 미션을 모두 완료하세요.");
                return;
            }
            if (!string.IsNullOrEmpty(targetSceneName))
            {
                // 이동 시작 시 팝업 끄기
                SetActivePopup(false);
                StartCoroutine(FadeAndLoadScene());
            }
        }
    }

    // 텍스트와 배경을 한꺼번에 켜고 끄는 편의 함수
    private void SetActivePopup(bool active)
    {
        if (promptTextUI != null) promptTextUI.gameObject.SetActive(active);
        if (popupBackgroundUI != null) popupBackgroundUI.gameObject.SetActive(active);
    }

    IEnumerator FadeAndLoadScene()
    {
        isTransitioning = true;
        float duration = 0.8f;
        float elapsed = 0;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            alpha = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        SceneManager.LoadScene(targetSceneName);
    }

    private void OnGUI()
    {
        if (isTransitioning)
        {
            GUI.color = new Color(0, 0, 0, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), fadeTexture);
        }
    }
}
