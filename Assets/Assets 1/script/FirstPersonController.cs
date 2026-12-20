using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public class FirstPersonController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float mouseSensitivity = 0.12f;
    public float gravity = -20f;
    public float jumpHeight = 1.4f;
    public float pushForce = 6f;

    public Transform cameraPivot;
    public Camera playerCamera;
    public GameObject playerModel;
    public Animator animator;

    private CharacterController controller;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction switchCameraAction;

    private float verticalVelocity;
    private float pitch;
    private bool firstPerson = true;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        PlayerInput playerInput = GetComponent<PlayerInput>();
        moveAction = playerInput.actions["Move"];
        lookAction = playerInput.actions["Look"];
        jumpAction = playerInput.actions["Jump"];
        switchCameraAction = playerInput.actions["SwitchCamera"];
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetCameraMode();
    }

    private void Update()
    {
        Look();
        Move();

        if (switchCameraAction.WasPressedThisFrame())
        {
            firstPerson = !firstPerson;
            SetCameraMode();
        }
    }

    private void Look()
    {
        Vector2 look = lookAction.ReadValue<Vector2>();
        transform.Rotate(Vector3.up * look.x * mouseSensitivity);
        pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, -80f, 80f);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Move()
    {
        Vector2 moveInput = moveAction.ReadValue<Vector2>();
        bool grounded = IsGrounded();

        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (grounded && jumpAction.WasPressedThisFrame())
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
        controller.Move((move * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        verticalVelocity += gravity * Time.deltaTime;
        animator.SetBool("Moving", moveInput.sqrMagnitude > 0.01f);
    }

    private bool IsGrounded()
    {
        if (controller.isGrounded)
        {
            return true;
        }

        int groundMask = ~(1 << gameObject.layer);
        return Physics.Raycast(transform.position + Vector3.up * 0.04f, Vector3.down, 0.1f, groundMask, QueryTriggerInteraction.Ignore);
    }

    private void SetCameraMode()
    {
        if (firstPerson)
        {
            playerCamera.transform.localPosition = Vector3.zero;
            playerModel.SetActive(false);
        }
        else
        {
            playerCamera.transform.localPosition = new Vector3(0.5f, 0.2f, -4f);
            playerModel.SetActive(true);
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.rigidbody == null || hit.rigidbody.isKinematic || hit.gameObject.isStatic)
        {
            return;
        }

        Vector3 pushDirection = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z).normalized;
        hit.rigidbody.AddForce(pushDirection * pushForce, ForceMode.Force);
    }
}
