using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMove : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float vrTurnSpeed = 85f;
    private const float VrMoveSpeedMultiplier = 0.43f;
    private const float SharedVrHudDistance = 1.2f;
    private const float VrStickDeadzone = 0.18f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private float pitchLimit = 82f;
    [SerializeField] private bool lockCursorOnStart = true;
    [SerializeField] private float fallRespawnY = -8f;

    [Header("VR (Oculus / OpenXR)")]
    [SerializeField] private bool enableVRSupport = true;
    [SerializeField] private float vrHudDistance = 1.65f;

    private CharacterController controller;
    private float pitch;
    private float yaw;
    private float verticalVelocity;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool landingStoryOpen;
    private HubLandingStory landingStory;
    private Camera vrBaseCamera;
    private Canvas[] vrCanvasCache = new Canvas[0];
    private float nextCanvasRefreshTime;
    private float nextVrStateRefreshTime;
    private bool cachedVrActive;
    private bool isSeoStage;
    private bool isHallwayScene;
    private bool seoForwardAligned;

    private readonly List<XRDisplaySubsystem> displaySubsystems = new List<XRDisplaySubsystem>();
    private readonly List<UnityEngine.XR.InputDevice> leftHandDevices = new List<UnityEngine.XR.InputDevice>();
    private readonly List<UnityEngine.XR.InputDevice> rightHandDevices = new List<UnityEngine.XR.InputDevice>();

    private static readonly List<UnityEngine.XR.InputDevice> staticControllerBuffer = new List<UnityEngine.XR.InputDevice>();
    private static int lastVrInputFrame = -1;
    private static bool prevVrA, prevVrB, prevVrX, prevVrY, prevVrTrigger, prevVrGrip;
    private static bool vrAPressed, vrBPressed, vrXPressed, vrYPressed, vrTriggerPressed, vrGripPressed, vrGripReleased;
    private static bool vrGripHeld;
    public static string VRInputDiagnostic { get; private set; } = "XR input waiting";

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        vrHudDistance = SharedVrHudDistance;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        string activeSceneName = SceneManager.GetActiveScene().name;
        isSeoStage = activeSceneName == "01_Stage_Seo";
        isHallwayScene = activeSceneName == "00_Hub_Corridor";
        if (isSeoStage)
        {
            // Start a little farther from the room's back edge.
            spawnPosition += Vector3.forward;
            transform.position = spawnPosition;
        }

        if (GetComponent<GameplayBloom>() == null) gameObject.AddComponent<GameplayBloom>();
        if (isHallwayScene)
        {
            gameObject.AddComponent<HallwayStudentInteraction>();
            landingStory = gameObject.AddComponent<HubLandingStory>();
            landingStoryOpen = landingStory.IsOpen;
        }

        Vector3 euler = transform.localEulerAngles;
        pitch = euler.x > 180f ? euler.x - 360f : euler.x;
        yaw = euler.y;
    }

    private void Start()
    {
        if (landingStoryOpen) SetCursorLocked(false);
        else if (lockCursorOnStart) SetCursorLocked(true);
    }

    private void Update()
    {
        bool vrActive = IsVRActive();

        if (vrActive)
        {
            SyncOverlayCanvasesToVR();
        }

        if (transform.position.y < fallRespawnY)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true;
            verticalVelocity = 0f;
            yaw = spawnRotation.eulerAngles.y;
        }

        if (landingStoryOpen)
        {
            if (vrActive) ApplyVRHeadRotation(0f);
            if (landingStory == null || !landingStory.IsOpen)
            {
                landingStoryOpen = false;
                if (lockCursorOnStart) SetCursorLocked(true);
            }
            return;
        }

        if (MissionHUD.Instance != null && MissionHUD.Instance.ModalOpen)
        {
            if (vrActive) ApplyVRHeadRotation(0f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (vrActive && isSeoStage && !seoForwardAligned)
        {
            UnityEngine.XR.InputDevice centerEye = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (centerEye.isValid && centerEye.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion trackedHeadRotation))
            {
                // Align the initial VR forward direction with the room interior (+Z).
                yaw = -trackedHeadRotation.eulerAngles.y;
                seoForwardAligned = true;
            }
        }

        bool rapidReplyOpen = MissionHUD.Instance != null && MissionHUD.Instance.RapidReplyOpen;
        if (rapidReplyOpen)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (vrActive)
        {
            Vector2 rightStick = GetVRStick(InputDeviceCharacteristics.Right, rightHandDevices);
            yaw += rightStick.x * vrTurnSpeed * Time.deltaTime;
            ApplyVRHeadRotation(yaw);
        }
        else if (Keyboard.current != null && Mouse.current != null)
        {
            if (!rapidReplyOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
            if (!rapidReplyOpen && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                SetCursorLocked(true);

            if (!rapidReplyOpen && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = Mouse.current.delta.ReadValue() * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
                yaw += look.x;
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        Vector2 move = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
        }

        if (vrActive)
        {
            Vector2 leftStick = GetVRStick(InputDeviceCharacteristics.Left, leftHandDevices);
            move += leftStick;
        }

        move = Vector2.ClampMagnitude(move, 1f);

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 flatRight = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        float vrSpeedMultiplier = isHallwayScene ? 0.46f : VrMoveSpeedMultiplier;
        float appliedMoveSpeed = moveSpeed * (vrActive ? vrSpeedMultiplier : 1f);
        Vector3 horizontal = (flatRight * move.x + flatForward * move.y) * appliedMoveSpeed;

        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    public static bool IsVRInteractPressed()
    {
        UpdateVRButtonState();
        return vrBPressed;
    }

    public static bool IsVRConfirmPressed()
    {
        UpdateVRButtonState();
        return vrAPressed;
    }

    public static bool IsVRShieldHeld()
    {
        UpdateVRButtonState();
        return vrGripHeld;
    }

    public static bool TryGetVRRightControllerPose(Camera referenceCamera, out Vector3 worldPosition, out Quaternion worldRotation)
    {
        worldPosition = Vector3.zero;
        worldRotation = Quaternion.identity;
        if (referenceCamera == null) return false;

        UnityEngine.XR.InputDevice rightHand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        UnityEngine.XR.InputDevice centerEye = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        if (!rightHand.isValid || !centerEye.isValid ||
            !rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 handPosition) ||
            !rightHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion handRotation) ||
            !centerEye.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 headPosition) ||
            !centerEye.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion headRotation))
            return false;

        Vector3 handOffsetFromHead = Quaternion.Inverse(headRotation) * (handPosition - headPosition);
        Quaternion handRotationFromHead = Quaternion.Inverse(headRotation) * handRotation;
        worldPosition = referenceCamera.transform.TransformPoint(handOffsetFromHead);
        worldRotation = referenceCamera.transform.rotation * handRotationFromHead;
        return true;
    }
    public static bool IsVRGripPressed()
    {
        UpdateVRButtonState();
        return vrGripPressed;
    }

    public static bool IsVRGripReleased()
    {
        UpdateVRButtonState();
        return vrGripReleased;
    }

    // QTE sequence: 1=A, 2=B, 3=X, 4=Y, Space=right trigger.
    public static bool IsVRQTEButtonPressed(int sequenceIndex)
    {
        UpdateVRButtonState();
        switch (sequenceIndex)
        {
            case 0: return vrAPressed;
            case 1: return vrBPressed;
            case 2: return vrXPressed;
            case 3: return vrYPressed;
            case 4: return vrTriggerPressed;
            default: return false;
        }
    }

    private static void UpdateVRButtonState()
    {
        if (lastVrInputFrame == Time.frameCount) return;
        lastVrInputFrame = Time.frameCount;

        bool a = false, b = false, x = false, y = false, trigger = false, grip = false;
        bool legacyRightAvailable = false, inputRightAvailable = false;
        int inputControllerCount = 0;

        // Read Unity XR features for runtimes that expose the legacy XR input API.
        staticControllerBuffer.Clear();
        InputDevices.GetDevices(staticControllerBuffer);
        for (int i = 0; i < staticControllerBuffer.Count; i++)
        {
            UnityEngine.XR.InputDevice device = staticControllerBuffer[i];
            bool isLeft = (device.characteristics & InputDeviceCharacteristics.Left) != 0;
            bool isRight = (device.characteristics & InputDeviceCharacteristics.Right) != 0;
            bool isController = (device.characteristics & InputDeviceCharacteristics.Controller) != 0 ||
                (device.characteristics & InputDeviceCharacteristics.HeldInHand) != 0;
            if (!isController) continue;

            bool primary = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primaryValue) && primaryValue;
            bool secondary = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool secondaryValue) && secondaryValue;
            bool deviceTrigger = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool triggerButton) && triggerButton;
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float triggerValue)) deviceTrigger |= triggerValue >= 0.65f;
            bool deviceGrip = device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool gripButton) && gripButton;
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float gripValue)) deviceGrip |= gripValue >= 0.65f;

            if (isRight) { a |= primary; b |= secondary; trigger |= deviceTrigger; }
            else if (isLeft) { x |= primary; y |= secondary; }
            else { a |= primary; b |= secondary; trigger |= deviceTrigger; }
            grip |= deviceGrip;
        }

        // Read each hand directly as well; some Quest runtimes omit controller flags in device enumeration.
        UnityEngine.XR.InputDevice rightLegacy = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        legacyRightAvailable = rightLegacy.isValid;
        if (rightLegacy.isValid)
        {
            a |= rightLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool rightPrimary) && rightPrimary;
            b |= rightLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool rightSecondary) && rightSecondary;
            trigger |= rightLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool rightTriggerButton) && rightTriggerButton;
            if (rightLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger, out float rightTriggerValue)) trigger |= rightTriggerValue >= 0.65f;
            grip |= rightLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool rightGripButton) && rightGripButton;
            if (rightLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float rightGripValue)) grip |= rightGripValue >= 0.65f;
        }

        UnityEngine.XR.InputDevice leftLegacy = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (leftLegacy.isValid)
        {
            x |= leftLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool leftPrimary) && leftPrimary;
            y |= leftLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out bool leftSecondary) && leftSecondary;
            grip |= leftLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out bool leftGripButton) && leftGripButton;
            if (leftLegacy.TryGetFeatureValue(UnityEngine.XR.CommonUsages.grip, out float leftGripValue)) grip |= leftGripValue >= 0.65f;
        }

        // The Input System exposes handed XR devices through these accessors even when enumeration flags differ.
        UnityEngine.InputSystem.XR.XRController rightInput = UnityEngine.InputSystem.XR.XRController.rightHand;
        inputRightAvailable = rightInput != null;
        if (rightInput != null)
        {
            a |= ReadXRButton(rightInput, "primaryButton");
            b |= ReadXRButton(rightInput, "secondaryButton");
            trigger |= ReadXRButton(rightInput, "triggerPressed") || ReadXRButton(rightInput, "triggerButton") ||
                ReadXRAxis(rightInput, "trigger") > 0.65f;
            grip |= ReadXRButton(rightInput, "gripPressed") || ReadXRButton(rightInput, "gripButton") ||
                ReadXRAxis(rightInput, "grip") > 0.65f;
        }

        UnityEngine.InputSystem.XR.XRController leftInput = UnityEngine.InputSystem.XR.XRController.leftHand;
        if (leftInput != null)
        {
            x |= ReadXRButton(leftInput, "primaryButton");
            y |= ReadXRButton(leftInput, "secondaryButton");
            grip |= ReadXRButton(leftInput, "gripPressed") || ReadXRButton(leftInput, "gripButton") ||
                ReadXRAxis(leftInput, "grip") > 0.65f;
        }

        // OpenXR and Oculus Touch also report controls through Unity's Input System.
        // Poll these controls as a fallback in case the runtime omits XR characteristics.
        for (int i = 0; i < UnityEngine.InputSystem.InputSystem.devices.Count; i++)
        {
            UnityEngine.InputSystem.InputDevice device = UnityEngine.InputSystem.InputSystem.devices[i];
            bool hasPrimary = HasXRButton(device, "primaryButton");
            if (hasPrimary || HasXRButton(device, "secondaryButton")) inputControllerCount++;
            bool hasSecondary = HasXRButton(device, "secondaryButton");
            bool hasGripButton = HasXRButton(device, "gripPressed") || HasXRButton(device, "gripButton");
            bool hasTriggerButton = HasXRButton(device, "triggerPressed") || HasXRButton(device, "triggerButton");
            bool inputGrip = ReadXRButton(device, "gripPressed") || ReadXRButton(device, "gripButton") ||
                ReadXRAxis(device, "grip") > 0.65f;
            bool inputTrigger = ReadXRButton(device, "triggerPressed") || ReadXRButton(device, "triggerButton") ||
                ReadXRAxis(device, "trigger") > 0.65f;
            if (!hasPrimary && !hasSecondary && !hasGripButton && !hasTriggerButton &&
                ReadXRAxis(device, "grip") <= 0.65f && ReadXRAxis(device, "trigger") <= 0.65f) continue;

            bool primary = ReadXRButton(device, "primaryButton");
            bool secondary = ReadXRButton(device, "secondaryButton");
            bool isLeft = HasXRHandUsage(device, "LeftHand");
            bool isRight = HasXRHandUsage(device, "RightHand");
            if (isRight) { inputRightAvailable = true; a |= primary; b |= secondary; trigger |= inputTrigger; }
            else if (isLeft) { x |= primary; y |= secondary; }
            else { a |= primary; b |= secondary; trigger |= inputTrigger; }
            grip |= inputGrip;
        }

        vrAPressed = a && !prevVrA;
        vrBPressed = b && !prevVrB;
        vrXPressed = x && !prevVrX;
        vrYPressed = y && !prevVrY;
        vrTriggerPressed = trigger && !prevVrTrigger;
        vrGripPressed = grip && !prevVrGrip;
        vrGripReleased = !grip && prevVrGrip;
        vrGripHeld = grip;
        prevVrA = a; prevVrB = b; prevVrX = x; prevVrY = y; prevVrTrigger = trigger; prevVrGrip = grip;
        VRInputDiagnostic = "XR Right=" + (legacyRightAvailable ? "yes" : "no") +
            " | Input Right=" + (inputRightAvailable ? "yes" : "no") +
            " | A raw=" + (a ? "1" : "0") + " edge=" + (vrAPressed ? "1" : "0") +
            " | XR control devices=" + inputControllerCount;
    }

    private static bool HasXRButton(UnityEngine.InputSystem.InputDevice device, string name)
    {
        return device.TryGetChildControl(name) is ButtonControl;
    }

    private static bool ReadXRButton(UnityEngine.InputSystem.InputDevice device, string name)
    {
        ButtonControl control = device.TryGetChildControl(name) as ButtonControl;
        return control != null && control.isPressed;
    }

    private static float ReadXRAxis(UnityEngine.InputSystem.InputDevice device, string name)
    {
        AxisControl control = device.TryGetChildControl(name) as AxisControl;
        return control != null ? control.ReadValue() : 0f;
    }

    private static bool HasXRHandUsage(UnityEngine.InputSystem.InputDevice device, string usageName)
    {
        var usages = device.usages;
        for (int i = 0; i < usages.Count; i++)
            if (usages[i].ToString() == usageName) return true;
        return false;
    }

    private bool IsVRActive()
    {
        if (!enableVRSupport) return false;
        if (Time.unscaledTime < nextVrStateRefreshTime) return cachedVrActive;

        nextVrStateRefreshTime = Time.unscaledTime + 0.5f;
        displaySubsystems.Clear();
        SubsystemManager.GetSubsystems(displaySubsystems);
        cachedVrActive = false;
        for (int i = 0; i < displaySubsystems.Count; i++)
        {
            if (displaySubsystems[i].running)
            {
                cachedVrActive = true;
                break;
            }
        }
        return cachedVrActive;
    }

    private void ApplyVRHeadRotation(float baseYaw)
    {
        UnityEngine.XR.InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
        if (head.isValid && head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceRotation, out Quaternion headRot))
        {
            transform.rotation = Quaternion.Euler(0f, baseYaw, 0f) * headRot;
        }
        else
        {
            transform.rotation = Quaternion.Euler(pitch, baseYaw, 0f);
        }
    }

    private Vector2 GetVRStick(InputDeviceCharacteristics hand, List<UnityEngine.XR.InputDevice> buffer)
    {
        buffer.Clear();
        InputDevices.GetDevicesWithCharacteristics(hand | InputDeviceCharacteristics.Controller, buffer);
        for (int i = 0; i < buffer.Count; i++)
        {
            if (buffer[i].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis))
            {
                axis = Vector2.ClampMagnitude(axis, 1f);
                float magnitude = axis.magnitude;
                if (magnitude <= VrStickDeadzone) return Vector2.zero;
                float adjustedMagnitude = Mathf.InverseLerp(VrStickDeadzone, 1f, magnitude);
                return axis / magnitude * adjustedMagnitude;
            }
        }
        return Vector2.zero;
    }

    private void SyncOverlayCanvasesToVR()
    {
        if (vrBaseCamera == null)
        {
            vrBaseCamera = GetComponent<Camera>();
            if (vrBaseCamera == null) vrBaseCamera = Camera.main;
        }
        if (vrBaseCamera == null) return;

        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer < 0) uiLayer = 5;
        vrBaseCamera.cullingMask |= 1 << uiLayer;

        // Use the XR base camera directly. A second overlay camera can be omitted
        // from the headset camera stack, making the dynamically built HUD vanish.
        if (vrCanvasCache.Length == 0 || Time.unscaledTime >= nextCanvasRefreshTime)
        {
            vrCanvasCache = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            nextCanvasRefreshTime = Time.unscaledTime + 1f;
        }

        for (int i = 0; i < vrCanvasCache.Length; i++)
        {
            Canvas c = vrCanvasCache[i];
            if (c == null || !c.isRootCanvas) continue;
            if (c.renderMode != RenderMode.ScreenSpaceOverlay && c.renderMode != RenderMode.ScreenSpaceCamera) continue;

            bool needsCameraSetup = c.renderMode != RenderMode.ScreenSpaceCamera || c.worldCamera != vrBaseCamera;
            if (needsCameraSetup)
            {
                SetLayerRecursively(c.transform, uiLayer);
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = vrBaseCamera;
                c.planeDistance = Mathf.Max(vrBaseCamera.nearClipPlane + 0.1f, vrHudDistance);
                CanvasScaler scaler = c.GetComponent<CanvasScaler>();
                if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    scaler.referenceResolution = new Vector2(3200f, 1800f);
            }
            if (!c.enabled) c.enabled = true;
            if (!c.overrideSorting) c.overrideSorting = true;
            if (c.sortingOrder != 100) c.sortingOrder = 100;
        }

        MissionHUD.Instance?.ApplyVRHudLayout();
    }
    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
            SetLayerRecursively(root.GetChild(i), layer);
    }

    public void RespawnAtStart()
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        controller.enabled = true;
        verticalVelocity = 0f;
        yaw = spawnRotation.eulerAngles.y;
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}