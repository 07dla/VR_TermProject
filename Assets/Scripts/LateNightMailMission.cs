using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LateNightMailMission : MonoBehaviour
{
    private Camera playerCamera;
    private float battery = 60f;
    private float remaining = 90f;
    private float hazardCooldown = 5f;
    private int deliveries;
    private int score = 100;
    private bool carrying;
    private bool qteActive;
    private Key qteKey;
    private float qteDeadline;
    private bool qteComplete;
    private float qteRetryAt;
    private bool complete;
    private GameObject carriedCan;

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
        MissionHUD.Instance?.SetTitle("02  /  메일 확인 · 에너지 배달");
        MissionHUD.Instance?.SetObjective("배터리가 0이 되기 전 냉장고에서 음료를 가져와 교수님께 전달하세요.");
        RefreshHUD();
    }

    private void Update()
    {
        if (complete) return;
        remaining -= Time.deltaTime;
        battery -= Time.deltaTime;
        hazardCooldown -= Time.deltaTime;
        MissionHUD.Instance?.SetTimer(battery, 60f);
        if (battery <= 0 || remaining <= 0) { Finish(false); return; }

        HandleQTE();
        if (deliveries > 0 && !qteComplete && !qteActive && Time.time >= qteRetryAt) StartQTE();
        HandleInteraction();
        SpawnPaperHazard();
        if (carrying && playerCamera != null && carriedCan != null)
        {
            carriedCan.transform.position = playerCamera.transform.position + playerCamera.transform.forward * 0.75f - playerCamera.transform.up * 0.22f;
            carriedCan.transform.rotation = playerCamera.transform.rotation;
        }
    }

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
            deliveries++; battery = Mathf.Min(60f, battery + 32f); score = Mathf.Min(100, score + 8);
            MissionHUD.Instance?.Feedback("전달 완료! 배터리를 충전했습니다.", true);
            if (deliveries == 1) StartQTE();
            if (deliveries >= 2 && qteComplete) Finish(true);
            RefreshHUD();
        }
    }

    private void StartQTE()
    {
        qteActive = true;
        qteKey = qteKeys[Random.Range(0, qteKeys.Length)];
        qteDeadline = Time.time + 2f;
        MissionHUD.Instance?.SetObjective("칼답 QTE · 2초 안에 " + KeyLabel(qteKey) + " 키를 누르세요!");
    }

    private void HandleQTE()
    {
        if (!qteActive || Keyboard.current == null) return;
        if (Time.time > qteDeadline)
        {
            qteActive = false; score = Mathf.Max(0, score - 18);
            MissionHUD.Instance?.Feedback("답장이 늦었네. 다시 집중하게.", false);
            MissionHUD.Instance?.SetObjective("냉장고에서 음료를 가져와 교수님께 두 번 전달하세요.");
            qteRetryAt = Time.time + 1f;
            return;
        }
        if (WasPressed(qteKey))
        {
            qteActive = false; qteComplete = true; score = Mathf.Min(100, score + 10);
            MissionHUD.Instance?.Feedback("네, 교수님! 오타도 바로 수정했습니다.", true);
            MissionHUD.Instance?.SetObjective("음료 전달 " + deliveries + "/2 · 한 번 더 전달하세요.");
            if (deliveries >= 2) Finish(true);
        }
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
        Vector3 from = professorPoint.position + new Vector3(Random.Range(-1.2f, 1.2f), 1.15f, -0.8f);
        Vector3 target = playerCamera.transform.position + playerCamera.transform.forward * 1.0f;
        GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.name = "Incoming assignment sheet";
        paper.transform.position = from;
        paper.transform.localScale = new Vector3(0.45f, 0.035f, 0.58f);
        paper.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color32(244, 239, 220, 255) };
        Collider c = paper.GetComponent<Collider>(); if (c != null) Destroy(c);
        PaperHazard hazard = paper.AddComponent<PaperHazard>(); hazard.Initialize(target, playerCamera.transform, this);
    }

    public void HitByPaper()
    {
        score = Mathf.Max(0, score - 12);
        MissionHUD.Instance?.Feedback("과제 파일에 맞았습니다! 옆으로 피하세요.", false);
    }

    private void RefreshHUD()
    {
        string drink = carrying ? "음료 보유" : "냉장고에서 음료 받기";
        MissionHUD.Instance?.SetObjective("배터리 " + Mathf.CeilToInt(battery) + "%   ·   " + drink + "   ·   전달 " + deliveries + "/2");
    }

    private void Finish(bool success)
    {
        complete = true;
        if (carriedCan != null) Destroy(carriedCan);
        GameProgress.Complete("Lee", score);
        MissionHUD.Instance?.SetObjective(success ? "미션 완료 · 복도로 나가 다음 연구실을 선택하세요." : "배터리 방전 · 점수를 기록했습니다. 복도로 돌아가세요.");
        MissionHUD.Instance?.Feedback(success ? "빠른 답장과 배달 완료  ·  " + score + "점" : "배터리가 방전되었습니다.", success);
    }

    private static string KeyLabel(Key key) => key == Key.Space ? "SPACE" : key.ToString().ToUpperInvariant();
}
