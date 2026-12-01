using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;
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
    public Image popupBackgroundUI;

    private bool isPlayerNearby = false;
    private bool isTransitioning = false;
    private bool blockedMessage;
    private Collider proximityTrigger;
    private PlayerMove player;
    private Texture2D fadeTexture;
    private float alpha = 0.0f;
    private bool doorAlreadyOpen;

    private void Start()
    {
        if (targetSceneName == "04_Ending_Office" && requiresAllMissions && GameProgress.AllComplete)
            UnlockDepartmentOffice();
    }

    private void Awake()
    {
        foreach (Collider candidate in GetComponents<Collider>())
            if (candidate.isTrigger) { proximityTrigger = candidate; break; }
        fadeTexture = new Texture2D(1, 1);
        fadeTexture.SetPixel(0, 0, Color.black);
        fadeTexture.Apply();

        SetActivePopup(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        isPlayerNearby = true;
        blockedMessage = false;

        if (promptTextUI != null) promptTextUI.text = GetPromptMessage();
        SetActivePopup(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<PlayerMove>() == null) return;
        isPlayerNearby = false;
        blockedMessage = false;
        SetActivePopup(false);
    }

    void Update()
    {
        if (promptTextUI == null && player == null) player = FindFirstObjectByType<PlayerMove>();
        if (promptTextUI == null && player != null && proximityTrigger != null)
        {
            bool wasNearby = isPlayerNearby;
            isPlayerNearby = proximityTrigger.bounds.Contains(player.transform.position);
            if (isPlayerNearby != wasNearby) blockedMessage = false;
            if (MissionHUD.Instance != null)
                MissionHUD.Instance.SetInteractionPrompt(isPlayerNearby ? (blockedMessage ? "먼저 세 연구실의 특별 보충 미션을 모두 완료하세요." : GetPromptMessage()) : string.Empty);
        }

        // PC 키보드 E키 또는 오큘러스 컨트롤러 버튼(A / 트리거) 감지
        bool interactPressed = (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) || PlayerMove.IsVRInteractPressed();

        if (isPlayerNearby && !isTransitioning && interactPressed)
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
                SetActivePopup(false);
                StartCoroutine(FadeAndLoadScene());
            }
        }
    }

    private string GetPromptMessage()
    {
        return promptMessage
            .Replace("[ E ]", "[ E / B ]")
            .Replace("[E]", "[E / B]")
            .Replace("E\uD0A4", "E / B");
    }

    private void SetActivePopup(bool active)
    {
        if (promptTextUI != null) promptTextUI.gameObject.SetActive(active);
        if (popupBackgroundUI != null) popupBackgroundUI.gameObject.SetActive(active);
    }

    private Transform FindDoorLeaf()
    {
        Transform[] candidates = GetComponentsInChildren<Transform>(true);
        foreach (Transform candidate in candidates)
            if (candidate != transform && candidate.name == "Door leaf")
                return candidate;

        MeshFilter rootMesh = GetComponent<MeshFilter>();
        if (rootMesh != null && rootMesh.sharedMesh != null && GetComponent<Renderer>() != null)
            return transform;
        if (GetComponent<SkinnedMeshRenderer>() != null)
            return transform;

        // Seo's visible door is nested under a scaled wrapper. Rotate the wrapper assembly,
        // like Lee's prefab root, so the door and its plaque keep the same hinge motion.
        foreach (Transform candidate in candidates)
        {
            if (candidate == transform || IsDoorIdentityBranch(candidate)) continue;
            MeshFilter mesh = candidate.GetComponent<MeshFilter>();
            if ((mesh != null && mesh.sharedMesh != null && candidate.GetComponent<Renderer>() != null) ||
                candidate.GetComponent<SkinnedMeshRenderer>() != null)
                return transform;
        }

        Renderer ownRenderer = GetComponent<Renderer>();
        return ownRenderer != null && ownRenderer.bounds.size.sqrMagnitude > 0.01f ? transform : null;
    }

    private bool IsDoorIdentityBranch(Transform candidate)
    {
        for (Transform current = candidate; current != null && current != transform; current = current.parent)
            if (current.name.StartsWith("Door identity", System.StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    private Bounds GetDoorBounds(Transform doorLeaf)
    {
        Transform bestMeshTransform = null;
        float largestDoorMesh = 0f;
        foreach (Transform candidate in doorLeaf.GetComponentsInChildren<Transform>(true))
        {
            if (IsDoorIdentityBranch(candidate)) continue;
            MeshFilter mesh = candidate.GetComponent<MeshFilter>();
            Renderer renderer = candidate.GetComponent<Renderer>();
            bool hasMesh = (mesh != null && mesh.sharedMesh != null && renderer != null) ||
                           candidate.GetComponent<SkinnedMeshRenderer>() != null;
            if (!hasMesh || renderer == null) continue;

            float meshSize = renderer.bounds.size.sqrMagnitude;
            if (meshSize > largestDoorMesh)
            {
                largestDoorMesh = meshSize;
                bestMeshTransform = candidate;
            }
        }
        if (bestMeshTransform != null)
        {
            Renderer doorRenderer = bestMeshTransform.GetComponent<Renderer>();
            if (doorRenderer != null && doorRenderer.bounds.size.sqrMagnitude > 0.0001f)
                return doorRenderer.bounds;
        }

        Bounds bounds = new Bounds(doorLeaf.position, Vector3.zero);
        bool hasBounds = false;
        foreach (Renderer renderer in doorLeaf.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null || IsDoorIdentityBranch(renderer.transform) ||
                renderer.bounds.size.sqrMagnitude < 0.0001f) continue;
            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (hasBounds) return bounds;

        Collider collider = doorLeaf.GetComponent<Collider>();
        if (collider == null) collider = doorLeaf.GetComponentInChildren<Collider>(true);
        return collider != null ? collider.bounds : new Bounds(doorLeaf.position, new Vector3(1.2f, 2.4f, 0.2f));
    }

    private void AttachDoorDecorationsToLeaf(Transform doorLeaf, Bounds doorBounds)
    {
        foreach (Transform candidate in GetComponentsInChildren<Transform>(true))
        {
            if (candidate == transform || candidate == doorLeaf || candidate.IsChildOf(doorLeaf)) continue;
            if (candidate.name.StartsWith("Door identity", System.StringComparison.OrdinalIgnoreCase) ||
                IsDoorHardwareName(candidate.name))
                candidate.SetParent(doorLeaf, true);
        }

        Bounds attachmentArea = doorBounds;
        attachmentArea.Expand(new Vector3(0.9f, 0.9f, 1.2f));
        foreach (Transform candidate in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (candidate == doorLeaf || candidate.IsChildOf(doorLeaf) ||
                candidate.gameObject.scene != doorLeaf.gameObject.scene ||
                !IsDoorHardwareName(candidate.name) || !attachmentArea.Contains(candidate.position))
                continue;
            candidate.SetParent(doorLeaf, true);
        }
    }

    private static bool IsDoorHardwareName(string objectName)
    {
        return objectName.IndexOf("handle", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               objectName.IndexOf("knob", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               objectName.Contains("손잡이");
    }

    IEnumerator FadeAndLoadScene()
    {
        isTransitioning = true;
        if (MissionHUD.Instance != null)
            MissionHUD.Instance.SetInteractionPrompt(string.Empty);
        if (player == null)
            player = FindFirstObjectByType<PlayerMove>();

        Transform doorLeaf = FindDoorLeaf();
        Vector3 hingeWorldPos = Vector3.zero;
        float openSign = 1f;

        if (doorLeaf != null)
        {
            foreach (Collider c in doorLeaf.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger) c.enabled = false;

            Bounds bounds = GetDoorBounds(doorLeaf);
            AttachDoorDecorationsToLeaf(doorLeaf, bounds);

            // Ock's handle is on +Z, so keep the hinge on the opposite edge.
            float hingeSide = -1f;
            Vector3 hingeEdgeOffset;
            if (bounds.size.x >= bounds.size.z)
                hingeEdgeOffset = new Vector3(bounds.extents.x * hingeSide, 0f, 0f);
            else
                hingeEdgeOffset = new Vector3(0f, 0f, bounds.extents.z * hingeSide);

            hingeWorldPos = bounds.center + hingeEdgeOffset;

            // Open outward toward the player's side of the doorway.
            if (targetSceneName == "03_Stage_Ock" && player != null)
                openSign = GetSwingSignTowardPlayer(bounds, hingeSide, player.transform.position);
        }

        // 1단계: 문이 1.15초 동안 여유롭고 부드럽게 85도 회전하며 열림
        float openDuration = 1.15f;
        float openElapsed = 0f;
        float lastAngle = 0f;
        const float targetOpenAngle = 85f;

        while (openElapsed < openDuration)
        {
            openElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(openElapsed / openDuration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float currentAngle = targetOpenAngle * eased;
            float deltaAngle = currentAngle - lastAngle;
            lastAngle = currentAngle;

            if (doorLeaf != null)
                doorLeaf.RotateAround(hingeWorldPos, Vector3.up, deltaAngle * openSign);

            // 문이 70% 이상 충분히 열린 뒤부터 서서히 화면이 어두워지기 시작
            if (t > 0.70f)
                alpha = Mathf.Clamp01((t - 0.70f) / 0.30f * 0.45f);

            yield return null;
        }

        // 2단계: 문이 다 열린 뒤 0.3초 동안 완전히 어두워지며 씬 전환
        float fadeDuration = 0.3f;
        float fadeElapsed = 0f;
        float startAlpha = alpha;

        while (fadeElapsed < fadeDuration)
        {
            fadeElapsed += Time.deltaTime;
            alpha = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(fadeElapsed / fadeDuration));
            yield return null;
        }

        SceneManager.LoadScene(targetSceneName);
    }

    private static float GetSwingSignTowardPlayer(Bounds doorBounds, float hingeSide, Vector3 playerPosition)
    {
        bool widthAlongX = doorBounds.size.x >= doorBounds.size.z;
        Vector3 widthAxis = widthAlongX ? Vector3.right : Vector3.forward;
        Vector3 doorNormal = widthAlongX ? Vector3.forward : Vector3.right;
        float playerSide = Vector3.Dot(playerPosition - doorBounds.center, doorNormal);

        if (Mathf.Abs(playerSide) < 0.05f)
            return 1f;

        Vector3 freeEdgeDirection = -widthAxis * hingeSide;
        Vector3 positiveRotationDirection = Vector3.Cross(Vector3.up, freeEdgeDirection);
        Vector3 outwardDirection = doorNormal * Mathf.Sign(playerSide);
        return Vector3.Dot(positiveRotationDirection, outwardDirection) >= 0f ? 1f : -1f;
    }

    private void UnlockDepartmentOffice()
    {
        if (doorAlreadyOpen) return;
        doorAlreadyOpen = true;

        MeshRenderer sourceRenderer = GetComponent<MeshRenderer>();
        if (sourceRenderer != null) sourceRenderer.enabled = true;
        Transform officeDoorLeaf = FindDoorLeaf() ?? transform;
        Bounds officeDoorBounds = GetDoorBounds(officeDoorLeaf);
        AttachDoorDecorationsToLeaf(officeDoorLeaf, officeDoorBounds);
        EnsureOfficeDoorHandle(officeDoorLeaf, officeDoorBounds);

        foreach (Collider candidate in GetComponents<Collider>())
            if (!candidate.isTrigger) candidate.enabled = false;

        GameObject surround = GameObject.Find("End portal surround");
        Renderer surroundRenderer = surround != null ? surround.GetComponent<Renderer>() : null;
        if (surroundRenderer != null) surroundRenderer.enabled = false;

        CreatePortalFrame(officeDoorBounds);

        GameObject beacon = new GameObject("Department office · golden guidance light");
        beacon.transform.position = new Vector3(0f, 2.45f, 13.55f);
        beacon.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
        Light light = beacon.AddComponent<Light>();
        light.type = LightType.Spot;
        light.color = new Color32(255, 195, 105, 255);
        light.intensity = 0f;
        light.range = 16f;
        light.spotAngle = 62f;
        light.shadows = LightShadows.Soft;
        StartCoroutine(FadeInPortalLight(light));

        GameObject portal = GameObject.Find("End portal canopy");
        if (portal != null)
        {
            Renderer portalRenderer = portal.GetComponent<Renderer>();
            if (portalRenderer != null)
            {
                Material material = portalRenderer.material;
                if (material.HasProperty("_EmissionColor"))
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", new Color(1f, 0.48f, 0.12f) * 2.2f);
                }
            }
        }

        MissionHUD.Instance?.SetObjective("세 미션 완료! 금빛으로 열린 학과사무실로 가서 최종 성적표를 받으세요.");
        ShowFinalRouteBanner();
    }

    private void EnsureOfficeDoorHandle(Transform doorLeaf, Bounds doorBounds)
    {
        foreach (Transform child in doorLeaf.GetComponentsInChildren<Transform>(true))
        {
            if (child != doorLeaf && IsDoorHardwareName(child.name))
                return;
        }

        GameObject handle = new GameObject("Department office · attached brass handle");
        handle.transform.SetParent(doorLeaf, false);
        handle.transform.localPosition = doorLeaf.InverseTransformPoint(new Vector3(
            doorBounds.max.x - Mathf.Clamp(doorBounds.size.x * 0.20f, 0.30f, 0.45f),
            doorBounds.center.y,
            doorBounds.min.z - 0.025f));
        handle.transform.localRotation = Quaternion.identity;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material brass = new Material(shader);
        Color brassColor = new Color32(226, 172, 67, 255);
        brass.color = brassColor;
        if (brass.HasProperty("_BaseColor")) brass.SetColor("_BaseColor", brassColor);
        if (brass.HasProperty("_Color")) brass.SetColor("_Color", brassColor);
        if (brass.HasProperty("_Metallic")) brass.SetFloat("_Metallic", 0.72f);
        if (brass.HasProperty("_Smoothness")) brass.SetFloat("_Smoothness", 0.76f);

        Vector3 parentScale = doorLeaf.lossyScale;
        parentScale = new Vector3(
            Mathf.Max(Mathf.Abs(parentScale.x), 0.001f),
            Mathf.Max(Mathf.Abs(parentScale.y), 0.001f),
            Mathf.Max(Mathf.Abs(parentScale.z), 0.001f));
        CreateHandlePart(handle.transform, "Handle plate", PrimitiveType.Cube,
            Vector3.zero, new Vector3(0.12f, 0.16f, 0.025f), parentScale, brass);
        CreateHandlePart(handle.transform, "Handle pivot", PrimitiveType.Sphere,
            doorLeaf.InverseTransformVector(doorLeaf.forward * -0.035f),
            new Vector3(0.075f, 0.075f, 0.075f), parentScale, brass);
        CreateHandlePart(handle.transform, "Handle lever", PrimitiveType.Cube,
            doorLeaf.InverseTransformVector(doorLeaf.right * 0.10f + doorLeaf.forward * -0.045f),
            new Vector3(0.20f, 0.035f, 0.04f), parentScale, brass);
    }

    private static void CreateHandlePart(Transform parent, string objectName, PrimitiveType shape,
        Vector3 localPosition, Vector3 worldSize, Vector3 parentScale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = objectName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = new Vector3(
            worldSize.x / parentScale.x,
            worldSize.y / parentScale.y,
            worldSize.z / parentScale.z);
        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
    }

    private void CreatePortalFrame(Bounds doorBounds)
    {
        GameObject frame = new GameObject("Department office · golden door frame");
        Shader glowShader = Shader.Find("Universal Render Pipeline/Lit");
        if (glowShader == null) glowShader = Shader.Find("Standard");
        Material glow = new Material(glowShader);
        glow.color = new Color32(255, 198, 83, 255);
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", new Color(1f, 0.43f, 0.08f) * 2.6f);

        const float beamWidth = 0.075f;
        const float frameDepth = 0.10f;
        const float clearance = 0.06f;
        float z = doorBounds.center.z - doorBounds.extents.z - frameDepth * 0.5f - 0.02f;
        float sideX = doorBounds.extents.x + clearance + beamWidth * 0.5f;
        float sideHeight = doorBounds.size.y + clearance;
        float sideY = doorBounds.min.y + sideHeight * 0.5f;
        float headerY = doorBounds.max.y + clearance + beamWidth * 0.5f;
        float frameWidth = doorBounds.size.x + 2f * (clearance + beamWidth);

        AddFrameBeam(frame.transform, "Left", new Vector3(doorBounds.center.x - sideX, sideY, z), new Vector3(beamWidth, sideHeight, frameDepth), glow);
        AddFrameBeam(frame.transform, "Right", new Vector3(doorBounds.center.x + sideX, sideY, z), new Vector3(beamWidth, sideHeight, frameDepth), glow);
        AddFrameBeam(frame.transform, "Header", new Vector3(doorBounds.center.x, headerY, z), new Vector3(frameWidth, beamWidth, frameDepth), glow);
        AddFrameBeam(frame.transform, "Threshold", new Vector3(doorBounds.center.x, doorBounds.min.y + 0.0225f, z), new Vector3(frameWidth - beamWidth, 0.045f, 0.18f), glow);
        frame.AddComponent<PortalFramePulse>().Initialize(frame.GetComponentsInChildren<Renderer>());
    }

    private static void AddFrameBeam(Transform parent, string label, Vector3 position, Vector3 scale, Material material)
    {
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        beam.name = "Office frame · " + label;
        beam.transform.SetParent(parent, false);
        beam.transform.position = position;
        beam.transform.localScale = scale;
        beam.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = beam.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
    }

    private System.Collections.IEnumerator FadeInPortalLight(Light portalLight)
    {
        float elapsed = 0f;
        while (elapsed < 0.8f && portalLight != null)
        {
            elapsed += Time.unscaledDeltaTime;
            portalLight.intensity = Mathf.Lerp(0f, 4.2f, Mathf.Clamp01(elapsed / 0.8f));
            yield return null;
        }
    }

    private void ShowFinalRouteBanner()
    {
        GameObject canvasObject = new GameObject("Final route unlocked banner", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("Golden route announcement", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -108f);
        panelRect.sizeDelta = new Vector2(970f, 78f);
        panel.GetComponent<Image>().color = new Color32(14, 29, 43, 238);

        GameObject labelObject = new GameObject("Final route announcement text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(panel.transform, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(20f, 4f);
        labelRect.offsetMax = new Vector2(-20f, -4f);
        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset;
        label.text = "세 미션 완료!  금빛을 따라 학과사무실로 오세요  ·  문이 열렸습니다";
        label.fontSize = 25f;
        label.color = new Color32(255, 220, 151, 255);
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        StartCoroutine(FadeOutRouteBanner(canvasObject));
    }

    private System.Collections.IEnumerator FadeOutRouteBanner(GameObject banner)
    {
        CanvasGroup group = banner.GetComponentInChildren<CanvasGroup>();
        yield return new WaitForSecondsRealtime(5f);
        float elapsed = 0f;
        while (elapsed < 0.75f && banner != null && group != null)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = 1f - Mathf.Clamp01(elapsed / 0.75f);
            yield return null;
        }
        if (banner != null) Destroy(banner);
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

public sealed class PortalFramePulse : MonoBehaviour
{
    private Renderer[] pieces;
    private MaterialPropertyBlock block;
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    public void Initialize(Renderer[] renderers)
    {
        pieces = renderers;
        block = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (pieces == null) return;
        float pulse = 1.7f + Mathf.Sin(Time.unscaledTime * 2.5f) * 0.38f;
        foreach (Renderer piece in pieces)
        {
            if (piece == null || !piece.enabled) continue;
            piece.GetPropertyBlock(block);
            block.SetColor(EmissionColor, new Color(1f, 0.47f, 0.12f) * pulse);
            piece.SetPropertyBlock(block);
        }
    }
}