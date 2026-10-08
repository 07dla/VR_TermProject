using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public sealed class PlayerMove : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float gravity = -18f;
    [SerializeField] private float pitchLimit = 82f;
    [SerializeField] private bool lockCursorOnStart = true;
    [SerializeField] private float fallRespawnY = -8f;

    private CharacterController controller;
    private float pitch;
    private float verticalVelocity;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private bool landingStoryOpen;
    private HubLandingStory landingStory;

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
    }

    private void Start()
    {
        if (landingStoryOpen) SetCursorLocked(false);
        else if (lockCursorOnStart) SetCursorLocked(true);
    }

    private void Update()
    {
        if (transform.position.y < fallRespawnY)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true;
            verticalVelocity = 0f;
        }
        if (landingStoryOpen)
        {
            if (landingStory == null || !landingStory.IsOpen)
            {
                landingStoryOpen = false;
                if (lockCursorOnStart) SetCursorLocked(true);
            }
            return;
        }
        if (MissionHUD.Instance != null && MissionHUD.Instance.ModalOpen)
        {
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true; return;
        }
        bool rapidReplyOpen = MissionHUD.Instance != null && MissionHUD.Instance.RapidReplyOpen;
        if (rapidReplyOpen) { Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
        if (Keyboard.current == null || Mouse.current == null) return;

        if (!rapidReplyOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
        if (!rapidReplyOpen && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            SetCursorLocked(true);

        if (!rapidReplyOpen && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = Mouse.current.delta.ReadValue() * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - look.y, -pitchLimit, pitchLimit);
            transform.rotation = Quaternion.Euler(pitch, transform.eulerAngles.y + look.x, 0f);
        }

        Vector2 move = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
        move = Vector2.ClampMagnitude(move, 1f);

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;
        Vector3 horizontal = (transform.right * move.x + transform.forward * move.y) * moveSpeed;
        controller.Move((horizontal + Vector3.up * verticalVelocity) * Time.deltaTime);
    }

    public void RespawnAtStart()
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        controller.enabled = true;
        verticalVelocity = 0f;
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
