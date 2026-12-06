using UnityEngine;

[RequireComponent(typeof(CharacterMotion))]
public class ItemGrabber : MonoBehaviour
{
    //  Inspector
    [Header("Settings")]
    [SerializeField, Min(0f)] private int _grabDistance = 1;
    [SerializeField] private Vector2 _grabbedItemOffset = Vector2.up;

    //  Fields
    private Item _grabbedItem;
    private Transform _grabbedItemPreviousParent;
    //  FIXME: Yucky hard coupling; think of way to separate motion from last moved direction
    private CharacterMotion _motion;

    //  Methods
    private void Awake()
    {
        _motion = GetComponent<CharacterMotion>();
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.softRed;
        Gizmos.DrawWireSphere(CalculateGrabPoint(), 0.2f);
        Gizmos.color = Color.seaGreen;
        Gizmos.DrawWireSphere(transform.TransformPoint(_grabbedItemOffset), 0.2f);
    }

    public bool TryGrab()
    {
        Vector2 grabPoint = CalculateGrabPoint();
        Collider2D[] results = Physics2D.OverlapPointAll(grabPoint);

        if (_grabbedItem != null)
        {
            _grabbedItem.transform.position = (Vector2)Vector2Int.RoundToInt(grabPoint);
            _grabbedItem.transform.SetParent(_grabbedItemPreviousParent);
            _grabbedItem.OnStoppedGrabbing();

            _grabbedItemPreviousParent = null;
            _grabbedItem = null;
        }

        for (int i = 0; i < results.Length; ++i)
        {
            if (!results[i].TryGetComponent(out Item item))
                continue;

            _grabbedItem = item;
            _grabbedItemPreviousParent = _grabbedItem.transform.parent;

            _grabbedItem.transform.SetParent(transform);
            _grabbedItem.transform.localPosition = _grabbedItemOffset;
            _grabbedItem.OnStartedGrabbing();

            return true;
        }

        return false;
    }

    private Vector2 CalculateGrabPoint() => transform.TransformPoint(_grabDistance * _motion.Direction);
}
