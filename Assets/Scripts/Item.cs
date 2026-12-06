using UnityEngine;

public class Item : MonoBehaviour
{
    //  Fields
    private Rigidbody2D _rigidbody;
    private Collider2D[] _colliders;

    //  Methods
    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _colliders = GetComponents<Collider2D>();
    }

    public void OnStartedGrabbing() => SetPhysicsEnabled(false);
    public void OnStoppedGrabbing() => SetPhysicsEnabled(true);

    private void SetPhysicsEnabled(bool value)
    {
        if (_rigidbody != null && !value)
            _rigidbody.linearVelocity = Vector2.zero;

        for (int i = 0; i < _colliders.Length; i++)
            _colliders[i].enabled = value;
    }
}
