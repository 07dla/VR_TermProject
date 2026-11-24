using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMove : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float vrTurnSpeed = 85f;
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

    private readonly List<XRDisplaySubsystem> displaySubsystems = new List<XRDisplaySubsystem>();
    private readonly List<UnityEngine.XR.InputDevice> leftHandDevices = new List<UnityEngine.XR.InputDevice>();
    private readonly List<UnityEngine.XR.InputDevice> rightHandDevices = new List<UnityEngine.XR.InputDevice>();

    private static readonly List<UnityEngine.XR.InputDevice> staticControllerBuffer = new List<UnityEngine.XR.InputDevice>();
    private static bool prevVrInteractHeld;
    private static int lastVrCheckFrame = -1;
    private static bool vrInteractPressedThisFrame;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        if (GetComponent<GameplayBloom>() == null) gameObject.AddComponent<GameplayBloom>();
        if (SceneManager.GetActiveScene().name == "00_Hub_Corridor")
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
        Vector3 horizontal = (flatRight * move.x + flatForward * move.y) * moveSpeed;

        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    public static bool IsVRInteractPressed()
    {
        if (lastVrCheckFrame == Time.frameCount)
            return vrInteractPressedThisFrame;

        lastVrCheckFrame = Time.frameCount;
        bool held = false;

        staticControllerBuffer.Clear();
        InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, staticControllerBuffer);
        for (int i = 0; i < staticControllerBuffer.Count; i++)
        {
            var dev = staticControllerBuffer[i];
            if ((dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool primary) && primary) ||
                (dev.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton, out bool trigger) && trigger))
            {
                held = true;
                break;
            }
        }

        vrInteractPressedThisFrame = held && !prevVrInteractHeld;
        prevVrInteractHeld = held;
        return vrInteractPressedThisFrame;
    }

    private bool IsVRActive()
    {
        if (!enableVRSupport) return false;
        displaySubsystems.Clear();
        SubsystemManager.GetSubsystems(displaySubsystems);
        for (int i = 0; i < displaySubsystems.Count; i++)
        {
            if (displaySubsystems[i].running) return true;
        }
        return false;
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

    private static Vector2 GetVRStick(InputDeviceCharacteristics hand, List<UnityEngine.XR.InputDevice> buffer)
    {
        buffer.Clear();
        InputDevices.GetDevicesWithCharacteristics(hand | InputDeviceCharacteristics.Controller, buffer);
        for (int i = 0; i < buffer.Count; i++)
        {
            if (buffer[i].TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis) && axis.sqrMagnitude > 0.02f)
            {
                return axis;
            }
        }
        return Vector2.zero;
    }

    private void SyncOverlayCanvasesToVR()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Vector3 targetPos = transform.position + transform.forward * vrHudDistance;
        Quaternion targetRot = Quaternion.LookRotation(transform.forward, Vector3.up);

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (!c.isRootCanvas) continue;

            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                c.renderMode = RenderMode.WorldSpace;
                c.worldCamera = GetComponent<Camera>();
                RectTransform rt = c.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(1920f, 1080f);
                rt.localScale = Vector3.one * 0.0011f;
            }

            if (c.renderMode == RenderMode.WorldSpace && c.worldCamera != null)
            {
                c.transform.position = Vector3.Lerp(c.transform.position, targetPos, Time.unscaledDeltaTime * 10f);
                c.transform.rotation = Quaternion.Slerp(c.transform.rotation, targetRot, Time.unscaledDeltaTime * 10f);
            }
        }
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