using UnityEngine;

public class AirState : CharacterState
{
    //  Constructors
    public AirState(CharacterMotion motion, CharacterMotor motor) : base(motion, motor) { }

    //  Methods
    public override void UpdateVelocity(ref Vector3 linearVelocity, float deltaTime)
    {
        if (_motor.IsGrounded)
        {
            _motion.EnterGroundState();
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
        verticalVelocity += _motion.Gravity * deltaTime * Vector3.down;

        linearVelocity = planarVelocity + verticalVelocity;
    }
}
