
using UnityEngine;
using UnityEngine.InputSystem;

public enum State
{
    Normal,
    Climbing,
    Mantling
}

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] private float timeToMaxSpeed = 0.2f;
    [SerializeField] private float maxSpeed = 5f;
    [SerializeField] private float timeToStop = 0.2f;

    [Header("Visual")]
    [SerializeField] private Transform visual;

    [Header("Escalada")]
    [SerializeField] private float climbSpeedNoCoin = 3f;
    [SerializeField] private float climbSpeedCoin = 2f;
    [SerializeField] private float climbHeightNoCoin = 5f;
    [SerializeField] private float climbHeightCoin = 3f;
    [SerializeField] private LayerMask climbableLayers;
    [SerializeField] private float detectionDistance = 0.2f;
    [SerializeField] private Collider playerCollider;

    [Header("Subida al borde")]
    [SerializeField] private float mantleSpeed = 3f;
    [SerializeField] private float mantleDepth = 0.15f;
    [SerializeField] private float ledgeClearance = 0.05f;

    [Header("Escalones y pendientes")]
    [SerializeField] private float maxStepHeight = 0.6f;
    [SerializeField] private float stepForward = 0.15f;
    [SerializeField] private float stepUpSpeed = 1.5f;
    [SerializeField] private float maxSlopeAngle = 60f;

    public State state = State.Normal;
    public bool lazo;

    private Rigidbody rb;
    private CoinThrow coinThrow;

    private float input;
    private bool upInput;
    private float currentSpeed;
    private float climbDirection;

    private bool canClimb = true;

    // Escalada normal
    private float maxClimbY;
    private float topY;
    private float targetZ;
    private float climbTimer;
    private float climbTimeLimit;

    // Subida al borde
    private float mantleTimer;
    private float mantleTimeLimit;

    // Escalones peque�os
    private bool isStepping;
    private float stepTargetY;
    private float stepTargetZ;
    private float stepDirection;
    private float stepTimer;
    private float stepTimeLimit;

    // Libros especiales
    private Movable_Book currentBook;

    //  Properties
    private bool HasCoin() => coinThrow != null && coinThrow.HasCoin;
    private float GetClimbSpeed() => HasCoin() ? climbSpeedCoin : climbSpeedNoCoin;
    private float GetMaxClimbHeight() => HasCoin() ? climbHeightCoin : climbHeightNoCoin;
    private bool IsHoldingClimbInput() => input == climbDirection || upInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        coinThrow = GetComponent<CoinThrow>();

        if (playerCollider == null)
            playerCollider = GetComponentInChildren<Collider>();

        if (playerCollider == null)
        {
            Debug.LogError(
                "No se encontr� el Collider del jugador."
            );

            enabled = false;
            return;
        }

        // Movimiento en plano YZ.
        rb.constraints =
            RigidbodyConstraints.FreezeRotation |
            RigidbodyConstraints.FreezePositionX;

        rb.useGravity = true;
    }

    void Update()
    {
        input = 0f;
        upInput = false;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.aKey.isPressed)
            input -= 1f;

        if (Keyboard.current.dKey.isPressed)
            input += 1f;

        if (Keyboard.current.wKey.isPressed)
            upInput = true;

        UpdateVisualRotation(input);
    }

    public void UpdateVisualRotation(float direction)
    {
        if (visual == null || direction == 0f)
            return;

        visual.localEulerAngles = new Vector3(
            0f,
            direction < 0f ? 180f : 0f,
            0f
        );
    }

    void FixedUpdate()
    {
        // Subida progresiva de escalones.
        if (isStepping)
        {
            StepUp();
            return;
        }

        // Escalada normal.
        if (state == State.Climbing)
        {
            Climb();
            return;
        }

        // Subida al borde.
        if (state == State.Mantling)
        {
            Mantle();
            return;
        }

        // Recuperar escalada al soltar
        // la direcci�n estando en el suelo.
        if (input == 0f && IsGrounded())
        {
            canClimb = true;
        }

        // Primero comprobar escalones peque�os.
        if (TryStartSmallStep())
            return;

        // Despu�s comprobar paredes escalables.
        if (canClimb && FindWall(out RaycastHit hit))
        {
            StartClimbing(hit);
            return;
        }

        Move();
    }

    // ========================================
    // MOVIMIENTO NORMAL Y PENDIENTES
    // ========================================

    void Move()
    {
        float horizontal = input;

        if (!canClimb && FindWall(out _))
            horizontal = 0f;

        // Seguir las pendientes. 
        if (horizontal != 0f &&
            GetGround(out RaycastHit ground))
        {
            float angle = Vector3.Angle(
                ground.normal,
                Vector3.up
            );

            if (angle > 1f &&
                angle <= maxSlopeAngle)
            {
                Vector3 direction =
                    Vector3.ProjectOnPlane(
                        Vector3.forward * horizontal,
                        ground.normal
                    ).normalized;

                rb.linearVelocity =
                    direction * maxSpeed;

                return;
            }
        }

        // Acelerar o frenar hacia la velocidad objetivo
        float target = horizontal * maxSpeed;
        float time = horizontal != 0f ? timeToMaxSpeed : timeToStop;
        float step = time > 0f
            ? (maxSpeed / time) * Time.fixedDeltaTime
            : float.MaxValue; // tiempo 0 = instantáneo

        currentSpeed = Mathf.MoveTowards(currentSpeed, target, step);

        rb.linearVelocity = new Vector3(
            0f,
            rb.linearVelocity.y,
            currentSpeed
        );
    }

    // ========================================
    // DETECTAR ESCALONES PEQUE�OS
    // ========================================

    bool TryStartSmallStep()
    {
        if (input == 0f)
            return false;

        if (!GetGround(out RaycastHit ground))
            return false;

        // No activar Step Up cuando
        // ya est� caminando por una pendiente.
        if (Vector3.Angle(
            ground.normal,
            Vector3.up
        ) > 3f)
        {
            return false;
        }

        Bounds bounds = playerCollider.bounds;

        Vector3 direction =
            Vector3.forward * input;

        float distance =
            bounds.extents.z + detectionDistance;

        // Detectar un obst�culo cerca de los pies.
        Vector3 lowOrigin = new Vector3(
            bounds.center.x,
            bounds.min.y + 0.05f,
            bounds.center.z
        );

        if (!Physics.Raycast(
            lowOrigin,
            direction,
            out RaycastHit obstacle,
            distance,
            climbableLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // Comprobar que hay espacio sobre el borde.
        Vector3 highOrigin =
            lowOrigin +
            Vector3.up * (maxStepHeight + 0.05f);

        if (Physics.Raycast(
            highOrigin,
            direction,
            distance,
            climbableLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        // Buscar la superficie superior.
        Vector3 probe = new Vector3(
            bounds.center.x,
            bounds.min.y + maxStepHeight + 0.1f,
            bounds.center.z +
                input * (bounds.extents.z + stepForward)
        );

        if (!Physics.Raycast(
            probe,
            Vector3.down,
            out RaycastHit landing,
            maxStepHeight + 0.2f,
            climbableLayers,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float height =
            landing.point.y - bounds.min.y;

        if (height <= 0.03f ||
            height > maxStepHeight)
        {
            return false;
        }

        float slopeAngle = Vector3.Angle(
            landing.normal,
            Vector3.up
        );

        if (slopeAngle > maxSlopeAngle)
            return false;

        // Comenzar subida progresiva.
        StartSmallStep(height, obstacle.distance);

        return true;
    }

    // ========================================
    // INICIAR SUBIDA DE ESCALON
    // ========================================

    void StartSmallStep(
        float height,
        float obstacleDistance)
    {
        isStepping = true;

        // Utilizamos Climbing para bloquear
        // otras acciones mientras sube.
        state = State.Climbing;

        stepDirection = input;

        // Altura a la que deben llegar sus pies.
        stepTargetY =
            rb.position.y + height + 0.02f;

        // Avance necesario para quedar
        // sobre la parte superior del escal�n.
        float forwardDistance =
            obstacleDistance +
            playerCollider.bounds.extents.z +
            stepForward;

        stepTargetZ =
            rb.position.z +
            stepDirection * forwardDistance;

        stepTimer = 0f;

        // Tiempo de seguridad.
        stepTimeLimit =
            height / Mathf.Max(stepUpSpeed, 0.01f) +
            forwardDistance / Mathf.Max(maxSpeed, 0.01f) +
            1f;

        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
    }

    // ========================================
    // SUBIDA PROGRESIVA DEL ESCALON
    // ========================================

    void StepUp()
    {
        stepTimer += Time.fixedDeltaTime;

        // Cancelar si deja de mantener
        // la direcci�n original.
        if (input != stepDirection ||
            stepTimer >= stepTimeLimit)
        {
            StopSmallStep();
            return;
        }

        float remainingY =
            stepTargetY - rb.position.y;

        // FASE 1: ascender lentamente.
        if (remainingY > 0.01f)
        {
            float verticalSpeed = Mathf.Min(
                stepUpSpeed,
                remainingY / Time.fixedDeltaTime
            );

            rb.linearVelocity = new Vector3(
                0f,
                verticalSpeed,
                0f
            );

            return;
        }

        // FASE 2: avanzar sobre el escal�n.
        float remainingZ =
            (stepTargetZ - rb.position.z) *
            stepDirection;

        if (remainingZ > 0.01f)
        {
            float horizontalSpeed = Mathf.Min(
                maxSpeed,
                remainingZ / Time.fixedDeltaTime
            );

            rb.linearVelocity = new Vector3(
                0f,
                0f,
                stepDirection * horizontalSpeed
            );

            return;
        }

        // Escal�n superado.
        StopSmallStep();
    }

    void StopSmallStep()
    {
        isStepping = false;
        state = State.Normal;

        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
    }

    // ========================================
    // DETECCION DE PAREDES
    // ========================================

    bool FindWall(out RaycastHit hit)
    {
        hit = default;

        if (input == 0f)
            return false;

        Bounds bounds = playerCollider.bounds;

        Vector3 origin = new Vector3(
            bounds.center.x,
            bounds.min.y + bounds.size.y * 0.25f,
            bounds.center.z
        );

        Vector3 direction =
            Vector3.forward * input;

        bool detected = Physics.Raycast(
            origin,
            direction,
            out hit,
            bounds.extents.z + detectionDistance,
            climbableLayers,
            QueryTriggerInteraction.Ignore
        );

        return detected &&
               Mathf.Abs(hit.normal.y) < 0.3f;
    }

    // ========================================
    // INICIO DE ESCALADA NORMAL
    // ========================================

    void ResolveWallTop(
        RaycastHit initialHit,
        float direction,
        out Collider topCollider,
        out float wallTopY)
    {
        topCollider = initialHit.collider;
        wallTopY = topCollider.bounds.max.y;

        Bounds bounds = playerCollider.bounds;
        Vector3 rayDirection = Vector3.forward * direction;
        float rayDistance = Mathf.Max(
            bounds.extents.z + detectionDistance,
            Mathf.Abs(initialHit.point.z - bounds.center.z) + detectionDistance
        );

        const int maxSegments = 32;
        float[] probeOffsets = { 0.02f, 0.06f };

        for (int i = 0; i < maxSegments; i++)
        {
            bool foundAbove = false;

            for (int j = 0; j < probeOffsets.Length; j++)
            {
                Vector3 origin = new Vector3(
                    bounds.center.x,
                    wallTopY + probeOffsets[j],
                    bounds.center.z
                );

                if (!Physics.Raycast(
                    origin,
                    rayDirection,
                    out RaycastHit nextHit,
                    rayDistance,
                    climbableLayers,
                    QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                if (nextHit.collider == topCollider ||
                    Mathf.Abs(nextHit.normal.y) >= 0.3f ||
                    nextHit.collider.bounds.max.y <= wallTopY + 0.01f)
                {
                    continue;
                }

                topCollider = nextHit.collider;
                wallTopY = topCollider.bounds.max.y;
                foundAbove = true;
                break;
            }

            if (!foundAbove)
                break;
        }
    }

    void StartClimbing(RaycastHit hit)
    {
        state = State.Climbing;
        currentSpeed = 0f;
        canClimb = false;

        climbDirection = input;

        currentBook =
            hit.collider.GetComponentInParent<Movable_Book>();

        if (currentBook != null &&
            currentBook.IsToppled)
        {
            currentBook = null;
        }

        float startY = rb.position.y;

        maxClimbY =
            startY + Mathf.Max(0.01f, GetMaxClimbHeight());

        float feetOffset =
            rb.position.y - playerCollider.bounds.min.y;

        ResolveWallTop(
            hit,
            climbDirection,
            out Collider topCollider,
            out float wallTopY
        );

        topY =
            wallTopY +
            feetOffset + ledgeClearance;

        // Los libros especiales pueden alcanzar
        // su trigger aunque sean m�s altos.
        if (currentBook != null)
        {
            maxClimbY = Mathf.Max(
                maxClimbY,
                topY + 0.1f
            );
        }

        float edgeZ = climbDirection > 0f
            ? topCollider.bounds.min.z
            : topCollider.bounds.max.z;

        targetZ = edgeZ + climbDirection *
            (playerCollider.bounds.extents.z + mantleDepth);

        float climbDistance = Mathf.Max(
            0f,
            Mathf.Min(topY, maxClimbY) - startY
        );

        climbTimer = 0f;

        climbTimeLimit =
            climbDistance /
            Mathf.Max(GetClimbSpeed(), 0.01f) + 0.75f;

        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
    }

    // ========================================
    // ESCALADA VERTICAL
    // ========================================

    void Climb()
    {
        if (input == -climbDirection)
        {
            StopClimbing();
            return;
        }

        if (IsHoldingClimbInput())
        {
            float destinationY = Mathf.Min(topY, maxClimbY);

            if (rb.position.y >= destinationY - 0.01f)
            {
                if (currentBook != null)
                {
                    StopClimbing();
                }
                else if (topY <= maxClimbY)
                {
                    StartMantle();
                }
                else
                {
                    // Reached max climb height on a tall wall: hold position instead of falling.
                    rb.linearVelocity = Vector3.zero;
                }

                return;
            }

            float remaining = destinationY - rb.position.y;
            float verticalSpeed = Mathf.Min(
                GetClimbSpeed(),
                remaining / Time.fixedDeltaTime
            );

            rb.linearVelocity = new Vector3(0f, Mathf.Max(0f, verticalSpeed), 0f);
            return;
        }

        // Not holding climb input: descend slowly until grounded.
        if (IsGrounded())
        {
            StopClimbing();
            return;
        }

        rb.linearVelocity = new Vector3(0f, -GetClimbSpeed(), 0f);
    }

    // ========================================
    // SUBIDA AL BORDE
    // ========================================

    void StartMantle()
    {
        state = State.Mantling;

        mantleTimer = 0f;

        mantleTimeLimit =
            Mathf.Abs(targetZ - rb.position.z) /
            Mathf.Max(mantleSpeed, 0.01f) + 0.75f;

        rb.linearVelocity = Vector3.zero;
    }

    void Mantle()
    {
        mantleTimer += Time.fixedDeltaTime;

        if (input != climbDirection ||
            mantleTimer >= mantleTimeLimit)
        {
            StopClimbing();
            return;
        }

        float remaining =
            (targetZ - rb.position.z) *
            climbDirection;

        if (remaining <= 0.01f)
        {
            StopClimbing();
            return;
        }

        float horizontalSpeed = Mathf.Min(
            mantleSpeed,
            remaining / Time.fixedDeltaTime
        );

        rb.linearVelocity = new Vector3(
            0f,
            0f,
            climbDirection * horizontalSpeed
        );
    }

    // ========================================
    // LIBROS QUE SE TUMBAN
    // ========================================

    public void TryToppleBook(Movable_Book book)
    {
        if (state != State.Climbing ||
            isStepping)
        {
            return;
        }

        if (currentBook != book)
            return;

        if (input != climbDirection)
            return;

        if (book.BeginFall(climbDirection))
        {
            StopClimbing();
        }
    }

    // ========================================
    // FIN DE ESCALADA
    // ========================================

    void StopClimbing()
    {
        state = State.Normal;
        currentSpeed = 0f;

        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;

        currentBook = null;
    }

    // ========================================
    // DETECCION DE SUELO
    // ========================================

    bool GetGround(out RaycastHit hit)
    {
        Bounds bounds = playerCollider.bounds;

        return Physics.Raycast(
            bounds.center,
            Vector3.down,
            out hit,
            bounds.extents.y + 0.15f,
            ~0,
            QueryTriggerInteraction.Ignore
        ) && hit.collider.attachedRigidbody != rb;
    }

    bool IsGrounded()
    {
        return GetGround(out _);
    }
}
