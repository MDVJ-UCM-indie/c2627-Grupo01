using System;
using UnityEngine;
using UnityEngine.Serialization;

public class Coin : MonoBehaviour
{
    [Header("Suelo")]
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float rollGroundCheckDistance = 0.2f;

    [Header("Rodado")]
    [SerializeField] private float maxRollDistance = 2f;

    [Header("Vuelo (parabolico)")]
    [FormerlySerializedAs("maxAirDistance")]
    [SerializeField] private float maxAirDistanceX = 2f;
    [SerializeField] private float maxAirDistanceY = 9f;
    [SerializeField] private float maxAirTime = 1f;

    [Header("Colisiones")]
    [SerializeField] private float coinRadius = 0.08f;
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private float bounceFactor = 0.5f;

    [Header("Depuracion")]
    [SerializeField] private bool debugCoin = true;

    public enum State { Flying, Rolling, Landed, Deposited }

    public State CurrentState { get; private set; } = State.Landed;
    public Collider GroundCollider { get; private set; }

    private Transform ownerTransform;
    private Rigidbody ownerBody;

    private Vector3 moveDirection;
    private float travelledDistance;
    private float ownerFacing;
    private bool wasParabola;
    private float rollSpeed;
    private float currentRollSpeed;

    private float launchSpeedXY;
    private float launchSpeedY;
    private float gravityXY;
    private float gravityY;
    private float currentGravity;
    private Vector3 velocity;

    private Vector3 flightOrigin;
    private Vector3 flightVelocity0;
    private float flightElapsed;

    private Collider lastWallCollider;
    private Vector3 lastWallNormal;

    private PressureButton depositedButton;

    // ========================================
    // INICIALIZACION
    // ========================================

    public void Init(Transform owner, Rigidbody ownerRigidbody)
    {
        ownerTransform = owner;
        ownerBody = ownerRigidbody;

        float time = Mathf.Max(0.0001f, maxAirTime);

        // Calibrado con MRU (eje Z) + MRUA (eje Y) para que, a 45º,
        // el tiro recorra maxAirDistanceX en maxAirTime segundos (subida+bajada).
        gravityXY = 2f * maxAirDistanceX / (time * time);
        launchSpeedXY = Mathf.Sqrt(2f) * maxAirDistanceX / time;

        // A 90º, la subida dura maxAirTime/2 y alcanza maxAirDistanceY de altura:
        // t_subida = v0/g = time/2  y  h_max = v0^2/(2g) = maxAirDistanceY.
        gravityY = 8f * maxAirDistanceY / (time * time);
        launchSpeedY = 4f * maxAirDistanceY / time;

        rollSpeed = maxAirDistanceX / time;
    }

    // ========================================
    // LANZAMIENTO Y MOVIMIENTO
    // ========================================

