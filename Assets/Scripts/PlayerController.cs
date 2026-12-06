using UnityEngine;
using static UnityEngine.InputSystem.InputAction;

public class PlayerController : MonoBehaviour
{
    //  Inspector
    [Header("Dependencies")]
    [SerializeField] private GameObject _character;

    //  Fields
    private CharacterMotion _motion;
    private ItemGrabber _grabber;

    //  Properties
    public GameObject Character
    {
        get => _character;
        set
        {
            _character = value;
            _motion = _character.GetComponent<CharacterMotion>();
            _grabber = _character.GetComponent<ItemGrabber>();

            if (_motion == null)
                Debug.LogError("Invalid character assigned to PlayerController, character must have a CharacterMotion component attached");
            if (_grabber == null)
                Debug.LogError("Invalid character assigned to PlayerController, character must have a ItemGrabber component attached");
        }
    }

    //  Methods
    private void Awake()
    {
        //  Force component caching
        Character = _character;
    }
    public void OnMove(CallbackContext context)
    {
        if (context.performed) _motion.MoveInput = context.ReadValue<Vector2>();
        else if (context.canceled) _motion.MoveInput = Vector2.zero;
    }
    public void OnInteract(CallbackContext context)
    {
        if (context.performed)
            _ = _grabber.TryGrab();
    }
}
