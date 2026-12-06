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
    private BoxPushPuller _pushPull;
    private bool _throwCoinModifier;

    //  Properties
    public GameObject Character
    {
        get => _character;
        set
        {
            _character = value;
            _motion = RequireComponent<CharacterMotion>();
            _grabber = RequireComponent<ItemGrabber>();
            _pushPull = RequireComponent<BoxPushPuller>();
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
        {
            if (_throwCoinModifier)
                _grabber.TryThrowCoin();
            else if (!_grabber.DropAndGrab())
                _pushPull.StartPushing();
        }
        else if (context.canceled)
            _pushPull.StopPushing();
    }
    public void OnThrowCoinModifier(CallbackContext context)
    {
        _throwCoinModifier = context.ReadValueAsButton();
    }

    private T RequireComponent<T>() where T : MonoBehaviour
    {
        T instance = _character.GetComponent<T>();

        if (instance == null)
            Debug.LogError($"Invalid character assigned to PlayerController, character must have a {typeof(T).Name} component attached");

        return instance;
    }
}
