using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

[RequireComponent(typeof(CharacterMotion))]
public class CharacterInput : MonoBehaviour
{
    //  Fields
    private CharacterMotion _motion;

    //  Methods
    private void Awake()
    {
        _motion = GetComponent<CharacterMotion>();
    }

    public void OnMove(CallbackContext context)
    {
        if (enabled && !context.started)
            _motion.MoveInput = context.ReadValue<Vector2>();
    }
    public void OnJump(CallbackContext context)
    {
        if (enabled && context.performed)
            _motion.Jump();
    }
}
