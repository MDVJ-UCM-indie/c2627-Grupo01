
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
    [SerializeField] private float minAngle = -90f;
    [SerializeField] private float maxAngle = 75f;
    [SerializeField] private float aimLineDistance = 1f;
    [SerializeField] private float lineWidth = 0.035f;

    [Header("Lanzamiento")]
    [SerializeField] private float parableAngle = 20f;
    [SerializeField] private float verticalBoostMinAngle = 80f;

    [Header("Recogida")]
    [SerializeField] private float pickupDistance = .15f;

    [Header("Depuracion")]
    [SerializeField] private bool debugCoin = true;

    private enum ToolState
    {
        Back,
        Aiming,
        Away
    }

    private ToolState toolState = ToolState.Back;

    private PlayerController player;
    private Rigidbody playerRb;
    private Collider playerCollider;
    private Coin coinScript;

    private bool isSelected = true;
    private bool playerLocked;

    private float facing = 1f;
    private float aimAngle;
    private float baseFacing;

    private Vector3 originalCoinScale;

    public bool IsDeposited => coinScript != null && coinScript.CurrentState == Coin.State.Deposited;
    public bool HasCoin => toolState != ToolState.Away;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        playerRb = GetComponent<Rigidbody>();
        playerCollider = GetComponentInChildren<Collider>();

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

        coinScript.Init(transform, playerRb);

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

        if (!selected && toolState == ToolState.Aiming)
            CancelAiming();

        UpdateCoinVisibility();
    }

    void UpdateCoinVisibility()
    {
        if (coin == null)
            return;

        bool visible =
            isSelected || toolState != ToolState.Back;

        coin.gameObject.SetActive(visible);
    }

    // ========================================
    // INPUT
    // ========================================

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard == null || mouse == null)
            return;

        // Diagnosticar cualquier pulsacion del click izquierdo.
        if (debugCoin &&
            mouse.leftButton.wasPressedThisFrame)
        {
            Debug.Log(
                "COIN - Click izquierdo detectado. " +
                "Seleccionada: " + isSelected +
                " | Estado herramienta: " + toolState +
                " | Player activo: " + player.enabled +
                " | Estado player: " + player.state
            );
        }

        //  Disallow coin usage while climbing or mantling
        if (player.state != State.Normal)
            return;

        switch (toolState)
        {
            case ToolState.Back:

                if (!isSelected)
                    return;

                UpdateFacing(keyboard);

                // Sin restricciones por Climbing,
                // Mantling o la superficie actual.
                if (mouse.rightButton.wasPressedThisFrame)
                    StartAiming();
                else if (keyboard.spaceKey.wasPressedThisFrame)
                    PlaceCoin();

                break;

            case ToolState.Aiming:

                UpdateAiming(mouse);

                if (mouse.rightButton.wasReleasedThisFrame)
                    CancelAiming();
                else if (mouse.leftButton.wasPressedThisFrame)
                    ThrowCoin();

                break;

            case ToolState.Away:

                if (keyboard.rKey.wasPressedThisFrame)
                    RecallCoin();
                else
                    TryPickUp(keyboard);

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
        toolState = ToolState.Aiming;
        aimAngle = 0f;
        baseFacing = facing;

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
        Camera cam = Camera.main;

        if (cam == null || mouse == null)
        {
            DrawAimLine();
            return;
        }

        // Rayo del raton sobre el plano vertical que pasa
        // por la mano (el movimiento del jugador esta fijo en X).
        Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
        Plane aimPlane = new Plane(Vector3.right, handPoint.position);

        if (aimPlane.Raycast(ray, out float distance))
        {
            Vector3 toMouse = ray.GetPoint(distance) - handPoint.position;
            toMouse.x = 0f;

            if (toMouse.sqrMagnitude > 0.0001f)
            {
                baseFacing = toMouse.z >= 0f ? 1f : -1f;

                float elevation = Mathf.Atan2(
                    toMouse.y,
                    Mathf.Abs(toMouse.z)
                ) * Mathf.Rad2Deg;

                aimAngle = Mathf.Clamp(elevation, minAngle, maxAngle);

                if (facing != baseFacing)
                {
                    facing = baseFacing;
                    player.UpdateVisualRotation(facing);
                }
            }
        }

        DrawAimLine();
    }

    Vector3 GetAimDirection()
    {
        float radians = aimAngle * Mathf.Deg2Rad;

        return new Vector3(
            0f,
            Mathf.Sin(radians),
            baseFacing * Mathf.Cos(radians)
        ).normalized;
    }

    void DrawAimLine()
    {
        Vector3 origin = handPoint.position;
        Vector3 direction = GetAimDirection();

        Vector3 end =
            origin + direction * aimLineDistance;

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

        toolState = ToolState.Away;

        Vector3 direction = GetAimDirection();
        bool isParable = aimAngle > parableAngle;

        coin.SetParent(null, true);
        coin.position = handPoint.position;

        coinScript.Launch(direction, facing, isParable, aimAngle, verticalBoostMinAngle);

        UpdateCoinVisibility();

        if (debugCoin)
            Debug.Log("COIN - Lanzamiento iniciado.");
    }

    // ========================================
    // POSADO
    // ========================================

    void PlaceCoin()
    {
        Vector3 feetPosition = new Vector3(
            transform.position.x,
            playerCollider.bounds.min.y,
            transform.position.z
        );

        coin.SetParent(null, true);

        coinScript.PlaceOnGround(feetPosition);

        toolState = ToolState.Away;

        UpdateCoinVisibility();

        if (debugCoin)
            Debug.Log("COIN - Moneda posada delante del jugador.");
    }

    // ========================================
    // RECOGIDA
    // ========================================

    void TryPickUp(Keyboard keyboard)
    {
        if (!isSelected)
            return;

        if (!keyboard.spaceKey.wasPressedThisFrame)
            return;

        if (!coinScript.TryPickUp(transform.position, playerCollider, pickupDistance))
            return;

        PutCoinOnBack();
    }

    void RecallCoin()
    {
        if (!isSelected)
            return;

        coinScript.Recall();
        coin.SetParent(null, true);

        PutCoinOnBack();

        if (debugCoin)
            Debug.Log("COIN - Moneda recuperada con R.");
    }

    void PutCoinOnBack()
    {
        if (coin == null || backPoint == null)
            return;

        coin.SetParent(backPoint, false);

        coin.localPosition = Vector3.zero;
        coin.localRotation = Quaternion.identity;
        coin.localScale = originalCoinScale;

        toolState = ToolState.Back;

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

        if (coinScript != null)
            coinScript.ForceRelease();

        if (aimLine != null)
            aimLine.enabled = false;

        if (coin != null && backPoint != null)
            PutCoinOnBack();
    }
}
