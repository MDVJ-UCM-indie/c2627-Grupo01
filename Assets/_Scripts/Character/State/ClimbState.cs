using UnityEngine;

public class ClimbState : CharacterState
{
    //  Constructors
    public ClimbState(CharacterMotion motion, CharacterMotor motor) : base(motion, motor) { }

    //  Methods
    public override void UpdateVelocity(ref Vector3 linearVelocity, float deltaTime)
    {
        if (!_motor.IsNearWall)
        {
            _motion.EnterAirState();
            return;
        }

        bool movingAwayFromWall = Vector3.Dot(_motion.CalculateTargetDirection(), _motor.ToWall) < 0f;

        if (movingAwayFromWall)
        {
            _motor.IgnoreWalls();

            if (_motor.IsGrounded) _motion.EnterGroundState();
            else _motion.EnterAirState();

            return;
        }

        _motor.DecomposeVelocity(linearVelocity, out _, out Vector3 verticalVelocity);
        Vector3 targetVerticalVelocity = _motion.MoveInput.y * _motion.Speed * _motor.transform.up;

        verticalVelocity = Vector3.MoveTowards(
            verticalVelocity,
            targetVerticalVelocity,
            _motion.Acceleration * deltaTime
        );

        linearVelocity = verticalVelocity;
    }
}
