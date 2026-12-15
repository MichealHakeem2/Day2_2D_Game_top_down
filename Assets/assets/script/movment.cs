using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveForce = 15f;
    public float maxSpeed = 6f;

    public float normalDrag = 2f;
    public float slipperyDrag = 0.1f;
    public float highFrictionDrag = 8f;

    public float dashSpeed = 15f;
    public float dashTime = 0.18f;
    public float dashCooldown = 0.6f;

    public Camera cam;
    public Vector2 cameraOffset = Vector2.zero;
    public float cameraSmoothTime = 0.18f;
    public bool useCameraBounds = true;
    public Rect cameraBounds = new Rect(0f, 0f, 42f, 18f);

    public Transform weaponPivot;
    public Transform shootPoint;
    public GameObject bulletPrefab;
    public float bulletSpeed = 15f;
    public float fireRate = 0.2f;

    public Animator animator;

    public Vector2 FacingDirection = Vector2.down;
    public bool InWater = false;
    public int DashCount = 0;
    public int ShootCount = 0;

    Rigidbody2D rb;
    Vector2 movement;
    Vector3 cameraVelocity;
    Vector3 weaponBaseScale = Vector3.one;
    float nextFireTime;
    float dashTimeLeft;
    float nextDashTime;
    Vector2 dashDirection = Vector2.right;
    float knockbackTimer;
    float waterSpeedFactor = 1f;
    Vector2 waterCarry;

    public bool IsDashing
    {
        get { return dashTimeLeft > 0f; }
    }

    public bool IsKnockedBack
    {
        get { return knockbackTimer > 0f; }
    }

    public float CurrentMaxSpeed
    {
        get
        {
            if (InWater)
                return maxSpeed * waterSpeedFactor;
            return maxSpeed;
        }
    }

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
        HandleDash();
        AimAtMouse();
        HandleShooting();

        if (movement != Vector2.zero)
            FacingDirection = movement.normalized;

        if (animator != null)
            animator.SetFloat("Speed", rb.linearVelocity.magnitude);
    }

    void FixedUpdate()
    {
        if (knockbackTimer > 0f)
        {
            knockbackTimer = knockbackTimer - Time.fixedDeltaTime;

            if (knockbackTimer <= 0f)
            {
                knockbackTimer = 0f;
                rb.linearDamping = normalDrag;
            }

            return;
        }

        if (dashTimeLeft > 0f)
        {
            dashTimeLeft = dashTimeLeft - Time.fixedDeltaTime;
            rb.linearVelocity = dashDirection * dashSpeed;

            if (dashTimeLeft <= 0f)
            {
                dashTimeLeft = 0f;
                rb.linearDamping = normalDrag;
                rb.linearVelocity = dashDirection * maxSpeed;
            }

            return;
        }

        if (movement != Vector2.zero)
        {
            float force = moveForce;

            if (InWater)
                force = force * waterSpeedFactor;

            rb.AddForce(movement * force);
        }

        if (InWater)
            rb.linearVelocity = rb.linearVelocity + waterCarry * Time.fixedDeltaTime;

        float limit = CurrentMaxSpeed;

        if (InWater)
            limit = limit + waterCarry.magnitude;

        if (rb.linearVelocity.sqrMagnitude > limit * limit)
            rb.linearVelocity = rb.linearVelocity.normalized * limit;
    }

    void ReadMovementInput()
    {
        movement = Vector2.zero;

        if (IsKnockedBack)
            return;

        float x = 0f;
        float y = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                x = x - 1f;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                x = x + 1f;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                y = y - 1f;

            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                y = y + 1f;
        }

        movement = new Vector2(x, y);

        if (movement.sqrMagnitude > 1f)
            movement = movement.normalized;
    }

    void HandleDash()
    {
        if (Keyboard.current == null || IsKnockedBack || IsDashing)
            return;

        if (!Keyboard.current.leftShiftKey.wasPressedThisFrame && !Keyboard.current.rightShiftKey.wasPressedThisFrame)
            return;

        if (Time.time < nextDashTime)
            return;

        dashDirection = FacingDirection;

        if (movement != Vector2.zero)
            dashDirection = movement.normalized;

        FacingDirection = dashDirection;
        dashTimeLeft = dashTime;
        nextDashTime = Time.time + dashCooldown;
        rb.linearDamping = 0.5f;
        rb.linearVelocity = dashDirection * dashSpeed;
        DashCount = DashCount + 1;

        if (animator != null)
            animator.SetTrigger("Dash");
    }

    public void ApplyKnockback(Vector2 velocity, float lockTime)
    {
        dashTimeLeft = 0f;
        knockbackTimer = lockTime;

        if (knockbackTimer < 0.01f)
            knockbackTimer = 0.01f;

        movement = Vector2.zero;
        rb.linearDamping = 1f;
        rb.linearVelocity = velocity;
    }

    public void SetWater(float speedFactor, Vector2 carryVelocity)
    {
        InWater = true;
        waterSpeedFactor = speedFactor;

        if (waterSpeedFactor < 0.1f)
            waterSpeedFactor = 0.1f;

        if (waterSpeedFactor > 1f)
            waterSpeedFactor = 1f;

        waterCarry = carryVelocity;
    }

    public void ClearWater()
    {
        InWater = false;
        waterSpeedFactor = 1f;
        waterCarry = Vector2.zero;
    }

    void AimAtMouse()
    {
        if (cam == null || Mouse.current == null)
            return;

        Vector2 mouseScreen = Mouse.current.position.ReadValue();
        float depth = Mathf.Abs(cam.transform.position.z - transform.position.z);

        Vector3 mouseWorld = cam.ScreenToWorldPoint(
            new Vector3(mouseScreen.x, mouseScreen.y, depth)
        );

        Vector2 direction = (Vector2)mouseWorld - (Vector2)transform.position;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        rb.rotation = angle;

        if (weaponPivot != null)
        {
            weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);

            if (angle > 90f || angle < -90f)
                weaponPivot.localScale = new Vector3(weaponBaseScale.x, -weaponBaseScale.y, weaponBaseScale.z);
            else
                weaponPivot.localScale = weaponBaseScale;
        }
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

        GameObject bullet = Instantiate(bulletPrefab, shootPoint.position, shootPoint.rotation);
        Rigidbody2D bulletRb = bullet.GetComponent<Rigidbody2D>();

        if (bulletRb != null)
            bulletRb.linearVelocity = shootPoint.right * bulletSpeed;

        Collider2D bulletCollider = bullet.GetComponent<Collider2D>();
        Collider2D playerCollider = GetComponent<Collider2D>();

        if (bulletCollider != null && playerCollider != null)
            Physics2D.IgnoreCollision(bulletCollider, playerCollider);

        ShootCount = ShootCount + 1;

        if (animator != null)
            animator.SetTrigger("Attack");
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

        target = ClampCamera(target);
        cam.transform.position = Vector3.SmoothDamp(cam.transform.position, target, ref cameraVelocity, cameraSmoothTime);
    }

    void SnapCameraToPlayer()
    {
        if (cam == null)
            return;

        Vector3 target = new Vector3(
            transform.position.x + cameraOffset.x,
            transform.position.y + cameraOffset.y,
            cam.transform.position.z
        );

        cam.transform.position = ClampCamera(target);
    }

    Vector3 ClampCamera(Vector3 target)
    {
        if (!useCameraBounds || cam == null)
            return target;

        float halfHeight = 6.3f;

        if (cam.orthographic)
            halfHeight = cam.orthographicSize;

        float halfWidth = halfHeight * Mathf.Max(1f, cam.aspect);

        if (cameraBounds.width <= halfWidth * 2f)
            target.x = cameraBounds.center.x;
        else
            target.x = Mathf.Clamp(target.x, cameraBounds.xMin + halfWidth, cameraBounds.xMax - halfWidth);

        if (cameraBounds.height <= halfHeight * 2f)
            target.y = cameraBounds.center.y;
        else
            target.y = Mathf.Clamp(target.y, cameraBounds.yMin + halfHeight, cameraBounds.yMax - halfHeight);

        return target;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (IsDashing || IsKnockedBack)
            return;

        if (other.gameObject.name == "Tilemap_SlipperyFloor")
            rb.linearDamping = slipperyDrag;

        if (other.gameObject.name == "Tilemap_HighFrictionFloor")
            rb.linearDamping = highFrictionDrag;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject.name == "Tilemap_SlipperyFloor" || other.gameObject.name == "Tilemap_HighFrictionFloor")
            rb.linearDamping = normalDrag;
    }
}
