using UnityEngine;

public class Box : MonoBehaviour
{
    //  Fields
    private Rigidbody2D _rigidbody;

    //  Properties
    public bool Movable
    {
        set
        {
            if (value)
            {
                _rigidbody.bodyType = RigidbodyType2D.Dynamic;
            }
            else
            {
                _rigidbody.bodyType = RigidbodyType2D.Kinematic;
            }

            _rigidbody.linearVelocity = Vector2.zero;
            _rigidbody.angularVelocity = 0f;
        }
    }

    //  Methods
    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _rigidbody.gravityScale = 0f;
        Movable = false;
    }

    public void MoveTo(Vector2 position) => _rigidbody.MovePosition(position);
}
