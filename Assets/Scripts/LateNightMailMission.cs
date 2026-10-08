using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LateNightMailMission : MonoBehaviour
{
    private Camera playerCamera;
    private float battery = 60f;
    private float hazardCooldown = 5f;
    private int deliveries;
    private int score = 100;
    private int affinity;
    private bool carrying;
    private bool qteActive;
    private readonly Key[] qteSequence = new Key[4];
    private int qteStep;
    private float qteDeadline;
    private bool qteComplete;
    private bool questionPending;
    private float questionDeadline;
    private float qteRetryAt;
    private bool complete;
    private GameObject carriedCan;
    private bool active;
    private bool introduced;

    private readonly Key[] qteKeys = { Key.W, Key.A, Key.S, Key.D, Key.Space };
    private Transform professorPoint;
    private Transform fridgePoint;

    private void Start()
    {
        playerCamera = Camera.main;
        GameObject professor = GameObject.Find("이양민 교수님 · 심야 연구 캐릭터");
        professorPoint = professor != null ? professor.transform : null;
        GameObject fridge = GameObject.Find("Research refrigerator");
        fridgePoint = fridge != null ? fridge.transform : null;
        AddLateNightDisplayEffects();
        MissionHUD.Instance?.SetTitle("02  /  메일 확인 · 에너지 배달");
        MissionHUD.Instance?.SetObjective("냉장고 음료를 교수님께 배달하고 메일 응대 미션을 완료하세요.");
        RefreshHUD();
        affinity=0; MissionHUD.Instance?.SetAffinity(0);
        MissionHUD.Instance?.HideTimerDisplay();
        OpenBriefing();
    }

    private void AddLateNightDisplayEffects()
    {
        Transform sceneRoot = transform.root;
        foreach (Transform child in sceneRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "Monitor screen" && child.name != "Monitor status line" && child.name != "Laptop display glow") continue;
            if (child.GetComponent<MonitorScreenPulse>() == null) child.gameObject.AddComponent<MonitorScreenPulse>();
        }
    }

    private void Update()
    {
        if (complete) return;
        if (!introduced)
        {
            bool near = playerCamera != null && professorPoint != null && Vector3.Distance(playerCamera.transform.position, professorPoint.position) < 3.2f;
            MissionHUD.Instance?.SetInteractionPrompt(near ? "[ E ] 이양민 교수님께 말을 건다" : string.Empty);
            if (near && Keyboard.current?.eKey.wasPressedThisFrame == true) OpenBriefing();
            return;
        }
        if (!active) return;
        hazardCooldown -= Time.deltaTime;
        if (battery <= 0) { Finish(false); return; }

        bool nearProfessor = playerCamera != null && professorPoint != null && Vector3.Distance(playerCamera.transform.position, professorPoint.position) < 3.2f;
        bool nearFridge = playerCamera != null && fridgePoint != null && Vector3.Distance(playerCamera.transform.position, fridgePoint.position) < 3.4f;
        string interaction = carrying && nearProfessor ? "[ E ] 음료 전달하기"
            : !carrying && nearFridge ? "[ E ] 몬스터 에너지 음료 받기"
            : carrying ? "음료를 교수님께 가져가세요."
            : string.Empty;
        MissionHUD.Instance?.SetInteractionPrompt(interaction);

        HandleQTE();
        if (questionPending)
        {
            float responseTime = questionDeadline - Time.unscaledTime;
            MissionHUD.Instance?.SetRapidReplyCountdown(responseTime);
            if (responseTime <= 0f)
            {
                if (MissionHUD.Instance != null) MissionHUD.Instance.CompleteRapidReplyPrompt(false);
                else ResolveRapidReply(false);
            }
        }
        if (deliveries > 0 && !qteComplete && !qteActive && !questionPending && Time.time >= qteRetryAt) StartQTE();
        if (!questionPending) HandleInteraction();
        SpawnPaperHazard();
        if (carrying && playerCamera != null && carriedCan != null)
        {
            carriedCan.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 0.75f - playerCamera.transform.up * 0.22f;
            carriedCan.transform.rotation = playerCamera.transform.rotation;
        }
    }

    private void OpenBriefing()
    {
        introduced = true;
        MissionHUD.Instance?.ShowQuestBriefing("이양민 교수님의 심야 연구실", "자네, 내 메일 확인했나? 몬스터는?", "밤샘 코딩 중인 교수님의 에너지와 받은 편지함을 지켜내세요.",
            "• 냉장고 음료를 교수님 책상까지 배달 (E)\n• 배달하면 배터리 충전\n• 날아오는 과제 폭탄은 좌우로 피하거나 SHIFT 방패로 막기\n• W/A/S/D/SPACE 입력 연속 성공 후 2초 안에 ‘네, 교수님!’ 클릭\n• 배터리가 0%가 되기 전에 음료 2회 전달과 칼답을 완료하세요", "난이도  ★★★★☆", "♡ 0 / 100", BeginQuest);
    }

    private void BeginQuest() { active = true; battery=60f; hazardCooldown=3f; RefreshHUD(); MissionHUD.Instance?.Feedback("메일 148통 · 배터리 관리 업무 시작!", true); }

    private void HandleInteraction()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame || playerCamera == null) return;
        if (!carrying && fridgePoint != null && Vector3.Distance(playerCamera.transform.position, fridgePoint.position) < 3.4f)
        {
            carrying = true;
            carriedCan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            carriedCan.name = "Carried energy drink";
            carriedCan.transform.localScale = new Vector3(0.16f, 0.19f, 0.16f);
            Renderer r = carriedCan.GetComponent<Renderer>();
            r.material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(53, 125, 88, 255) };
            Collider c = carriedCan.GetComponent<Collider>(); if (c != null) Destroy(c);
            MissionHUD.Instance?.Feedback("음료를 챙겼습니다. 교수님께 전달하세요!", true);
            RefreshHUD();
            return;
        }
        if (carrying && professorPoint != null && Vector3.Distance(playerCamera.transform.position, professorPoint.position) < 3.2f)
        {
            carrying = false; if (carriedCan != null) Destroy(carriedCan);
            deliveries++; battery = Mathf.Min(100f, battery + 32f); score = Mathf.Min(100, score + 8);
            affinity=Mathf.Min(100,affinity+20); MissionHUD.Instance?.SetAffinity(affinity);
            MissionHUD.Instance?.Feedback("전달 완료! 배터리를 충전했습니다.", true);
            if (deliveries == 1) StartQTE();
            if (deliveries >= 2 && qteComplete) Finish(true);
            RefreshHUD();
        }
    }

    private void StartQTE()
    {
        qteActive = true;
        qteStep = 0;
        for (int i = 0; i < qteSequence.Length; i++)
        {
            Key next;
            do { next = qteKeys[Random.Range(0, qteKeys.Length)]; }
            while (i > 0 && next == qteSequence[i - 1]);
            qteSequence[i] = next;
        }
        qteDeadline = Time.time + 1.65f;
        ShowQTEPrompt();
    }

    private void HandleQTE()
    {
        if (!qteActive || Keyboard.current == null) return;
        if (Time.time > qteDeadline)
        {
            FailQTE("답장이 늦었네. 배터리도 5% 줄었어.");
            return;
        }
        Key? pressed = PressedQTEKey();
        if (!pressed.HasValue) return;
        if (pressed.Value == qteSequence[qteStep])
        {
            qteStep++;
            if (qteStep >= qteSequence.Length)
            {
                qteActive = false;
                questionPending = true;
                questionDeadline = Time.unscaledTime + 2f;
                MissionHUD.Instance?.ShowRapidReplyPrompt(ResolveRapidReply);
                return;
            }
            qteDeadline = Time.time + 1.65f;
            ShowQTEPrompt();
        }
        else
        {
            FailQTE("오타! 순서를 놓쳐 배터리 5%를 잃었습니다.");
        }
    }

    private void ResolveRapidReply(bool affirmative)
    {
        if (!questionPending) return;
        questionPending = false;
        if (!affirmative)
        {
            FailQTE("답장이 늦거나 엉뚱했네. 배터리와 호감도가 줄었어.");
            return;
        }

        qteComplete = true;
        battery = Mathf.Min(100f, battery + 10f);
        score = Mathf.Min(100, score + 10);
        affinity = Mathf.Min(100, affinity + 20);
        MissionHUD.Instance?.SetAffinity(affinity);
        MissionHUD.Instance?.Feedback("네, 교수님! 즉시 회신 성공.", true);
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "% · 음료 전달 " + deliveries + "/2 · 한 번 더 전달하세요.");
        if (deliveries >= 2) Finish(true);
    }

    private void FailQTE(string message)
    {
        qteActive = false;
        score = Mathf.Max(0, score - 12);
        affinity=Mathf.Max(0,affinity-12); MissionHUD.Instance?.SetAffinity(affinity);
        battery = Mathf.Max(0, battery - 5f);
        MissionHUD.Instance?.Feedback(message, false);
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "% · 냉장고에서 음료를 가져와 교수님께 두 번 전달하세요.");
        qteRetryAt = Time.time + 1.2f;
    }

    private void ShowQTEPrompt()
    {
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "%  ·  칼답 " + (qteStep + 1) + "/" + qteSequence.Length + "  ·  " + KeyLabel(qteSequence[qteStep]));
    }

    private Key? PressedQTEKey()
    {
        if (Keyboard.current == null) return null;
        foreach (Key key in qteKeys)
            if (WasPressed(key)) return key;
        return null;
    }

    private bool WasPressed(Key key)
    {
        switch (key)
        {
            case Key.W: return Keyboard.current.wKey.wasPressedThisFrame;
            case Key.A: return Keyboard.current.aKey.wasPressedThisFrame;
            case Key.S: return Keyboard.current.sKey.wasPressedThisFrame;
            case Key.D: return Keyboard.current.dKey.wasPressedThisFrame;
            default: return Keyboard.current.spaceKey.wasPressedThisFrame;
        }
    }

    private void SpawnPaperHazard()
    {
        if (hazardCooldown > 0 || playerCamera == null || professorPoint == null) return;
        hazardCooldown = Random.Range(4.5f, 7f);
        bool volley = Random.value > 0.55f;
        int count = volley ? Random.Range(2,4) : 1;
        MissionHUD.Instance?.Feedback(volley ? "과제 폭탄! 좌우로 피하세요!" : "새 과제가 날아옵니다!", false);
        Vector3 toward = (playerCamera.transform.position-professorPoint.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up,toward).normalized;
        for(int i=0;i<count;i++)
        {
            Vector3 from = professorPoint.position + new Vector3(Random.Range(-1.2f,1.2f),1.2f,-0.9f) + right*((i-(count-1)*0.5f)*0.34f);
            Vector3 target = playerCamera.transform.position + toward*0.65f + right*((i-(count-1)*0.5f)*0.85f);
            GameObject paper=GameObject.CreatePrimitive(PrimitiveType.Cube); paper.name="Incoming assignment · " +(i+1);
            paper.transform.position=from; paper.transform.localScale=new Vector3(0.68f,0.035f,0.78f);
            Material paperMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(255, 231, 156, 255), enableInstancing = true };
            paperMaterial.EnableKeyword("_EMISSION");
            paperMaterial.SetColor("_EmissionColor", new Color(1f, 0.38f, 0.04f) * 1.6f);
            paper.GetComponent<Renderer>().material = paperMaterial;
            Collider c=paper.GetComponent<Collider>(); if(c!=null) Destroy(c);
            PaperHazard h=paper.AddComponent<PaperHazard>(); h.Initialize(target,playerCamera.transform,this,Random.Range(4.2f,5.2f),right*Random.Range(-1.1f,1.1f),Random.Range(0.8f,1.8f));
        }
    }

    public void HitByPaper()
    {
        if (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
        {
            score = Mathf.Min(100, score + 2);
            MissionHUD.Instance?.Feedback("방패 방어 성공! SHIFT를 유지해 과제를 막았습니다.", true);
            return;
        }
        score = Mathf.Max(0, score - 12);
        affinity=Mathf.Max(0,affinity-12); MissionHUD.Instance?.SetAffinity(affinity);
        battery = Mathf.Max(0, battery - 12f);
        MissionHUD.Instance?.Feedback("과제 파일에 맞았습니다! 호감도 -12 · 옆으로 피하세요.", false);
        RefreshHUD();
    }

    private void RefreshHUD()
    {
        if (qteActive)
        {
            ShowQTEPrompt();
            return;
        }
        string drink = carrying ? "음료 보유" : "냉장고에서 음료 받기";
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "%   ·   " + drink + "   ·   전달 " + deliveries + "/2");
    }

    private void Finish(bool success)
    {
        complete = true;
        questionPending = false;
        MissionHUD.Instance?.DismissRapidReplyPrompt();
        if (carriedCan != null) Destroy(carriedCan);
        GameProgress.Complete("Lee", score);
        MissionHUD.Instance?.SetInteractionPrompt(string.Empty);
        MissionHUD.Instance?.SetObjective(success ? "미션 완료 · 복도로 나가 다음 연구실을 선택하세요." : "배터리 방전 · 점수를 기록했습니다. 복도로 돌아가세요.");
        MissionHUD.Instance?.Feedback(success ? "빠른 답장과 배달 완료  ·  " + score + "점" : "배터리가 방전되었습니다.", success);
    }

    private static string KeyLabel(Key key) => key == Key.Space ? "SPACE" : key.ToString().ToUpperInvariant();
}
