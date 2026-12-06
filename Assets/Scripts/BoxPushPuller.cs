using Unity.VisualScripting;
using UnityEngine;

public class BoxPushPuller : MonoBehaviour
{
    //  Fields
    private CharacterMotion _motion;
    private Rigidbody2D _rigidbody;
    private Box _box;
    private FixedJoint2D _joint;

    //  Methods
    private void Awake()
    {
        _motion = GetComponent<CharacterMotion>();
        _rigidbody = GetComponent<Rigidbody2D>();
    }

    public void StartPushing()
    {
        if (_box != null)
            return;

        Vector2 pushPullPoint = CalculateGrabPoint();
        Collider2D[] results = Physics2D.OverlapPointAll(pushPullPoint);

        for (int i = 0; i < results.Length; ++i)
        {
            if (!results[i].TryGetComponent(out Box box))
                continue;

            _box = box;
            _box.Movable = true;
            _motion.LockDirection = true;
            _joint = _box.AddComponent<FixedJoint2D>();
            _joint.connectedBody = _rigidbody;

            return;
        }
    }
    public void StopPushing()
    {
        //  If we didn't find any box when StartPushing was invoked
        if (_box == null)
            return;

        Destroy(_joint);
        _motion.LockDirection = false;
        _box.Movable = false;
        _box = null;
    }

    private Vector2 CalculateGrabPoint() => transform.TransformPoint(_motion.Direction);
}
