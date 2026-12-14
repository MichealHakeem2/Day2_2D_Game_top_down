
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveForce = 15f;
    public float maxSpeed = 6f;

    public float normalDrag = 2f;
    public float slipperyDrag = 0.1f;
    public float highFrictionDrag = 8f;

    private Rigidbody2D rb;
    private Vector2 movement;
    public Camera cam;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearDamping = normalDrag;
    }

    void Update()
    {
        movement = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
                movement.y = 1;

            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                movement.y = -1;

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                movement.x = -1;

            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                movement.x = 1;
        }

        movement = movement.normalized;
    }

    void FixedUpdate()
    {
        rb.AddForce(movement * moveForce);

        if (rb.linearVelocity.magnitude > maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
    }
    private void LateUpdate()
    {
        cam.transform.position = new Vector3(transform.position.x+6f, transform.position.y, cam.transform.position.z);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (other.gameObject.name == "Tilemap_SlipperyFloor")
            rb.linearDamping = slipperyDrag;

        else if (other.gameObject.name == "Tilemap_HighFrictionFloor")
            rb.linearDamping = highFrictionDrag;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        rb.linearDamping = normalDrag;
    }
}
