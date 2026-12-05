
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(BoxCollider))]
public class Movable_Book : MonoBehaviour
{
    [Header("Caida")]
    [SerializeField] private float fallDuration = 0.8f;
    [SerializeField] private float fallAngle = 90f;

    [Header("Referencias")]
    [SerializeField] private BoxCollider bookCollider;
    [SerializeField] private Collider topTrigger;

    [Header("Colisiones")]
    [SerializeField] private LayerMask blockingLayers = ~0;

    [Header("Cajas que pueden tumbar el libro")]
    [SerializeField] private LayerMask pullableLayers;

    public bool IsToppled { get; private set; }

    // Mantener compatibilidad con CoinThrow.
    public Collider TopTriggerCollider => topTrigger;

    private Rigidbody rb;
    private Rigidbody triggeringBody;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Vector3 pivotPoint;

    private float timer;
    private float fallDirection;
    private float lastProgress;

    private bool isFalling;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (bookCollider == null)
            bookCollider = GetComponent<BoxCollider>();

        // Buscar la Layer Pullable si no se asigno.
        if (pullableLayers.value == 0)
            pullableLayers = LayerMask.GetMask("Pullable");

        if (bookCollider == null || topTrigger == null)
        {
            Debug.LogError(
                "Falta Book Collider o Top Trigger.",
                this
            );

            enabled = false;
            return;
        }

        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        topTrigger.isTrigger = true;
    }

    // ========================================
    // DETECCION DEL TRIGGER SUPERIOR
    // ========================================

    void OnTriggerEnter(Collider other)
    {
        CheckTrigger(other);
    }

    void OnTriggerStay(Collider other)
    {
        CheckTrigger(other);
    }

    void CheckTrigger(Collider other)
    {
        if (IsToppled || isFalling)
            return;

        if (other == null || other.isTrigger)
            return;

        if (!topTrigger.enabled)
            return;

        // Ignorar los Colliders del propio libro.
        if (other.attachedRigidbody == rb)
            return;

        // Solo aceptar contactos en el trigger superior.
        if (!topTrigger.bounds.Intersects(other.bounds))
            return;

        // CASO 1: Perez trepa y toca el trigger.
        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player != null)
        {
            player.TryToppleBook(this);
            return;
        }

        // CASO 2: una caja Pullable toca el trigger.
        CheckPullable(other);
    }

    // ========================================
    // DETECTAR CAJAS PULLABLE
    // ========================================

    void CheckPullable(Collider other)
    {
        Rigidbody boxRb = other.attachedRigidbody;

        // La caja debe tener Rigidbody.
        if (boxRb == null || boxRb == rb)
            return;

        // Comprobar Layer del Collider y del Rigidbody.
        bool isPullable =
            IsInLayerMask(
                other.gameObject.layer,
                pullableLayers
            ) ||
            IsInLayerMask(
                boxRb.gameObject.layer,
                pullableLayers
            );

        if (!isPullable)
            return;

        // Calcular de que lado llega la caja.
        float difference =
            bookCollider.bounds.center.z -
            other.bounds.center.z;

        float direction;

        if (Mathf.Abs(difference) > 0.01f)
        {
            // Caja a la izquierda -> cae hacia +Z.
            // Caja a la derecha -> cae hacia -Z.
            direction = Mathf.Sign(difference);
        }
        else
        {
            // Si los centros coinciden, usar
            // la direccion de movimiento.
            float velocity = boxRb.linearVelocity.z;

            if (Mathf.Abs(velocity) < 0.01f)
                return;

            direction = Mathf.Sign(velocity);
        }

        // Activar el vuelco.
        if (BeginFall(direction))
        {
            // Ignorar temporalmente la caja que
            // inicio la caida para evitar que una
            // interseccion inicial bloquee el giro.
            triggeringBody = boxRb;

            Debug.Log(
                "Libro tumbado por: " + boxRb.name
            );
        }
    }

    bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

    // ========================================
    // INICIAR CAIDA
    // ========================================

    public bool BeginFall(float direction)
    {
        if (IsToppled || isFalling)
            return false;

        IsToppled = true;
        isFalling = true;

        fallDirection = direction > 0f ? 1f : -1f;

        startPosition = rb.position;
        startRotation = rb.rotation;

        Bounds bounds = bookCollider.bounds;

        // Esquina inferior hacia la que cae.
        pivotPoint = new Vector3(
            bounds.center.x,
            bounds.min.y,
            fallDirection > 0f
                ? bounds.max.z
                : bounds.min.z
        );

        timer = 0f;
        lastProgress = 0f;
        triggeringBody = null;

        // No permitir nuevos vuelcos.
        topTrigger.enabled = false;

        return true;
    }

    // ========================================
    // ANIMACION DE CAIDA
    // ========================================

    void FixedUpdate()
    {
        if (!isFalling)
            return;

        timer += Time.fixedDeltaTime;

        float t = Mathf.Clamp01(
            timer / Mathf.Max(fallDuration, 0.01f)
        );

        // La caida acelera progresivamente.
        float nextProgress = t * t;

        // Comprobar posibles obstaculos.
        if (IsBlocked(nextProgress))
        {
            float low = lastProgress;
            float high = nextProgress;

            // Buscar el ultimo angulo seguro.
            for (int i = 0; i < 10; i++)
            {
                float middle = (low + high) * 0.5f;

                if (IsBlocked(middle))
                    high = middle;
                else
                    low = middle;
            }

            ApplyRotation(low);

            isFalling = false;
            triggeringBody = null;
            return;
        }

        ApplyRotation(nextProgress);

        lastProgress = nextProgress;

        if (t >= 1f)
        {
            isFalling = false;
            triggeringBody = null;
        }
    }

    // ========================================
    // CALCULAR ROTACION DESDE LA BASE
    // ========================================

    void CalculatePose(
        float progress,
        out Vector3 position,
        out Quaternion rotation)
    {
        float angle =
            fallAngle * progress * fallDirection;

        Quaternion change = Quaternion.AngleAxis(
            angle,
            Vector3.right
        );

        rotation = change * startRotation;

        position = pivotPoint +
            change * (startPosition - pivotPoint);
    }

    void ApplyRotation(float progress)
    {
        CalculatePose(
            progress,
            out Vector3 position,
            out Quaternion rotation
        );

        rb.MovePosition(position);
        rb.MoveRotation(rotation);
    }

    // ========================================
    // COMPROBAR COLISIONES AL CAER
    // ========================================

    bool IsBlocked(float progress)
    {
        CalculatePose(
            progress,
            out Vector3 position,
            out Quaternion rotation
        );

        Vector3 scale = transform.lossyScale;

        Vector3 halfSize = Vector3.Scale(
            bookCollider.size * 0.5f,
            new Vector3(
                Mathf.Abs(scale.x),
                Mathf.Abs(scale.y),
                Mathf.Abs(scale.z)
            )
        );

        Vector3 localCenter = Vector3.Scale(
            bookCollider.center,
            scale
        );

        Vector3 center =
            position + rotation * localCenter;

        Collider[] colliders = Physics.OverlapBox(
            center,
            halfSize,
            rotation,
            blockingLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider other in colliders)
        {
            if (other == bookCollider)
                continue;

            // Ignorar Colliders del mismo libro.
            if (other.attachedRigidbody == rb)
                continue;

            // Ignorar solo la caja que desencadeno
            // esta caida.
            if (triggeringBody != null &&
                other.attachedRigidbody == triggeringBody)
            {
                continue;
            }

            if (Physics.GetIgnoreLayerCollision(
                gameObject.layer,
                other.gameObject.layer))
            {
                continue;
            }

            bool overlapping = Physics.ComputePenetration(
                bookCollider,
                position,
                rotation,
                other,
                other.transform.position,
                other.transform.rotation,
                out Vector3 separationDirection,
                out float penetration
            );

            if (overlapping && penetration > 0.001f)
                return true;
        }

        return false;
    }
}
