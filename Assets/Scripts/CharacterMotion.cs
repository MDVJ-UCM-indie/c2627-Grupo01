using System;
using UnityEngine;

public class CharacterMotion : MonoBehaviour
{
    //  Inspector
    [Header("Settings")]
    [Tooltip("Maximum movement speed in Unity units per second.")]
    [SerializeField, Min(0f)] private float _maxSpeed = 1;
    [Tooltip("Time in seconds required to accelerate from zero to the maximum speed or viceversa.")]
    [SerializeField, Min(0.001f)] private float _timeToMaxSpeed = 1;

    //  Fields
    private Rigidbody2D _rigidbody;

    //  Properties
    public Vector2 MoveInput { get; set; }
    public bool LockDirection { get; set; }
    public Vector2 Direction { get; private set; }

    //  Methods
    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
    }
    private void FixedUpdate()
    {
        Vector2 direction = Vector2.ClampMagnitude(MoveInput, 1f);

        if (LockDirection)
        {
            if (Direction == Vector2.zero)
                Direction = direction;

            //  Funny, Vector2 doesn't have Project
            direction = Vector3.Project(direction, Direction);
        }

        _rigidbody.linearVelocity = Vector2.MoveTowards(
            _rigidbody.linearVelocity,
            _maxSpeed * direction,
            _maxSpeed / _timeToMaxSpeed * Time.fixedDeltaTime
        );

        if (direction.sqrMagnitude >= 0.7071f)
            Direction = direction;
    }
}
