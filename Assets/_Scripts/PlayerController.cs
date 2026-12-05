using UnityEngine;
using UnityEngine.InputSystem;

public enum State
{
    Normal,
    Climbing
}

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float speed = 5f;

    public State state = State.Normal;
    public bool lazo;

    private Rigidbody rb;
    private Vector3 moveDirection;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezeRotation;
    }

    void Update()
    {
        moveDirection = Vector3.zero;

        if (state == State.Climbing) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.wKey.isPressed) moveDirection += Vector3.forward;
        if (keyboard.sKey.isPressed) moveDirection += Vector3.back;
        if (keyboard.aKey.isPressed) moveDirection += Vector3.left;
        if (keyboard.dKey.isPressed) moveDirection += Vector3.right;
        moveDirection.Normalize();
    }

    void FixedUpdate()
    {
        if (state == State.Climbing) return;
        rb.MovePosition(rb.position + speed * Time.fixedDeltaTime * moveDirection);
    }
}
