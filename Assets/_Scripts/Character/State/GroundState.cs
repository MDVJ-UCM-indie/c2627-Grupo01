using UnityEngine;

public class GroundState : CharacterState
{
    //  Fields
    private bool _jumpRequested;

    //  Constructors
    public GroundState(CharacterMotion motion, CharacterMotor motor) : base(motion, motor) { }

    //  Methods
    public override void UpdateVelocity(ref Vector3 linearVelocity, float deltaTime)
    {
        if (!_motor.IsGrounded)
        {
            _motion.EnterAirState();
            return;
        }
        if (_motor.IsNearWall)
        {
            bool movingTowardsWall = Vector3.Dot(_motion.CalculateTargetDirection(), _motor.ToWall) > 0f;

            if (movingTowardsWall)
            {
                _motion.EnterClimbState();
                return;
            }
        }

        _motor.DecomposeVelocity(linearVelocity, out Vector3 planarVelocity, out Vector3 verticalVelocity);
        Vector3 targetVelocity = _motion.Speed * _motion.CalculateTargetDirection();

        planarVelocity = Vector3.MoveTowards(
            planarVelocity,
            targetVelocity,
            _motion.Acceleration * deltaTime
        );

        if (_jumpRequested)
        {
            _jumpRequested = false;
            verticalVelocity = Mathf.Sqrt(2f * _motion.JumpHeight * _motion.Gravity) * Vector3.up;
            _motor.IgnoreGrounding();
        }

        linearVelocity = planarVelocity + verticalVelocity;
    }
    public override void OnJump()
    {
        _jumpRequested = true;
    }
}
