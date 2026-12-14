using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Top-down player: 8-direction WASD/arrow movement, weapon-pivot aiming,
/// shooting and a smooth camera follow. The character body never rotates.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveForce = 15f;
    public float maxSpeed = 6f;

    [Header("Friction")]
    public float normalDrag = 2f;
    public float slipperyDrag = 0.1f;
    public float highFrictionDrag = 8f;

    [Header("Camera")]
    public Camera cam;
    public Vector2 cameraOffset = Vector2.zero;
    [Min(0f)] public float cameraSmoothTime = 0.18f;

    [Header("Aiming and shooting")]
    public Transform weaponPivot;
    public Transform shootPoint;
    public GameObject bulletPrefab;
    public float bulletSpeed = 15f;
    public float fireRate = 0.2f;

    [Header("Animation")]
    public Animator animator;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int AttackHash = Animator.StringToHash("Attack");

    Rigidbody2D rb;
    Vector2 movement;
    Vector3 cameraVelocity;
    Vector3 weaponBaseScale = Vector3.one;
    float nextFireTime;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    void Start()
    {
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.linearDamping = normalDrag;

        if (cam == null)
            cam = Camera.main;

        if (weaponPivot != null)
            weaponBaseScale = weaponPivot.localScale;

        SnapCameraToPlayer();
    }

    void Update()
    {
        ReadMovementInput();
        AimWeaponAtMouse();
        HandleShooting();

        if (animator != null)
            animator.SetFloat(SpeedHash, rb.linearVelocity.magnitude);
    }

    void FixedUpdate()
    {
        if (movement != Vector2.zero)
            rb.AddForce(movement * moveForce);

        // Diagonal input is normalized, so X and Y movement stay the same speed.
        if (rb.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
    }

    void ReadMovementInput()
    {
        float x = 0f;
        float y = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                x -= 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                x += 1f;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                y -= 1f;

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                y += 1f;
        }

        movement = new Vector2(x, y);

        if (movement.sqrMagnitude > 1f)
            movement = movement.normalized;
    }

    void AimWeaponAtMouse()
    {
        if (weaponPivot == null || cam == null || Mouse.current == null)
            return;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        float depth = Mathf.Abs(cam.transform.position.z - weaponPivot.position.z);

        Vector3 mouseWorld = cam.ScreenToWorldPoint(
            new Vector3(mouseScreen.x, mouseScreen.y, depth)
        );

        Vector2 direction = (Vector2)mouseWorld - (Vector2)weaponPivot.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        // Only the weapon rotates. The player rigidbody stays upright.
        weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);

        // Keep the weapon upright when aiming to the left.
        weaponPivot.localScale =
            (angle > 90f || angle < -90f)
                ? new Vector3(weaponBaseScale.x, -weaponBaseScale.y, weaponBaseScale.z)
                : weaponBaseScale;
    }

    void HandleShooting()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.isPressed && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    void Shoot()
    {
        if (bulletPrefab == null || shootPoint == null)
            return;

        GameObject bullet = Instantiate(
            bulletPrefab,
            shootPoint.position,
            shootPoint.rotation
        );

        Rigidbody2D bulletRb = bullet.GetComponent<Rigidbody2D>();
        if (bulletRb != null)
            bulletRb.linearVelocity = shootPoint.right * bulletSpeed;

        // Never let the player's own bullet hit the player.
        Collider2D bulletCollider = bullet.GetComponent<Collider2D>();
        Collider2D playerCollider = GetComponent<Collider2D>();
        if (bulletCollider != null && playerCollider != null)
            Physics2D.IgnoreCollision(bulletCollider, playerCollider);

        if (animator != null)
            animator.SetTrigger(AttackHash);
    }

    void LateUpdate()
    {
        if (cam == null)
            return;

        Vector3 target = new Vector3(
            transform.position.x + cameraOffset.x,
            transform.position.y + cameraOffset.y,
            cam.transform.position.z
        );

        cam.transform.position = Vector3.SmoothDamp(
            cam.transform.position,
            target,
            ref cameraVelocity,
            cameraSmoothTime
        );
    }

    void SnapCameraToPlayer()
    {
        if (cam == null)
            return;

        cam.transform.position = new Vector3(
            transform.position.x + cameraOffset.x,
            transform.position.y + cameraOffset.y,
            cam.transform.position.z
        );
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject.name == "Tilemap_SlipperyFloor")
            rb.linearDamping = slipperyDrag;

        if (other.gameObject.name == "Tilemap_HighFrictionFloor")
            rb.linearDamping = highFrictionDrag;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        rb.linearDamping = normalDrag;
    }
}
