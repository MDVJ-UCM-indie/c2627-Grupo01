using UnityEngine;

[RequireComponent(typeof(CharacterMotor))]
public class CharacterMotion : MonoBehaviour
{
    //  Inspector
    //  Consider moving to ScriptableObject as CharacterSettings
    [Header("Settings")]
    [SerializeField, Min(0f)] private float _speed = 3f;
    [SerializeField, Min(0f)] private float _acceleration = 15f;
    [Space]
    [SerializeField, Min(0f)] private float _jumpHeight = 2f;
    [SerializeField, Min(0f)] private float _gravity = 20f;

    //  Fields
    private CharacterMotor _motor;
    private CharacterState _state;
    private GroundState _groundState;
    private AirState _airState;
    private ClimbState _climbState;

    //  Properties
    public Vector2 MoveInput { get; set; }
    public float Speed => _speed;
    public float Acceleration => _acceleration;
    public float JumpHeight => _jumpHeight;
    public float Gravity => _gravity;

    //  Methods
    private void Awake()
    {
        _motor = GetComponent<CharacterMotor>();
        _groundState = new(this, _motor);
        _airState = new(this, _motor);
        _climbState = new(this, _motor);

        EnterAirState();
    }

    public void EnterGroundState() => SetState(_groundState);
    public void EnterAirState() => SetState(_airState);
    public void EnterClimbState() => SetState(_climbState);
    public Vector3 CalculateTargetDirection() => _motor.transform.TransformDirection(new(MoveInput.x, 0f, 0f));
    public void Jump() => _state?.OnJump();

    private void SetState(CharacterState value)
    {
        _state = value;
        _motor.Controller = _state;
    }
}
