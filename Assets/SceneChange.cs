using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class SceneChange : MonoBehaviour
{
    [Header("이동할 씬 이름")]
    public string targetSceneName;

    private bool isPlayerNearby = false;

    // 무엇이든 문 영역(Trigger) 안에 들어오면 감지!
    private void OnTriggerEnter(Collider other)
    {
        isPlayerNearby = true;
        Debug.Log(targetSceneName + " 문 영역 진입! (E키를 누르면 이동합니다)");
    }

    // 영역에서 나갔을 때
    private void OnTriggerExit(Collider other)
    {
        isPlayerNearby = false;
        Debug.Log("문 영역에서 벗어남");
    }

    void Update()
    {
        // 문 근처에서 E키를 누르면 씬 이동
        if (isPlayerNearby && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (!string.IsNullOrEmpty(targetSceneName))
            {
                Debug.Log(targetSceneName + " 씬으로 이동합니다!");
                SceneManager.LoadScene(targetSceneName);
            }
        }
    }
}