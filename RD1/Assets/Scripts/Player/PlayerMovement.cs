using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float dodgeSpeed = 12f;
    public float dodgeDuration = 0.2f;
    public float gravity = -9.81f;

    private CharacterController controller;
    private PlayerHealth playerHealth;
    private PlayerTracker playerTracker;
    private PlayerTrackerLLM playerTrackerLLM;

    private Vector3 velocity;
    private bool isDodging = false;
    private float dodgeTimer = 0f;
    private Vector3 dodgeDirection;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        playerHealth = GetComponent<PlayerHealth>();
        playerTracker = GetComponent<PlayerTracker>();
        playerTrackerLLM = GetComponent<PlayerTrackerLLM>();

        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        if (playerHealth != null && playerHealth.IsDead())
            return;

        HandleMovement();
        HandleDodge();
        ApplyGravity();
    }

    private void HandleMovement()
    {
        if (isDodging)
            return;

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        float mouseX = Input.GetAxis("Mouse X") * 2f;
        transform.Rotate(Vector3.up * mouseX);

        Vector3 move = transform.right * h + transform.forward * v;

        if (move.magnitude > 1f)
            move.Normalize();

        controller.Move(move * moveSpeed * Time.deltaTime);
    }

    private void HandleDodge()
    {
        if (isDodging)
        {
            dodgeTimer -= Time.deltaTime;
            controller.Move(dodgeDirection * dodgeSpeed * Time.deltaTime);

            if (dodgeTimer <= 0f)
                isDodging = false;

            return;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            dodgeDirection = (transform.right * h + transform.forward * v).normalized;

            if (dodgeDirection == Vector3.zero)
                dodgeDirection = -transform.forward;

            isDodging = true;
            dodgeTimer = dodgeDuration;

            // Tell both trackers a dodge happened
            if (playerTracker != null)
                playerTracker.RecordDodge();

            if (playerTrackerLLM != null)
                playerTrackerLLM.RecordDodge();
        }
    }

    private void ApplyGravity()
    {
        if (controller.isGrounded && velocity.y < 0f)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    public void ResetPosition(Vector3 spawnPos)
    {
        controller.enabled = false;
        transform.position = spawnPos;
        controller.enabled = true;
        velocity = Vector3.zero;
        isDodging = false;
    }

    public void SetInputEnabled(bool enabled)
    {
        this.enabled = enabled;
    }
}
