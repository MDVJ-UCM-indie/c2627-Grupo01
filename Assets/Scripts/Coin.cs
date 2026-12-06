using UnityEngine;

public class Coin : MonoBehaviour
{
    //  Inspector
    [Header("Dependencies")]
    [SerializeField] private GameObject _staticVariant;
    [SerializeField] private GameObject _rollHorizontalVariant;
    [SerializeField] private GameObject _rollVerticalVariant;

    [Header("Settings")]
    [SerializeField, Min(0f)] private float _speed = 1f;

    //  Fields
    private Rigidbody2D _rigidbody;
    private Collider2D[] _colliders;

    //  Enumerations
    private enum Movement
    {
        Static,
        Horizontal,
        Vertical,
    }

    //  Methods
    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _colliders = GetComponents<Collider2D>();
        _rigidbody.gravityScale = 0f;

        SetMovement(Movement.Static);
    }
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.rigidbody != null && collision.rigidbody.GetComponent<CharacterMotion>())
            return;

        SetMovement(Movement.Static);
    }

    public void Throw(Vector3 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float snappedAngle = Mathf.Round(angle / 90f) * 90f;

        direction = Quaternion.Euler(0, 0, snappedAngle) * Vector3.right;
        _rigidbody.linearVelocity = _speed * direction.normalized;

        SetMovement(
            (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
                ? Movement.Horizontal
                : Movement.Vertical
        );
    }

    private void SetMovement(Movement movement)
    {
        _staticVariant.SetActive(false);
        _rollHorizontalVariant.SetActive(false);
        _rollVerticalVariant.SetActive(false);

        if (movement == Movement.Static)
        {
            _rigidbody.bodyType = RigidbodyType2D.Kinematic;
            _rigidbody.linearVelocity = Vector2.zero;
            transform.position = (Vector2)Vector2Int.RoundToInt(transform.position);
            _staticVariant.SetActive(true);

            for (int i = 0; i < _colliders.Length; i++)
                _colliders[i].enabled = true;
        }
        else
        {
            if (movement == Movement.Horizontal)
                _rollHorizontalVariant.SetActive(true);
            else
                _rollVerticalVariant.SetActive(true);

            _staticVariant.SetActive(false);
            _rigidbody.bodyType = RigidbodyType2D.Dynamic;

            for (int i = 0; i < _colliders.Length; i++)
                _colliders[i].enabled = false;
        }
    }
}
