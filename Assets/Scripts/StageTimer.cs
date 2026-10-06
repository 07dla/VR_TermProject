using System.Collections;
using UnityEngine;
using TMPro;

public class StageTimer : MonoBehaviour
{
    [Header("제한시간 (초)")]
    public float timeRemaining = 60f;
    public bool isTimerRunning = false;

    [Header("UI 연결")]
    public TextMeshProUGUI timerText;

    void Start()
    {
        isTimerRunning = true;
    }

    void Update()
    {
        if (isTimerRunning)
        {
            if (timeRemaining > 0)
            {
                timeRemaining -= Time.deltaTime;
                UpdateTimerDisplay(timeRemaining);
            }
            else
            {
                timeRemaining = 0;
                isTimerRunning = false;
                UpdateTimerDisplay(timeRemaining);
                OnTimeOut();
            }
        }
    }

    void UpdateTimerDisplay(float timeToDisplay)
    {
        float seconds = Mathf.FloorToInt(timeToDisplay % 60);
        float fraction = Mathf.FloorToInt((timeToDisplay * 100) % 100);
        
        if (timerText != null)
        {
            timerText.text = string.Format("남은 시간: {0:00}:{1:00}", seconds, fraction);
        }
    }

    void OnTimeOut()
    {
        Debug.Log("[STAGE 1] 제한시간 종료!");
        // 추후 정산 결과 창 표시 로직 연결 예정
    }
}