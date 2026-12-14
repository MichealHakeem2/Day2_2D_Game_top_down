
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponController : MonoBehaviour
{
    public Transform weaponPivot;
    public Transform shootPoint;
    public GameObject bulletPrefab;
    public Camera cam;
    public float fireRate = 0.2f;

    private Animator animator;
    private float nextFireTime;
    private Vector3 originalScale;

    void Start()
    {
        animator = GetComponent<Animator>();
        originalScale = weaponPivot.localScale;
    }

    void Update()
    {
        if (Mouse.current == null)
            return;

        Aim();

        if (Mouse.current.leftButton.wasPressedThisFrame &&
            Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    void Aim()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        Vector3 mouseWorld = cam.ScreenToWorldPoint(
            new Vector3(
                mousePosition.x,
                mousePosition.y,
                Mathf.Abs(cam.transform.position.z - weaponPivot.position.z)
            )
        );

        Vector2 direction = mouseWorld - weaponPivot.position;

        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        weaponPivot.rotation = Quaternion.Euler(0, 0, angle);

        if (angle > 90 || angle < -90)
        {
            weaponPivot.localScale = new Vector3(
                originalScale.x,
                -originalScale.y,
                originalScale.z
            );
        }
        else
        {
            weaponPivot.localScale = originalScale;
        }
    }

    void Shoot()
    {
        GameObject bullet = Instantiate(
            bulletPrefab,
            shootPoint.position,
            weaponPivot.rotation
        );

        if (animator != null)
            animator.SetTrigger("Attack");
    }
}
