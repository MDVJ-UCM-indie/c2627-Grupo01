using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(Rigidbody))]
public class PlayerClimb : MonoBehaviour
{
    [SerializeField] private float climbSpeed = 3f;
    [SerializeField] private float wallCheckDistance = 0.6f;
    [SerializeField] private string climbableTag = "Climbable";
    [SerializeField] private float topClearance = 0.05f;
    [SerializeField] private float topForwardOffset = 0.5f;
    [SerializeField] private float regrabCooldown = 0.3f;

    private float lastExitTime = -10f;
    private Collider ownCollider;

    private PlayerController playerController;
    private Rigidbody rb;
    private float verticalInput;
    private Vector3 climbDirection;
    private Collider wallCollider;

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        rb = GetComponent<Rigidbody>();
        ownCollider = GetComponentInChildren<Collider>();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (playerController.state == State.Normal)
        {
            if (Time.time - lastExitTime < regrabCooldown) return;
            
            Vector3 moveDir = Vector3.zero;
            if (keyboard.wKey.isPressed) moveDir += Vector3.forward;
            if (keyboard.sKey.isPressed) moveDir += Vector3.back;
            if (keyboard.aKey.isPressed) moveDir += Vector3.left;
            if (keyboard.dKey.isPressed) moveDir += Vector3.right;

            if (moveDir != Vector3.zero
                && Physics.Raycast(transform.position, moveDir.normalized, out RaycastHit hit, wallCheckDistance)
                && hit.collider.CompareTag(climbableTag)
                && Mathf.Abs(Vector3.Dot(hit.normal, Vector3.up)) < 0.5f // solo caras verticales, no la superficie de arriba
                && hit.collider.bounds.max.y > ownCollider.bounds.min.y + topClearance) // no agarrar una pared cuyo borde superior ya quedo por debajo de los pies (ahi hay que caer, no escalar)
            {
                climbDirection = moveDir.normalized;
                wallCollider = hit.collider;
                playerController.state = State.Climbing;
                rb.isKinematic = true;
            }
            return;
        }

        // Estado Climbing
        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            ExitClimb();
            return;
        }

        // La tecla con la que se agarro sube, la opuesta baja
        verticalInput = 0f;
        if (IsKeyForDirection(keyboard, climbDirection)) verticalInput += 1f;
        if (IsKeyForDirection(keyboard, -climbDirection)) verticalInput -= 1f;
    }

    void FixedUpdate()
    {
        if (playerController.state != State.Climbing) return;

        Bounds bounds = wallCollider.bounds;
        float feetOffset = transform.position.y - ownCollider.bounds.min.y; // pivote -> pies
        float topY = bounds.max.y + feetOffset + topClearance;
        float bottomY = bounds.min.y + feetOffset;

        Vector3 pos = transform.position;
        float newY = pos.y + climbSpeed * Time.fixedDeltaTime * verticalInput;

        if (newY >= topY)
        {
            // Subir encima del cubo y avanzar hacia dentro
            pos.y = topY;
            pos += climbDirection * topForwardOffset;
            rb.position = pos;
            ExitClimb();
            return;
        }

        if (newY <= bottomY)
        {
            pos.y = bottomY;
            rb.MovePosition(pos);
            ExitClimb();
            return;
        }

        pos.y = newY;
        rb.MovePosition(pos);
    }

    private void ExitClimb()
    {
        playerController.state = State.Normal;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        verticalInput = 0f;
        lastExitTime = Time.time;
    }

    private bool IsKeyForDirection(Keyboard keyboard, Vector3 direction)
    {
        if (direction == Vector3.forward) return keyboard.wKey.isPressed;
        if (direction == Vector3.back) return keyboard.sKey.isPressed;
        if (direction == Vector3.left) return keyboard.aKey.isPressed;
        if (direction == Vector3.right) return keyboard.dKey.isPressed;
        return false;
    }
}
