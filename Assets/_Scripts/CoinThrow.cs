
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class CoinThrow : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform coin;
    [SerializeField] private Transform backPoint;
    [SerializeField] private Transform handPoint;
    [SerializeField] private LineRenderer aimLine;

    [Header("Apuntado - UI")]
    [SerializeField] private float aimSpeed = 90f;
    [SerializeField] private float minAngle = -70f;
    [SerializeField] private float maxAngle = 75f;
    [SerializeField] private float aimLineDistance = .25f;
    [SerializeField] private float lineWidth = 0.035f;

    [Header("Lanzamiento")]
    [SerializeField] private float maxDistance = .5f;
    [SerializeField] private float throwSpeed = 12f;
    [SerializeField] private float returnSpeed = 15f;
    [SerializeField] private float coinRadius = 0.06f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Depuracion")]
    [SerializeField] private bool debugCoin = true;

    private enum CoinState
    {
        Back,
        Aiming,
        Flying,
        Rolling,
        Deposited,
        Returning
    }

    private CoinState coinState = CoinState.Back;

    private PlayerController player;
    private Rigidbody playerRb;
    private Coin coinScript;
    private PressureButton depositedButton;

    private bool isSelected = true;
    private bool playerLocked;

    private float facing = 1f;
    private float aimAngle;
    private float travelledDistance;

    private Vector3 throwDirection;
    private Vector3 originalCoinScale;

    public bool IsDeposited =>
        coinState == CoinState.Deposited;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        playerRb = GetComponent<Rigidbody>();

        if (player == null || playerRb == null ||
            coin == null || backPoint == null ||
            handPoint == null)
        {
            Debug.LogError(
                "CoinThrow: faltan referencias.", this
            );

            enabled = false;
            return;
        }

        originalCoinScale = coin.localScale;

        coinScript = coin.GetComponent<Coin>();

        if (coinScript == null)
            coinScript = coin.gameObject.AddComponent<Coin>();

        foreach (Collider col in
                 coin.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        if (aimLine == null)
            aimLine = GetComponent<LineRenderer>();

        if (aimLine == null)
            aimLine = gameObject.AddComponent<LineRenderer>();

        aimLine.positionCount = 2;
        aimLine.useWorldSpace = true;
        aimLine.startWidth = lineWidth;
        aimLine.endWidth = lineWidth;
        aimLine.startColor = Color.yellow;
        aimLine.endColor = Color.yellow;
        aimLine.enabled = false;

        PutCoinOnBack();
    }

    // ========================================
    // SELECCION DE HERRAMIENTA
    // ========================================

    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (!selected && coinState == CoinState.Aiming)
            CancelAiming();

        UpdateCoinVisibility();
    }

    void UpdateCoinVisibility()
    {
        if (coin == null)
            return;

        bool visible =
            isSelected || coinState != CoinState.Back;

        coin.gameObject.SetActive(visible);
    }

    // ========================================
    // INPUT
    // ========================================

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard == null)
            return;

        // Diagnosticar cualquier pulsacion de Espacio.
        if (debugCoin &&
            keyboard.spaceKey.wasPressedThisFrame)
        {
            Debug.Log(
                "COIN - Espacio detectado. " +
                "Seleccionada: " + isSelected +
                " | Estado moneda: " + coinState +
                " | Player activo: " + player.enabled +
                " | Estado player: " + player.state
            );
        }

        switch (coinState)
        {
            case CoinState.Back:

                if (!isSelected)
                    return;

                UpdateFacing(keyboard);

                // Sin restricciones por Climbing,
                // Mantling o la superficie actual.
                if (keyboard.spaceKey.wasPressedThisFrame)
                    StartAiming();

                break;

            case CoinState.Aiming:

                UpdateAiming(mouse);

                if (keyboard.spaceKey.wasReleasedThisFrame)
                    ThrowCoin();

                break;

            case CoinState.Flying:

                MoveCoin();
                break;

            case CoinState.Rolling:

                RollCoin();
                break;

            case CoinState.Deposited:

                if (isSelected &&
                    keyboard.spaceKey.wasPressedThisFrame)
                {
                    StartReturn();
                }

                break;

            case CoinState.Returning:

                ReturnCoin();
                break;
        }
    }

    void UpdateFacing(Keyboard keyboard)
    {
        if (keyboard.aKey.isPressed &&
            !keyboard.dKey.isPressed)
        {
            facing = -1f;
        }
        else if (keyboard.dKey.isPressed &&
                 !keyboard.aKey.isPressed)
        {
            facing = 1f;
        }
    }

    // ========================================
    // APUNTADO
    // ========================================

    // El control del apuntado pasa al ratón
    // Se tiene que ver la linea de apuntado y el jugador se bloquea


    void StartAiming()
    {
        coinState = CoinState.Aiming;
        aimAngle = 0f;

        // Detener temporalmente al jugador.
        player.enabled = false;
        playerLocked = true;

        // Mantener la gravedad si estaba en
        // una transicion de escalada.
        if (player.state != State.Normal)
            playerRb.useGravity = true;

        playerRb.linearVelocity = new Vector3(
            0f,
            playerRb.linearVelocity.y,
            0f
        );

        coin.SetParent(handPoint, false);
        coin.localPosition = Vector3.zero;
        coin.localRotation = Quaternion.identity;
        coin.localScale = originalCoinScale;

        UpdateCoinVisibility();

        aimLine.enabled = true;
        DrawAimLine();

        if (debugCoin)
            Debug.Log("COIN - Apuntado iniciado.");
    }

    void UpdateAiming(Mouse mouse)
    {
        float verticalInput = 0f;

        if (mouse != null)
            verticalInput = mouse.delta.y.ReadValue();

        aimAngle +=
            verticalInput * aimSpeed * Time.deltaTime;

        aimAngle = Mathf.Clamp(
            aimAngle,
            minAngle,
            maxAngle
        );

        DrawAimLine();
    }

    Vector3 GetAimDirection()
    {
        float radians = aimAngle * Mathf.Deg2Rad;

        return new Vector3(
            0f,
            Mathf.Sin(radians),
            facing * Mathf.Cos(radians)
        ).normalized;
    }

    void DrawAimLine()
    {
        Vector3 origin = handPoint.position;
        Vector3 direction = GetAimDirection();

        Vector3 end =
            origin + direction * aimLineDistance;

        // if (FindImpact(
        //     origin,
        //     direction,
        //     maxDistance,
        //     out RaycastHit hit))
        // {
        //     end = origin + direction * hit.distance;
        // }

        aimLine.SetPosition(0, origin);
        aimLine.SetPosition(1, end);
    }

    // ========================================
    // LANZAMIENTO
    // ========================================

    void ThrowCoin()
    {
        aimLine.enabled = false;

        ReleasePlayer();

        if(aimAngle < 20f)
        {
            coinState = CoinState.Rolling;
        } else if(aimAngle >= 20f)
        {
            coinState = CoinState.Flying;
        }

        throwDirection = GetAimDirection();
        travelledDistance = 0f;

        coin.SetParent(null, true);
        coin.position = handPoint.position;

        if (coinState == CoinState.Rolling)
            coinScript.SnapToGround(coinRadius, transform, playerRb);

        UpdateCoinVisibility();

        if (debugCoin)
            Debug.Log("COIN - Lanzamiento iniciado.");
    }

    void MoveCoin()
    {
        float remaining =
            maxDistance - travelledDistance;

        if (remaining <= 0f)
        {
            StartReturn();
            return;
        }

        float distance = Mathf.Min(
            throwSpeed * Time.deltaTime,
            remaining
        );

        Vector3 origin = coin.position;

        if (FindImpact(
            origin,
            throwDirection,
            distance,
            out RaycastHit hit))
        {
            coin.position =
                origin + throwDirection * hit.distance;

            if (debugCoin)
            {
                Debug.Log(
                    "COIN - Impacto con: " +
                    hit.collider.name +
                    " | Distancia: " +
                    hit.distance.ToString("F3")
                );
            }

            HandleImpact(hit);
            return;
        }

        coin.position += throwDirection * distance;

        travelledDistance += distance;

        if (travelledDistance >= maxDistance)
        {
            if (debugCoin)
                Debug.Log("COIN - Distancia maxima.");

            StartReturn();
        }
    }

    void RollCoin()
    {
        float remaining =
            maxDistance - travelledDistance;

        if (remaining <= 0f)
        {
            StartReturn();
            return;
        }

        float distance = Mathf.Min(
            throwSpeed * Time.deltaTime,
            remaining
        );

        Vector3 origin = coin.position;

        // Movimiento solo en el plano horizontal.
        Vector3 rollDirection = new Vector3(
            throwDirection.x,
            0f,
            throwDirection.z
        ).normalized;

        if (FindImpact(
            origin,
            rollDirection,
            distance,
            out RaycastHit hit))
        {
            coin.position =
                origin + rollDirection * hit.distance;

            if (debugCoin)
            {
                Debug.Log(
                    "COIN - Impacto (rodando) con: " +
                    hit.collider.name +
                    " | Distancia: " +
                    hit.distance.ToString("F3")
                );
            }

            HandleImpact(hit);
            return;
        }

        coin.position += rollDirection * distance;

        travelledDistance += distance;

        if (travelledDistance >= maxDistance)
        {
            if (debugCoin)
                Debug.Log("COIN - Distancia maxima (rodando).");

            StartReturn();
        }
    }

    // ========================================
    // DETECCION DE COLISIONES
    // ========================================

    bool FindImpact(
        Vector3 origin,
        Vector3 direction,
        float distance,
        out RaycastHit result)
    {
        result = default;

        RaycastHit[] hits = Physics.SphereCastAll(
            origin,
            Mathf.Max(0.001f, coinRadius),
            direction,
            distance,
            hitLayers,
            QueryTriggerInteraction.Collide
        );

        Array.Sort(
            hits,
            (a, b) =>
                a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (col == null)
                continue;

            // Ignorar los Colliders del jugador.
            if (col.transform.IsChildOf(transform))
                continue;

            if (col.attachedRigidbody == playerRb)
                continue;

            // Ignorar la moneda.
            if (col.transform == coin ||
                col.transform.IsChildOf(coin))
                continue;

            // Ignorar el suelo sobre el que ya esta
            // apoyada (rodando), no es un obstaculo.
            if (col == coinScript.GroundCollider &&
                coinState == CoinState.Rolling)
                continue;

            if (col.isTrigger)
            {
                PressureButton button =
                    col.GetComponentInParent<PressureButton>();

                bool isButtonTrigger =
                    button != null &&
                    col == button.ActivationCollider;

                Movable_Book book =
                    col.GetComponentInParent<Movable_Book>();

                bool isBookTrigger =
                    book != null &&
                    !book.IsToppled &&
                    col == book.TopTriggerCollider;

                if (!isButtonTrigger &&
                    !isBookTrigger)
                    continue;
            }
            else
            {
                // CORRECCION:
                // Ignorar solapamientos iniciales
                // con colliders solidos.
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

    void HandleImpact(RaycastHit hit)
    {
        Collider col = hit.collider;

        // BOTON
        PressureButton button =
            col.GetComponentInParent<PressureButton>();

        if (button != null &&
            col == button.ActivationCollider)
        {
            if (button.TryDepositCoin(this))
            {
                depositedButton = button;
                coinState = CoinState.Deposited;

                coin.SetParent(null, true);
                UpdateCoinVisibility();

                if (debugCoin)
                    Debug.Log("COIN - Depositada.");

                return;
            }
        }

        // LIBRO MOVIBLE
        Movable_Book book =
            col.GetComponentInParent<Movable_Book>();

        if (book != null &&
            col == book.TopTriggerCollider)
        {
            book.BeginFall(facing);
        }

        StartReturn();
    }

    // ========================================
    // REGRESO
    // ========================================

    void StartReturn()
    {
        if (depositedButton != null)
        {
            depositedButton.ReleaseCoin(this);
            depositedButton = null;
        }

        coinState = CoinState.Returning;
        UpdateCoinVisibility();
    }

    void ReturnCoin()
    {
        coin.position = Vector3.MoveTowards(
            coin.position,
            backPoint.position,
            returnSpeed * Time.deltaTime
        );

        if (Vector3.Distance(
            coin.position,
            backPoint.position
        ) <= 0.02f)
        {
            PutCoinOnBack();
        }
    }

    void PutCoinOnBack()
    {
        if (coin == null || backPoint == null)
            return;

        coin.SetParent(backPoint, false);

        coin.localPosition = Vector3.zero;
        coin.localRotation = Quaternion.identity;
        coin.localScale = originalCoinScale;

        coinState = CoinState.Back;

        UpdateCoinVisibility();
    }

    void CancelAiming()
    {
        if (aimLine != null)
            aimLine.enabled = false;

        ReleasePlayer();
        PutCoinOnBack();
    }

    void ReleasePlayer()
    {
        if (!playerLocked)
            return;

        if (player != null)
            player.enabled = true;

        playerLocked = false;
    }

    void OnDisable()
    {
        ReleasePlayer();

        if (depositedButton != null)
        {
            depositedButton.ReleaseCoin(this);
            depositedButton = null;
        }

        if (aimLine != null)
            aimLine.enabled = false;

        if (coin != null && backPoint != null)
            PutCoinOnBack();
    }
}
