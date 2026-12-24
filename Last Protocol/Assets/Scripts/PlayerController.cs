using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float runSpeed = 10f;
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float gravity = -9.81f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float maxLookAngle = 80f;

    [Header("Audio Settings")]
    [SerializeField] private AudioSource stepsAudioSource;
    [SerializeField] private AudioClip[] stepSounds;
    [SerializeField] private float stepInterval = 0.5f;
    [SerializeField] private float runStepInterval = 0.25f;

    [Header("Components")]
    [SerializeField] private Camera playerCamera;

    private CharacterController characterController;
    private VentCrawl crawl;
    private Vector3 velocity;
    private bool isGrounded;
    private float stepTimer = 0f;
    private bool wasMoving = false;
    private float xRotation = 0f;

    private float inputHorizontal;
    private float inputVertical;
    private bool inputRun;
    private bool inputJumpPressed;

    public bool IsGrounded => isGrounded;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        crawl = GetComponent<VentCrawl>();
        gameObject.AddComponent<ShipAmbience>();
        new GameObject("Scene fade", typeof(RectTransform), typeof(SceneFade));
    }

    void OnEnable() => CaptureMouse();

    void OnApplicationFocus(bool focused)
    {
        if (focused && isActiveAndEnabled && Time.timeScale > 0) CaptureMouse();
    }

    void CaptureMouse()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (Time.timeScale == 0) return;
        if (SceneFade.Waking)
        {
            UpdateGroundedState();
            HandleMovement();
            return;
        }
        ReadInput();
        UpdateGroundedState();

        HandleMouseLook();
        HandleJump();
        HandleMovement();
        HandleStepSounds();
    }

    void ReadInput()
    {
        var keys = Keyboard.current;
        inputHorizontal = inputVertical = 0;
        inputRun = inputJumpPressed = false;
        if (keys == null) return;
        if (keys.wKey.isPressed || keys.upArrowKey.isPressed) inputVertical++;
        if (keys.sKey.isPressed || keys.downArrowKey.isPressed) inputVertical--;
        if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) inputHorizontal++;
        if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) inputHorizontal--;
        inputRun = keys.leftShiftKey.isPressed;
        inputJumpPressed = keys.spaceKey.wasPressedThisFrame;
        if (crawl && crawl.Low) inputRun = inputJumpPressed = false;
    }

    void UpdateGroundedState()
    {
        isGrounded = characterController.isGrounded;
    }

    void HandleMouseLook()
    {
        var mouse = Mouse.current;
        if (mouse == null || !Application.isFocused) return;
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse.leftButton.wasPressedThisFrame) CaptureMouse();
            return;
        }
        Vector2 delta = mouse.delta.ReadValue() * (mouseSensitivity * .1f * Preferences.Sensitivity);
        float mouseX = delta.x;
        float mouseY = delta.y;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);
        playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);
    }

    void HandleMovement()
    {
        if (isGrounded && velocity.y < 0)
            velocity.y = -2f;

        Vector3 moveDirection = transform.right * inputHorizontal + transform.forward * inputVertical;

        float currentSpeed = inputRun && isGrounded ? runSpeed : walkSpeed;
        if (crawl && crawl.Low) currentSpeed = 1.1f;

        characterController.Move(moveDirection * currentSpeed * Time.deltaTime);

        velocity.y += gravity * Time.deltaTime;
        characterController.Move(velocity * Time.deltaTime);
    }

    void HandleJump()
    {
        if (inputJumpPressed && isGrounded)
            velocity.y = Mathf.Sqrt(jumpForce * -2f * gravity);
    }

    void HandleStepSounds()
    {
        bool isMoving = (Mathf.Abs(inputHorizontal) > 0.1f || Mathf.Abs(inputVertical) > 0.1f) && isGrounded;
        bool isRunning = inputRun && isGrounded;

        float currentInterval = isRunning ? runStepInterval : stepInterval;
        if (isMoving && !wasMoving)
        {
            PlayStepSound();
            stepTimer = 0f;
        }
        else if (isMoving)
        {
            stepTimer += Time.deltaTime;
            if (stepTimer >= currentInterval)
            {
                PlayStepSound();
                stepTimer = 0f;
            }
        }
        else
            stepTimer = 0f;

        wasMoving = isMoving;
    }


    void PlayStepSound()
    {
        if (stepSounds == null || stepSounds.Length == 0) return;

        int randomIndex = UnityEngine.Random.Range(0, stepSounds.Length);
        AudioClip selectedClip = stepSounds[randomIndex];

        if (selectedClip != null && stepsAudioSource != null)
        {
            stepsAudioSource.clip = selectedClip;
            stepsAudioSource.time = 0f;
            stepsAudioSource.Play();
        }
    }
}