    public void Launch(Vector3 direction, float facing, bool isParabola, float elevationAngle, float verticalBoostMinAngle)
    {
        ownerFacing = facing;
        wasParabola = isParabola;

        CurrentState = State.Flying;

        // Cerca de la vertical (>= verticalBoostMinAngle) se usan la velocidad
        // y la gravedad calibradas con maxAirDistanceY; si no, las de maxAirDistanceX.
        bool isVertical = Mathf.Abs(elevationAngle) >= verticalBoostMinAngle;

        currentGravity = isVertical ? gravityY : gravityXY;
        velocity = direction * (isVertical ? launchSpeedY : launchSpeedXY);

        flightOrigin = transform.position;
        flightVelocity0 = velocity;
        flightElapsed = 0f;

        lastWallCollider = null;

        if (debugCoin)
            Debug.Log("COIN - Lanzado. angulo=" + elevationAngle.ToString("F1") +
                " vertical=" + isVertical +
                " v0=" + velocity.ToString("F2") +
                " gravedad=" + currentGravity.ToString("F2"));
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
        flightElapsed += Time.deltaTime;

        Vector3 accel = Vector3.down * currentGravity;

        // v = v0 + a*t
        velocity = flightVelocity0 + accel * flightElapsed;

        // xf = x0 + v0*t + 1/2*a*t^2 (posicion exacta, no acumulada frame a frame).
        Vector3 targetPosition = flightOrigin
            + flightVelocity0 * flightElapsed
            + 0.5f * accel * (flightElapsed * flightElapsed);

        Vector3 origin = transform.position;
        Vector3 displacement = targetPosition - origin;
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

            // Pared u obstaculo lateral: rebota en horizontal (la vertical sigue igual, sin tocarla).
            // Se aplana la normal a X/Z para no heredar una normal de esquina rara con componente
            // vertical grande, que es lo que mandaba la moneda muy lejos con Reflect en 3D.
            Vector3 wallNormalXZ = new Vector3(hit.normal.x, 0f, hit.normal.z);

            if (wallNormalXZ.sqrMagnitude < 0.0001f)
                wallNormalXZ = new Vector3(-direction.x, 0f, -direction.z);

            wallNormalXZ.Normalize();

            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 bouncedHorizontal = Vector3.Reflect(horizontalVelocity, wallNormalXZ) * bounceFactor;

            velocity = new Vector3(bouncedHorizontal.x, velocity.y, bouncedHorizontal.z);

            flightOrigin = transform.position;
            flightVelocity0 = velocity;
            flightElapsed = 0f;

            lastWallCollider = hit.collider;
            lastWallNormal = hit.normal;
            return;
        }

