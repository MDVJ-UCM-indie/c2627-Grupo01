using UnityEngine;

public class Item : MonoBehaviour
{
    //  Fields
    private Collider2D[] _colliders;

    //  Methods
    private void Awake()
    {
        _colliders = GetComponents<Collider2D>();
    }

    public void OnStartedGrabbing() => SetCollisionEnabled(false);
    public void OnStoppedGrabbing() => SetCollisionEnabled(true);

    private void SetCollisionEnabled(bool value)
    {
        for (int i = 0; i < _colliders.Length; i++)
            _colliders[i].enabled = value;
    }
}
