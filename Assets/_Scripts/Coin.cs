using System;
using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("Suelo")]
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float groundCheckDistance = 2f;

    [Header("Rodado")]
    [SerializeField] private float rollSpeed = 8f;
    [SerializeField] private float maxRollDistance = 2f;

    [Header("Vuelo (parabolico)")]
    [SerializeField] private float maxAirDistance = 2f;
    [SerializeField] private float maxAirTime = 1f;

    [Header("Colisiones")]
    [SerializeField] private float coinRadius = 0.08f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Depuracion")]
    [SerializeField] private bool debugCoin = true;

    public enum State { Flying, Rolling, Landed, Deposited }

    public State CurrentState { get; private set; } = State.Landed;
    public Collider GroundCollider { get; private set; }
    public bool CanBePickedUp => CurrentState == State.Landed || CurrentState == State.Deposited;

    private Transform ownerTransform;
    private Rigidbody ownerBody;

    private Vector3 moveDirection;
    private float travelledDistance;
    private float ownerFacing;

    private float launchSpeed;
    private float gravity;
    private Vector3 velocity;

    private PressureButton depositedButton;

    // ========================================
    // INICIALIZACION
    // ========================================

    public void Init(Transform owner, Rigidbody ownerRigidbody, float minThrowAngle)
    {
        ownerTransform = owner;
        ownerBody = ownerRigidbody;

        // v0 y g se calculan para que, al angulo minimo de vuelo,
        // el tiro alcance justo maxAirDistance en maxAirTime.
        float angleRad = minThrowAngle * Mathf.Deg2Rad;
        float cos = Mathf.Max(0.0001f, Mathf.Cos(angleRad));
        float time = Mathf.Max(0.0001f, maxAirTime);

        launchSpeed = maxAirDistance / (cos * time);
        gravity = (2f * maxAirDistance * Mathf.Tan(angleRad)) / (time * time);
    }

    // ========================================
    // LANZAMIENTO Y MOVIMIENTO
    // ========================================

    public void Launch(Vector3 direction, bool rolling, float facing)
    {
        ownerFacing = facing;
        CurrentState = rolling ? State.Rolling : State.Flying;

        if (rolling)
        {
            moveDirection = direction;
            travelledDistance = 0f;
            SnapToGround();
        }
        else
        {
            velocity = direction * launchSpeed;
        }
    }

    void Update()
    {
        switch (CurrentState)
        {
            case State.Flying:
                StepFlying();
                break;

            case State.Rolling:
                StepRolling();
                break;
        }
    }

    void StepFlying()
    {
        velocity += Vector3.down * gravity * Time.deltaTime;

        Vector3 origin = transform.position;
        Vector3 displacement = velocity * Time.deltaTime;
        float distance = displacement.magnitude;

        if (distance <= 0f)
            return;

        Vector3 direction = displacement / distance;

        if (FindImpact(origin, direction, distance, false, out RaycastHit hit))
        {
            transform.position = origin + direction * hit.distance;

            // Suelo (o un trigger valido, boton/libro): procesar impacto normal.
            if (hit.collider.isTrigger || hit.normal.y > 0.5f)
            {
                HandleImpact(hit, "");
                return;
            }

            // Pared u obstaculo lateral: seguir cayendo en vertical,
            // pegada al objeto con el que ha chocado.
            velocity = new Vector3(0f, velocity.y, 0f);
            return;
        }

        transform.position += displacement;
    }

    void StepRolling()
    {
        float remaining = maxRollDistance - travelledDistance;

        if (remaining <= 0f)
        {
            Land();
            return;
        }

        float distance = Mathf.Min(rollSpeed * Time.deltaTime, remaining);
        Vector3 origin = transform.position;

        // Movimiento solo en el plano horizontal.
        Vector3 rollDirection = new Vector3(moveDirection.x, 0f, moveDirection.z).normalized;

        if (FindImpact(origin, rollDirection, distance, true, out RaycastHit hit))
        {
            transform.position = origin + rollDirection * hit.distance;
            HandleImpact(hit, " (rodando)");
            return;
        }

        transform.position += rollDirection * distance;
        travelledDistance += distance;

        if (travelledDistance >= maxRollDistance)
        {
            if (debugCoin)
                Debug.Log("COIN - Distancia maxima (rodando).");

            Land();
        }
    }

    // ========================================
    // DETECCION DE COLISIONES
    // ========================================

    bool FindImpact(Vector3 origin, Vector3 direction, float distance, bool isRolling, out RaycastHit result)
    {
        result = default;

        RaycastHit[] hits = Physics.SphereCastAll(origin, Mathf.Max(0.001f, coinRadius), direction, distance, hitLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (col == null)
                continue;

            // Ignorar los Colliders del lanzador (el player).
            if (ownerTransform != null && col.transform.IsChildOf(ownerTransform))
                continue;

            if (ownerBody != null && col.attachedRigidbody == ownerBody)
                continue;

            // Ignorar la propia moneda.
            if (col.transform == transform || col.transform.IsChildOf(transform))
                continue;

            // Ignorar el suelo sobre el que ya esta apoyada (rodando), no es un obstaculo.
            if (col == GroundCollider && isRolling)
                continue;

            if (col.isTrigger)
            {
                PressureButton button = col.GetComponentInParent<PressureButton>();
                bool isButtonTrigger = button != null && col == button.ActivationCollider;

                Movable_Book book = col.GetComponentInParent<Movable_Book>();
                bool isBookTrigger = book != null && !book.IsToppled && col == book.TopTriggerCollider;

                if (!isButtonTrigger && !isBookTrigger)
                    continue;
            }
            else
            {
                // Ignorar solapamientos iniciales con colliders solidos.
                if (hit.distance <= 0.0001f)
                    continue;
            }

            result = hit;
            return true;
        }

        return false;
    }

    // ========================================
    // PROCESAR IMPACTO
    // ========================================

    void HandleImpact(RaycastHit hit, string logSuffix)
    {
        Collider col = hit.collider;

        if (debugCoin)
            Debug.Log("COIN - Impacto" + logSuffix + " con: " + col.name + " | Distancia: " + hit.distance.ToString("F3"));

        // BOTON
        PressureButton button = col.GetComponentInParent<PressureButton>();

        if (button != null && col == button.ActivationCollider && button.TryDepositCoin(this))
        {
            depositedButton = button;
            CurrentState = State.Deposited;

            if (debugCoin)
                Debug.Log("COIN - Depositada.");

            return;
        }

        // LIBRO MOVIBLE
        Movable_Book book = col.GetComponentInParent<Movable_Book>();

        if (book != null && col == book.TopTriggerCollider)
            book.BeginFall(ownerFacing);

        Land();
    }

    void Land()
    {
        CurrentState = State.Landed;

        if (debugCoin)
            Debug.Log("COIN - Moneda detenida.");
    }

    // ========================================
    // RECOGIDA
    // ========================================

    public bool TryPickUp(Vector3 playerPosition, Collider playerCollider, float pickupDistance)
    {
        if (!CanBePickedUp)
            return false;

        bool nearby = Vector3.Distance(playerPosition, transform.position) < pickupDistance;

        bool colliding = playerCollider != null &&
            playerCollider.bounds.Intersects(new Bounds(transform.position, Vector3.one * coinRadius * 2f));

        if (!nearby && !colliding)
            return false;

        if (depositedButton != null)
        {
            depositedButton.ReleaseCoin(this);
            depositedButton = null;
        }

        return true;
    }

    public void ForceRelease()
    {
        if (depositedButton != null)
        {
            depositedButton.ReleaseCoin(this);
            depositedButton = null;
        }
    }

    // ========================================
    // SUELO
    // ========================================

    void SnapToGround()
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        float maxDist = groundCheckDistance + 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, maxDist, groundLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (ownerTransform != null && col.transform.IsChildOf(ownerTransform))
                continue;

            if (ownerBody != null && col.attachedRigidbody == ownerBody)
                continue;

            ApplyGroundHit(hit);
            return;
        }

        if (debugCoin)
            Debug.Log("COIN - No se encontro suelo al iniciar el rodado.");
    }

    void ApplyGroundHit(RaycastHit hit)
    {
        transform.position = new Vector3(transform.position.x, hit.point.y + coinRadius, transform.position.z);
        GroundCollider = hit.collider;

        if (debugCoin)
            Debug.Log("COIN - Suelo encontrado en: " + hit.collider.name + " | Altura: " + hit.point.y.ToString("F3"));
    }
}