        transform.position = targetPosition;
    }

    void StepRolling()
    {
        float remaining = maxRollDistance - travelledDistance;

        if (remaining <= 0f)
        {
            Land();
            return;
        }

        float distance = Mathf.Min(currentRollSpeed * Time.deltaTime, remaining);
        Vector3 origin = transform.position;

        // Movimiento solo en el plano horizontal.
        Vector3 rollDirection = new Vector3(moveDirection.x, 0f, moveDirection.z).normalized;

        if (FindImpact(origin, rollDirection, distance, true, out RaycastHit hit))
        {
            transform.position = origin + rollDirection * hit.distance;
            HandleImpact(hit, " (rodando)");
            return;
        }

        Vector3 nextPosition = origin + rollDirection * distance;

        // Si al avanzar deja de haber suelo debajo, cae en parabolico desde ahi.
        if (!TryFindGroundBelow(nextPosition, out RaycastHit groundHit))
        {
            transform.position = nextPosition;
            FallFromRolling(rollDirection);
            return;
        }

        transform.position = new Vector3(nextPosition.x, groundHit.point.y + coinRadius, nextPosition.z);
        GroundCollider = groundHit.collider;
        travelledDistance += distance;

        if (travelledDistance >= maxRollDistance)
        {
            if (debugCoin)
                Debug.Log("COIN - Distancia maxima (rodando).");

            Land();
        }
    }

    void FallFromRolling(Vector3 rollDirection)
    {
        CurrentState = State.Flying;
        velocity = rollDirection * currentRollSpeed;

        flightOrigin = transform.position;
        flightVelocity0 = velocity;
        flightElapsed = 0f;

        lastWallCollider = null;
        GroundCollider = null;

        if (debugCoin)
            Debug.Log("COIN - Se acaba el suelo rodando, empieza a caer.");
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
                // Ignorar solapamientos iniciales, pero solo contra la misma cara de pared
                // de la que venimos (para no quedarnos enganchados en ella). Un contacto
                // nuevo contra otra cara del mismo collider (p.ej. la de arriba tras rozar
                // un lateral fino) SI debe registrarse aunque la distancia sea casi 0.
                bool sameWallFace = col == lastWallCollider &&
                    Vector3.Dot(hit.normal, lastWallNormal) > 0.99f;

                if (hit.distance <= 0.0001f && sameWallFace)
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
        bool wasFlying = CurrentState == State.Flying;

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

        // Si veniamos volando y el impacto es de suelo (no una pared), se queda rodando lentamente desde el punto de contacto real.
        if (wasFlying && hit.normal.y > 0.5f)
        {
            StartRollingFromImpact(hit);
            return;
        }

        Land();
    }

    void StartRollingFromImpact(RaycastHit hit)
    {
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);

        // Si cae casi en vertical, usar el lado del lanzador como direccion.
        moveDirection = horizontalVelocity.sqrMagnitude > 0.0001f ? horizontalVelocity.normalized : new Vector3(0f, 0f, ownerFacing);

        CurrentState = State.Rolling;
        GroundCollider = hit.collider;
        travelledDistance = 0f;

        // Cambiar rollspeed cuando cae la moneda
        currentRollSpeed = wasParabola ? horizontalVelocity.magnitude : rollSpeed;

        // Mantiene la X/Z donde ya estaba (puesta por el barrido justo antes de llamar aqui)
        // y solo ajusta la altura; usar hit.point.x/z puede saltar a otro sitio en bordes finos.
        transform.position = new Vector3(transform.position.x, hit.point.y + coinRadius, transform.position.z);

        if (debugCoin)
            Debug.Log("COIN - Contacto con el suelo, empieza a rodar.");
    }

    void Land()
    {
        CurrentState = State.Landed;

        if (debugCoin)
            Debug.Log("COIN - Moneda detenida.");
    }

    public void PlaceOnGround(Vector3 position)
    {
        if (TryFindGroundBelow(position, out RaycastHit groundHit))
        {
            transform.position = new Vector3(position.x, groundHit.point.y + coinRadius, position.z);
            GroundCollider = groundHit.collider;
        }
        else
        {
            transform.position = position;
            GroundCollider = null;
        }

        CurrentState = State.Landed;

        if (debugCoin)
            Debug.Log("COIN - Moneda posada.");
    }

    // ========================================
    // RECOGIDA
    // ========================================

    public bool IsNearPlayer(Vector3 playerPosition, Collider playerCollider, float pickupDistance)
    {
        bool nearby = Vector3.Distance(playerPosition, transform.position) < pickupDistance;

        bool colliding = playerCollider != null &&
            playerCollider.bounds.Intersects(new Bounds(transform.position, Vector3.one * coinRadius * 2f));

        return nearby || colliding;
    }

    public bool TryPickUp(Vector3 playerPosition, Collider playerCollider, float pickupDistance)
    {
        if (!IsNearPlayer(playerPosition, playerCollider, pickupDistance))
            return false;

        if (depositedButton != null)
        {
            depositedButton.ReleaseCoin(this);
            depositedButton = null;
        }

        // Detener cualquier movimiento (vuelo o rodado) al recogerla.
        CurrentState = State.Landed;
        velocity = Vector3.zero;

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

    public void Recall()
    {
        if (depositedButton != null)
        {
            depositedButton.ReleaseCoin(this);
            depositedButton = null;
        }

        // Detener cualquier movimiento (vuelo o rodado) al recogerla, sin importar donde este.
        CurrentState = State.Landed;
        velocity = Vector3.zero;

        if (debugCoin)
            Debug.Log("COIN - Moneda recuperada con R.");
    }

    // ========================================
    // SUELO
    // ========================================

    bool TryFindGroundBelow(Vector3 position, out RaycastHit result)
    {
        result = default;

        Vector3 origin = position + Vector3.up * 0.1f;
        float maxDist = rollGroundCheckDistance + 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, maxDist, groundLayers, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (ownerTransform != null && col.transform.IsChildOf(ownerTransform))
                continue;

            if (ownerBody != null && col.attachedRigidbody == ownerBody)
                continue;

            result = hit;
            return true;
        }

        return false;
    }
}
