using UnityEngine;

public abstract class CharacterState : IMotorController
{
    //  Fields
    protected readonly CharacterMotion _motion;
    protected readonly CharacterMotor _motor;

    //  Constructors
    protected CharacterState(CharacterMotion motion, CharacterMotor motor)
    {
        _motion = motion;
        _motor = motor;
    }

    //  Methods
    public abstract void UpdateVelocity(ref Vector3 linearVelocity, float deltaTime);
    public virtual void OnJump() { }
}
