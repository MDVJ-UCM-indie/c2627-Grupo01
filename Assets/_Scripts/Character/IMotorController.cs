using UnityEngine;

public interface IMotorController
{
    //  Methods
    void UpdateVelocity(ref Vector3 linearVelocity, float deltaTime);
}
