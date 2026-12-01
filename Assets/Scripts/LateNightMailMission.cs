using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LateNightMailMission : MonoBehaviour
{
    [SerializeField] private float duration = 60f;
    [SerializeField] private Animator professorAnimator;
    private Camera playerCamera;
    private float battery = 60f;
    private float remaining;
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

    private readonly Key[] qteKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Space };
    private Transform professorPoint;
    private Transform fridgePoint;

    private void Start()
    {
        GameObject fridge = GameObject.Find("Refrigerator04");
        if (fridge == null) fridge = GameObject.Find("Research refrigerator");
        fridgePoint = fridge != null ? fridge.transform : null;
        if (fridge != null) EnsureFridgeBlockingCollider(fridge);

        if (GameProgress.LeeComplete)
        {
            complete = true;
            MissionHUD.Instance?.ShowAlreadyCompleted("이양민 교수님의 메일 대응 미션", GameProgress.LeeScore);
            return;
        }

        playerCamera = Camera.main;
        GameObject professor = GameObject.Find("이양민 교수님 · 심야 연구 캐릭터");
        professorPoint = professor != null ? professor.transform : null;
        if (professorAnimator == null && professor != null)
            professorAnimator = professor.GetComponentInChildren<Animator>();

        remaining = duration;
        AddLateNightDisplayEffects();
        MissionHUD.Instance?.SetTitle("02  /  메일 확인 · 에너지 배달");
        MissionHUD.Instance?.SetObjective("냉장고 음료를 교수님께 배달하고 메일 응대 미션을 완료하세요.");
        RefreshHUD();
        MissionHUD.Instance?.SetTimer(remaining, duration);
        affinity = 0;
        MissionHUD.Instance?.SetAffinity(0);
        OpenBriefing();
    }

    private static void EnsureFridgeBlockingCollider(GameObject fridge)
    {
        foreach (Collider existing in fridge.GetComponentsInChildren<Collider>(true))
            if (existing != null && !existing.isTrigger) return;

        Renderer[] renderers = fridge.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds worldBounds = new Bounds(fridge.transform.position, Vector3.zero);
        foreach (Renderer item in renderers)
        {
            if (item == null || item.bounds.size.sqrMagnitude < 0.0001f) continue;
            if (!hasBounds) { worldBounds = item.bounds; hasBounds = true; }
            else worldBounds.Encapsulate(item.bounds);
        }
        if (!hasBounds) return;

        worldBounds.Expand(new Vector3(0.04f, 0.04f, 0.04f));
        Transform root = fridge.transform;
        Vector3 firstCorner = root.InverseTransformPoint(worldBounds.min);
        Bounds localBounds = new Bounds(firstCorner, Vector3.zero);
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 worldCorner = new Vector3(
                (corner & 1) == 0 ? worldBounds.min.x : worldBounds.max.x,
                (corner & 2) == 0 ? worldBounds.min.y : worldBounds.max.y,
                (corner & 4) == 0 ? worldBounds.min.z : worldBounds.max.z);
            localBounds.Encapsulate(root.InverseTransformPoint(worldCorner));
        }

        BoxCollider blocker = fridge.AddComponent<BoxCollider>();
        blocker.center = localBounds.center;
        blocker.size = localBounds.size;
    }

    private void AddLateNightDisplayEffects()
    {
        Transform sceneRoot = transform.root;
        foreach (Transform child in sceneRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Energy drink · Monster")
            {
                Renderer canRenderer = child.GetComponent<Renderer>();
                if (canRenderer != null)
                {
                    var colorBlock = new MaterialPropertyBlock();
                    canRenderer.GetPropertyBlock(colorBlock);
                    Color canColor = new Color32(40, 202, 226, 255);
                    colorBlock.SetColor("_BaseColor", canColor);
                    colorBlock.SetColor("_Color", canColor);
                    colorBlock.SetColor("_EmissionColor", canColor * 0.24f);
                    canRenderer.SetPropertyBlock(colorBlock);
                }
                continue;
            }
            if (child.name != "Monitor screen" && child.name != "Monitor status line" && child.name != "Laptop display glow") continue;
            if (child.GetComponent<MonitorScreenPulse>() == null) child.gameObject.AddComponent<MonitorScreenPulse>();
        }
    }

    private void Update()
    {
        if (complete) return;
        if (!active)
        {
            MissionHUD.Instance?.SetShieldVisible(false);
            MissionHUD.Instance?.SetWorldInteractionPrompt(null, string.Empty);
            return;
        }

        bool shieldHeld = (Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)) || PlayerMove.IsVRShieldHeld();
        MissionHUD.Instance?.SetShieldVisible(shieldHeld);
        remaining -= Time.deltaTime;
        MissionHUD.Instance?.SetTimer(remaining, duration);
        if (remaining <= 0f) { Finish(false, true); return; }
        hazardCooldown -= Time.deltaTime;
        if (battery <= 0) { Finish(false); return; }

        bool nearProfessor = playerCamera != null && professorPoint != null && Vector3.Distance(playerCamera.transform.position, professorPoint.position) < 3f;
        bool nearFridge = playerCamera != null && fridgePoint != null && Vector3.Distance(playerCamera.transform.position, fridgePoint.position) < 3f;
        Transform promptTarget = carrying && nearProfessor ? professorPoint : !carrying && nearFridge ? fridgePoint : null;
        string interaction = carrying && nearProfessor ? "[ E ] 눌러 음료 건네기"
            : !carrying && nearFridge ? "[ E ] 눌러 음료 꺼내기"
            : string.Empty;
        MissionHUD.Instance?.SetInteractionPrompt(string.Empty);
        MissionHUD.Instance?.SetWorldInteractionPrompt(promptTarget, interaction);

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
        if (!questionPending && !qteActive) HandleInteraction();
        SpawnPaperHazard();
        if (carrying && playerCamera != null && carriedCan != null)
        {
            carriedCan.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 0.75f + playerCamera.transform.right * 0.15f - playerCamera.transform.up * 0.22f;
            carriedCan.transform.rotation = playerCamera.transform.rotation;
        }
        if (!complete && !questionPending && !qteActive) RefreshHUD();
    }

    private void OpenBriefing()
    {
        MissionHUD.Instance?.ShowQuestBriefing("이양민 교수님의 심야 연구실", "자네, 내 메일 확인했나? 몬스터는?", "밤샘 코딩 중인 교수님의 에너지와 받은 편지함을 지켜내세요.",
            "• 제한 시간 60초 안에 미션을 완료하세요\n• 냉장고 음료를 교수님 책상까지 배달 (E / B) · 배달하면 배터리 충전\n• 날아오는 과제 폭탄은 좌우로 피하거나 SHIFT / Grip 방패로 막기\n• 1/A, 2/B, 3/X, 4/Y, SPACE/Trigger 키를 각각 2초 안에 연속 입력\n• 입력 완료 후 2초 안에 ‘네, 교수님!’을 누르고 음료 2회 전달을 완료하세요", "난이도  ★★★★☆", "♡ 0 / 100", BeginQuest);
    }

    private void BeginQuest()
    {
        active = true;
        remaining = duration;
        battery = 60f;
        hazardCooldown = 3f;
        MissionHUD.Instance?.SetTimer(remaining, duration);
        RefreshHUD();
        MissionHUD.Instance?.Feedback("메일 148통 · 1분 제한 업무 시작!", true);
    }

    private void HandleInteraction()
    {
        bool interactPressed = Keyboard.current?.eKey.wasPressedThisFrame == true || PlayerMove.IsVRInteractPressed();
        if (!interactPressed || playerCamera == null) return;
        if (!carrying && fridgePoint != null && Vector3.Distance(playerCamera.transform.position, fridgePoint.position) < 4.5f)
        {
            carrying = true;
            carriedCan = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            carriedCan.name = "Carried energy drink";
            carriedCan.transform.localScale = new Vector3(0.16f, 0.19f, 0.16f);
            Renderer r = carriedCan.GetComponent<Renderer>();
            r.material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(40, 202, 226, 255) };
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", new Color(40f / 255f, 202f / 255f, 226f / 255f, 1f) * 0.24f);
            Collider c = carriedCan.GetComponent<Collider>(); if (c != null) Destroy(c);
            MissionHUD.Instance?.Feedback("음료를 챙겼습니다. 교수님께 전달하세요!", true);
            RefreshHUD();
            return;
        }
        if (carrying && professorPoint != null && Vector3.Distance(playerCamera.transform.position, professorPoint.position) < 4.5f)
        {
            carrying = false;
            if (carriedCan != null) Destroy(carriedCan);
            deliveries++;
            battery = Mathf.Min(100f, battery + 32f);
            score = Mathf.Min(100, score + 8);
            affinity = Mathf.Min(100, affinity + 20);
            MissionHUD.Instance?.SetAffinity(affinity);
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
        qteDeadline = Time.time + 2f;
        ShowQTEPrompt();
    }

    private void HandleQTE()
    {
        if (!qteActive) return;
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
                MissionHUD.Instance?.SetQTEKeyPrompt(string.Empty);
                questionPending = true;
                questionDeadline = Time.unscaledTime + 2f;
                MissionHUD.Instance?.ShowRapidReplyPrompt(ResolveRapidReply);
                return;
            }
            qteDeadline = Time.time + 2f;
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
        MissionHUD.Instance?.SetQTEKeyPrompt(string.Empty);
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
        MissionHUD.Instance?.SetQTEKeyPrompt(string.Empty);
        score = Mathf.Max(0, score - 12);
        affinity = Mathf.Max(0, affinity - 12);
        MissionHUD.Instance?.SetAffinity(affinity);
        battery = Mathf.Max(0, battery - 5f);
        MissionHUD.Instance?.Feedback(message, false);
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "% · 냉장고에서 음료를 가져와 교수님께 두 번 전달하세요.");
        qteRetryAt = Time.time + 1.2f;
    }

    private void ShowQTEPrompt()
    {
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "%  ·  칼답 " + (qteStep + 1) + "/" + qteSequence.Length);
        MissionHUD.Instance?.SetQTEKeyPrompt("빠른 입력  " + (qteStep + 1) + "/" + qteSequence.Length + "\n" + KeyLabel(qteSequence[qteStep]));
    }

    private Key? PressedQTEKey()
    {
        if (Keyboard.current != null)
        {
            foreach (Key key in qteKeys)
                if (WasPressed(key)) return key;
        }

        for (int i = 0; i < qteKeys.Length; i++)
            if (PlayerMove.IsVRQTEButtonPressed(i)) return qteKeys[i];
        return null;
    }

    private bool WasPressed(Key key)
    {
        if (Keyboard.current == null) return false;
        switch (key)
        {
            case Key.Digit1: return Keyboard.current.digit1Key.wasPressedThisFrame;
            case Key.Digit2: return Keyboard.current.digit2Key.wasPressedThisFrame;
            case Key.Digit3: return Keyboard.current.digit3Key.wasPressedThisFrame;
            case Key.Digit4: return Keyboard.current.digit4Key.wasPressedThisFrame;
            default: return Keyboard.current.spaceKey.wasPressedThisFrame;
        }
    }
    private void SpawnPaperHazard()
    {
        if (hazardCooldown > 0 || playerCamera == null || professorPoint == null) return;
        hazardCooldown = Random.Range(4.5f, 7f);
        if (professorAnimator != null) professorAnimator.SetTrigger("Throw");
        bool volley = Random.value > 0.55f;
        int count = volley ? Random.Range(2, 4) : 1;
        MissionHUD.Instance?.Feedback(volley ? "과제 폭탄! 좌우로 피하세요!" : "새 과제가 날아옵니다!", false);
        Vector3 toward = (playerCamera.transform.position - professorPoint.position).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, toward).normalized;
        for (int i = 0; i < count; i++)
        {
            Vector3 from = professorPoint.position + new Vector3(Random.Range(-1.2f, 1.2f), 1.2f, -0.9f) + right * ((i - (count - 1) * 0.5f) * 0.34f);
            Vector3 target = playerCamera.transform.position + toward * 0.65f + right * ((i - (count - 1) * 0.5f) * 0.85f);
            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "Incoming assignment · " + (i + 1);
            paper.transform.position = from;
            paper.transform.localScale = new Vector3(0.68f, 0.035f, 0.78f);
            Material paperMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(255, 231, 156, 255), enableInstancing = true };
            paperMaterial.EnableKeyword("_EMISSION");
            paperMaterial.SetColor("_EmissionColor", new Color(1f, 0.38f, 0.04f) * 1.6f);
            paper.GetComponent<Renderer>().material = paperMaterial;
            Collider c = paper.GetComponent<Collider>(); if (c != null) Destroy(c);
            PaperHazard h = paper.AddComponent<PaperHazard>();
            h.Initialize(target, playerCamera.transform, this, Random.Range(4.2f, 5.2f), right * Random.Range(-1.1f, 1.1f), Random.Range(0.8f, 1.8f));
        }
    }

    public void HitByPaper()
    {
        if ((Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed)) || PlayerMove.IsVRShieldHeld())
        {
            score = Mathf.Min(100, score + 2);
            MissionHUD.Instance?.Feedback("방패 방어 성공! SHIFT / GRIP를 유지해 과제를 막았습니다.", true);
            return;
        }
        score = Mathf.Max(0, score - 12);
        affinity = Mathf.Max(0, affinity - 12);
        MissionHUD.Instance?.SetAffinity(affinity);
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

    private void Finish(bool success, bool timeExpired = false)
    {
        complete = true;
        MissionHUD.Instance?.SetQTEKeyPrompt(string.Empty);
        MissionHUD.Instance?.SetShieldVisible(false);
        MissionHUD.Instance?.SetWorldInteractionPrompt(null, string.Empty);
        questionPending = false;
        MissionHUD.Instance?.DismissRapidReplyPrompt();
        if (carriedCan != null) Destroy(carriedCan);
        GameProgress.Complete("Lee", score);
        MissionHUD.Instance?.SetInteractionPrompt(string.Empty);
        if (timeExpired) MissionHUD.Instance?.ShowTimeOver();
        MissionHUD.Instance?.SetObjective(success ? string.Empty : timeExpired ? "시간 초과 · 점수를 기록했습니다. 복도로 돌아가세요." : "배터리 방전 · 점수를 기록했습니다. 복도로 돌아가세요.");
        if (success)
        {
            if (professorAnimator != null) professorAnimator.SetTrigger("OnSuccess");
            MissionHUD.Instance?.ShowMissionClear(score);
        }
        else MissionHUD.Instance?.Feedback(timeExpired ? "시간이 다 됐습니다." : "배터리가 방전되었습니다.", false);
    }

    private static string KeyLabel(Key key)
    {
        switch (key)
        {
            case Key.Digit1: return "1  (A)";
            case Key.Digit2: return "2  (B)";
            case Key.Digit3: return "3  (X)";
            case Key.Digit4: return "4  (Y)";
            default: return "SPACE  (TRIGGER)";
        }
    }

}