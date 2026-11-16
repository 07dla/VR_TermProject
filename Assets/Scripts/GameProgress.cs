using UnityEngine;

public static class GameProgress
{
    private const string Prefix = "VR_TermProject_";

    // Progress is shared between scenes during one run, but old PlayerPrefs values
    // must not unlock the department office when a new game/editor session starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void BeginFreshRun()
    {
        ResetRun();
    }

    public static bool SeoComplete => PlayerPrefs.GetInt(Prefix + "SeoDone", 0) == 1;
    public static bool LeeComplete => PlayerPrefs.GetInt(Prefix + "LeeDone", 0) == 1;
    public static bool OckComplete => PlayerPrefs.GetInt(Prefix + "OckDone", 0) == 1;
    public static bool AllComplete => SeoComplete && LeeComplete && OckComplete;
    public static int SeoScore => PlayerPrefs.GetInt(Prefix + "SeoScore", 0);
    public static int LeeScore => PlayerPrefs.GetInt(Prefix + "LeeScore", 0);
    public static int OckScore => PlayerPrefs.GetInt(Prefix + "OckScore", 0);
    public static int TotalScore => SeoScore + LeeScore + OckScore;

    public static void Complete(string missionId, int score)
    {
        // Keep the saved key names identical to the public properties above.
        // PlayerPrefs keys are case-sensitive on some platforms.
        string id = missionId.ToLowerInvariant() switch
        {
            "seo" => "Seo",
            "lee" => "Lee",
            "ock" => "Ock",
            _ => null
        };
        if (string.IsNullOrEmpty(id))
        {
            Debug.LogError("Unknown mission id: " + missionId);
            return;
        }

        PlayerPrefs.SetInt(Prefix + id + "Done", 1);
        PlayerPrefs.SetInt(Prefix + id + "Score", Mathf.Clamp(score, 0, 100));
        PlayerPrefs.Save();
    }

    public static void ResetRun()
    {
        foreach (string key in new[] { "SeoDone", "LeeDone", "OckDone", "SeoScore", "LeeScore", "OckScore" })
            PlayerPrefs.DeleteKey(Prefix + key);
        PlayerPrefs.Save();
    }

    public static string Grade
    {
        get
        {
            if (!AllComplete) return "미완료";
            float average = TotalScore / 3f;
            if (average >= 90f) return "A+";
            if (average >= 60f) return "B+";
            return "F";
        }
    }

    public static float GradePoint
    {
        get
        {
            switch (Grade)
            {
                case "A+": return 4.5f;
                case "B+": return 3.5f;
                case "F": return 0f;
                default: return 0f;
            }
        }
    }

    public static string EndingLine
    {
        get
        {
            switch (Grade)
            {
                case "A+": return "자네, 대학원 진학해볼 생각 없는가?";
                case "B+": return "다음 학기엔 더 노력하게나.";
                case "F": return "재수강 때 보세. 연구실 청소부터 시작하게.";
                default: return "세 연구실의 보충 미션을 모두 완료하면 성적을 확인할 수 있습니다.";
            }
        }
    }
}
