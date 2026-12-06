using UnityEngine;

public class DoorButton : MonoBehaviour
{
    //  Inspector
    [Header("Dependencies")]
    [SerializeField] private GameObject _door;

    //  Fields
    private int _numTriggers;

    //  Methods
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsButtonTrigger(collision.attachedRigidbody))
            return;

        ++_numTriggers;
        _door.SetActive(false);
    }
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsButtonTrigger(collision.attachedRigidbody))
            return;

        --_numTriggers;

        if (_numTriggers <= 0)
            _door.SetActive(true);
    }

    private bool IsButtonTrigger(Rigidbody2D rigidbody)
    {
        return
            rigidbody.GetComponent<CharacterMotion>() != null ||
            rigidbody.GetComponent<Item>() != null ||
            rigidbody.GetComponent<Box>() != null;
    }
}
