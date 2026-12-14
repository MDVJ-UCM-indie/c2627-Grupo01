
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class WoolRope : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform woolVisual;
    [SerializeField] private Transform backPoint;
    [SerializeField] private Transform handPoint;
    [SerializeField] private Transform ropeOrigin;
    [SerializeField] private LineRenderer woolLine;

    [Header("Apuntado")]
    [SerializeField] private float aimSpeed = 90f;
    [SerializeField] private float minAngle = -70f;
    [SerializeField] private float maxAngle = 75f;
    [SerializeField] private float maxDistance = 8f;

    [Header("Disparo")]
    [SerializeField] private float shootSpeed = 18f;
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private LayerMask pullableLayers;

    [Header("Cuerda")]
    [SerializeField] private float jointProjectionDistance = 0.02f;
    [SerializeField] private int solverIterations = 16;
    [SerializeField] private float playerMassScale = 0.1f;

    [Header("Visual")]
    [SerializeField] private float lineWidth = 0.035f;

    private enum RopeState
    {
        Ready,
        Aiming,
        Shooting,
        Attached
    }

    private RopeState state = RopeState.Ready;

    private PlayerController player;
    private Rigidbody playerRb;

    private Rigidbody targetRb;
    private ConfigurableJoint ropeJoint;

    private Vector3 targetLocalAnchor;
    private float ropeLength;

    private float facing = 1f;
    private float aimAngle;

    private Vector3 shootDirection;
    private Vector3 shootHead;
    private float travelledDistance;

    private Vector3 originalWoolScale;
    private bool playerLocked;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        playerRb = GetComponent<Rigidbody>();

        if (player == null || playerRb == null ||
            woolVisual == null || backPoint == null ||
            handPoint == null || ropeOrigin == null ||
            woolLine == null)
        {
            Debug.LogError(
                "Faltan referencias en WoolRope.", this
            );

            enabled = false;
            return;
        }

        originalWoolScale = woolVisual.localScale;

        foreach (Collider col in
                 woolVisual.GetComponentsInChildren<Collider>())
        {
            col.enabled = false;
        }

        woolLine.positionCount = 2;
        woolLine.useWorldSpace = true;
        woolLine.startWidth = lineWidth;
        woolLine.endWidth = lineWidth;
        woolLine.startColor = Color.white;
        woolLine.endColor = Color.white;
        woolLine.enabled = false;
    }

    void OnEnable()
    {
        if (woolVisual == null || backPoint == null)
            return;

        state = RopeState.Ready;
        targetRb = null;
        ropeJoint = null;

        PutWoolOnBack();

        if (woolLine != null)
            woolLine.enabled = false;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        switch (state)
        {
            case RopeState.Ready:

                UpdateFacing(keyboard);

                if (keyboard.spaceKey.wasPressedThisFrame &&
                    player.enabled &&
                    player.state != State.Climbing)
                {
                    StartAiming();
                }

                break;

            case RopeState.Aiming:

                UpdateAiming(keyboard);

                if (keyboard.spaceKey.wasReleasedThisFrame)
                    Shoot();

                break;

            case RopeState.Shooting:

                UpdateShot();
                break;

            case RopeState.Attached:

                DrawAttachedLine();

                if (keyboard.spaceKey.wasPressedThisFrame)
                    BreakRope();

                break;
        }
    }

    // ========================================
    // DIRECCION
    // ========================================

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

    void StartAiming()
    {
        state = RopeState.Aiming;
        aimAngle = 0f;

        if (player.state == State.Mantling)
        {
            player.state = State.Normal;
            playerRb.useGravity = true;
        }

        player.enabled = false;
        playerLocked = true;

        playerRb.linearVelocity = new Vector3(
            0f,
            playerRb.linearVelocity.y,
            0f
        );

        PutWoolInHand();

        woolLine.enabled = true;
        DrawAimLine();
    }

    void UpdateAiming(Keyboard keyboard)
    {
        float verticalInput = 0f;

        if (keyboard.wKey.isPressed)
            verticalInput += 1f;

        if (keyboard.sKey.isPressed)
            verticalInput -= 1f;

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
            origin + direction * maxDistance;

        if (FindHit(
            origin,
            direction,
            maxDistance,
            out RaycastHit hit))
        {
            end = origin + direction * hit.distance;
        }

        DrawLine(origin, end);
    }

    // ========================================
    // DISPARO
    // ========================================

    void Shoot()
    {
        ReleasePlayer();

        state = RopeState.Shooting;

        shootDirection = GetAimDirection();
        shootHead = handPoint.position;
        travelledDistance = 0f;

        DrawLine(ropeOrigin.position, shootHead);
    }

    void UpdateShot()
    {
        float remaining =
            maxDistance - travelledDistance;

        if (remaining <= 0f)
        {
            MissShot();
            return;
        }

        float step = Mathf.Min(
            shootSpeed * Time.deltaTime,
            remaining
        );

        Vector3 origin = shootHead;

        if (FindHit(
            origin,
            shootDirection,
            step,
            out RaycastHit hit))
        {
            shootHead =
                origin + shootDirection * hit.distance;

            DrawLine(ropeOrigin.position, shootHead);

            if (!TryAttach(hit))
                MissShot();

            return;
        }

        shootHead += shootDirection * step;
        travelledDistance += step;

        DrawLine(ropeOrigin.position, shootHead);

        if (travelledDistance >= maxDistance)
            MissShot();
    }

    // ========================================
    // DETECCION
    // ========================================

    bool FindHit(
        Vector3 origin,
        Vector3 direction,
        float distance,
        out RaycastHit result)
    {
        result = default;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            direction,
            distance,
            hitLayers,
            QueryTriggerInteraction.Ignore
        );

        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (col == null)
                continue;

            if (col.transform.IsChildOf(transform))
                continue;

            if (col.attachedRigidbody == playerRb)
                continue;

            result = hit;
            return true;
        }

        return false;
    }

    // ========================================
    // CREAR ENLACE
    // ========================================

    bool TryAttach(RaycastHit hit)
    {
        Collider col = hit.collider;

        if (col == null)
            return false;

        Rigidbody target = col.attachedRigidbody;

        bool isPullable =
            (pullableLayers.value &
            (1 << col.gameObject.layer)) != 0;

        if (target != null)
        {
            isPullable |=
                (pullableLayers.value &
                (1 << target.gameObject.layer)) != 0;
        }

        if (!isPullable)
            return false;

        if (target == null ||
            target.isKinematic ||
            target == playerRb)
        {
            return false;
        }

        targetRb = target;

        targetLocalAnchor =
            targetRb.transform.InverseTransformPoint(
                hit.point
            );

        // Guardamos la longitud inicial.
        ropeLength = Vector3.Distance(
            ropeOrigin.position,
            hit.point
        );

        CreateRopeJoint();

        state = RopeState.Attached;

        DrawAttachedLine();

        Debug.Log(
            "Wool: enlace creado. Longitud: " +
            ropeLength.ToString("F2")
        );

        return true;
    }

    // ========================================
    // CUERDA DE LONGITUD FIJA
    // ========================================

    void CreateRopeJoint()
    {
        ropeJoint =
            targetRb.gameObject.AddComponent<ConfigurableJoint>();

        ropeJoint.connectedBody = playerRb;

        // Configurar anclajes.
        ropeJoint.autoConfigureConnectedAnchor = false;

        ropeJoint.anchor = targetLocalAnchor;

        ropeJoint.connectedAnchor =
            playerRb.transform.InverseTransformPoint(
                ropeOrigin.position
            );

        // Limitar separacion.
        ropeJoint.xMotion =
            ConfigurableJointMotion.Locked;

        ropeJoint.yMotion =
            ConfigurableJointMotion.Limited;

        ropeJoint.zMotion =
            ConfigurableJointMotion.Limited;

        // Permitir rotaciones del objeto.
        ropeJoint.angularXMotion =
            ConfigurableJointMotion.Free;

        ropeJoint.angularYMotion =
            ConfigurableJointMotion.Free;

        ropeJoint.angularZMotion =
            ConfigurableJointMotion.Free;

        // Longitud maxima.
        SoftJointLimit limit = new SoftJointLimit();

        limit.limit = ropeLength;
        limit.bounciness = 0f;
        limit.contactDistance = 0.01f;

        ropeJoint.linearLimit = limit;

        // Sin resorte.
        SoftJointLimitSpring spring =
            new SoftJointLimitSpring();

        spring.spring = 0f;
        spring.damper = 0f;

        ropeJoint.linearLimitSpring = spring;

        // CORREGIDO PARA UNITY 6:
        ropeJoint.projectionMode =
            JointProjectionMode.PositionAndRotation;

        ropeJoint.projectionDistance =
            Mathf.Max(0.001f, jointProjectionDistance);

        // Conservar colisiones entre jugador y caja.
        ropeJoint.enableCollision = true;

        // Influencia de las masas.
        ropeJoint.massScale = 1f;

        ropeJoint.connectedMassScale =
            Mathf.Clamp(playerMassScale, 0.01f, 1f);

        // Mejorar precision del solver.
        int iterations = Mathf.Max(6, solverIterations);

        targetRb.solverIterations = Mathf.Max(
            targetRb.solverIterations,
            iterations
        );

        playerRb.solverIterations = Mathf.Max(
            playerRb.solverIterations,
            iterations
        );

        ropeJoint.breakForce = Mathf.Infinity;
        ropeJoint.breakTorque = Mathf.Infinity;
    }

    // ========================================
    // LINEA DEL ENLACE
    // ========================================

    void DrawAttachedLine()
    {
        if (targetRb == null || ropeJoint == null)
        {
            BreakRope();
            return;
        }

        Vector3 targetPoint =
            targetRb.transform.TransformPoint(
                targetLocalAnchor
            );

        DrawLine(
            ropeOrigin.position,
            targetPoint
        );
    }

    void DrawLine(Vector3 start, Vector3 end)
    {
        woolLine.enabled = true;

        woolLine.SetPosition(0, start);
        woolLine.SetPosition(1, end);
    }

    // ========================================
    // DISPARO FALLIDO
    // ========================================

    void MissShot()
    {
        woolLine.enabled = false;
        state = RopeState.Ready;

        PutWoolOnBack();
    }

    // ========================================
    // ROMPER ENLACE
    // ========================================

    void BreakRope()
    {
        RemoveJoint();
        StopTargetMovement();

        targetRb = null;
        ropeLength = 0f;

        if (woolLine != null)
            woolLine.enabled = false;

        state = RopeState.Ready;

        PutWoolOnBack();
    }

    void RemoveJoint()
    {
        if (ropeJoint != null)
        {
            Destroy(ropeJoint);
            ropeJoint = null;
        }
    }

    void StopTargetMovement()
    {
        if (targetRb == null || targetRb.isKinematic)
            return;

        Vector3 velocity = targetRb.linearVelocity;

        velocity.z = 0f;

        targetRb.linearVelocity = velocity;
    }

    // ========================================
    // OVILLO
    // ========================================

    void PutWoolInHand()
    {
        woolVisual.SetParent(handPoint, false);
        woolVisual.localPosition = Vector3.zero;
        woolVisual.localRotation = Quaternion.identity;
        woolVisual.localScale = originalWoolScale;
    }

    void PutWoolOnBack()
    {
        woolVisual.SetParent(backPoint, false);
        woolVisual.localPosition = Vector3.zero;
        woolVisual.localRotation = Quaternion.identity;
        woolVisual.localScale = originalWoolScale;
    }

    // ========================================
    // MOVIMIENTO DEL JUGADOR
    // ========================================

    void ReleasePlayer()
    {
        if (!playerLocked)
            return;

        if (player != null)
            player.enabled = true;

        playerLocked = false;
    }

    // ========================================
    // DESACTIVAR HERRAMIENTA
    // ========================================

    void OnDisable()
    {
        ReleasePlayer();

        RemoveJoint();
        StopTargetMovement();

        targetRb = null;
        ropeLength = 0f;
        state = RopeState.Ready;

        if (woolLine != null)
            woolLine.enabled = false;

        if (woolVisual != null && backPoint != null)
            PutWoolOnBack();
    }
}
