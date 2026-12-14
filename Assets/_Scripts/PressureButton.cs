
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PressureButton : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject door;
    [SerializeField] private Collider activationTrigger;

    [Header("Deteccion")]
    [SerializeField] private LayerMask pullableLayers;

    public bool IsPressed { get; private set; }
    public Collider ActivationCollider => activationTrigger;

    private readonly HashSet<Collider> occupants =
        new HashSet<Collider>();

    private CoinThrow depositedCoin;

    void Awake()
    {
        if (activationTrigger == null)
            activationTrigger = GetComponent<Collider>();

        if (activationTrigger == null)
        {
            Debug.LogError(
                "El boton necesita un Collider.",
                this
            );

            enabled = false;
            return;
        }

        activationTrigger.isTrigger = true;

        if (pullableLayers.value == 0)
            pullableLayers = LayerMask.GetMask("Pullable");
    }

    void Start()
    {
        RefreshButton();
    }

    void OnTriggerEnter(Collider other)
    {
        RegisterOccupant(other);
    }

    void OnTriggerStay(Collider other)
    {
        RegisterOccupant(other);
    }

    void OnTriggerExit(Collider other)
    {
        if (occupants.Remove(other))
            RefreshButton();
    }

    void RegisterOccupant(Collider other)
    {
        if (other == null || other.isTrigger)
            return;

        if (!IsValidOccupant(other))
            return;

        if (occupants.Add(other))
            RefreshButton();
    }

    bool IsValidOccupant(Collider other)
    {
        // Perez puede presionar el boton.
        PlayerController player =
            other.GetComponentInParent<PlayerController>();

        if (player != null)
            return true;

        // Tambien las cajas Pullable.
        Rigidbody body = other.attachedRigidbody;

        bool colliderPullable =
            IsInMask(other.gameObject.layer);

        bool bodyPullable =
            body != null &&
            IsInMask(body.gameObject.layer);

        return colliderPullable || bodyPullable;
    }

    bool IsInMask(int layer)
    {
        return
            (pullableLayers.value & (1 << layer)) != 0;
    }

    // ========================================
    // MONEDA DEPOSITADA
    // ========================================

    public bool TryDepositCoin(CoinThrow coin)
    {
        if (coin == null)
            return false;

        // No permitir dos monedas diferentes
        // en el mismo boton.
        if (depositedCoin != null &&
            depositedCoin != coin)
        {
            return false;
        }

        depositedCoin = coin;

        RefreshButton();

        return true;
    }

    public void ReleaseCoin(CoinThrow coin)
    {
        if (depositedCoin != coin)
            return;

        depositedCoin = null;

        RefreshButton();
    }

    // ========================================
    // ESTADO DEL BOTON Y PUERTA
    // ========================================

    void RefreshButton()
    {
        IsPressed =
            occupants.Count > 0 ||
            depositedCoin != null;

        // Sin presion: puerta activa.
        // Con presion: puerta desactivada.
        if (door != null)
            door.SetActive(!IsPressed);
    }

    void FixedUpdate()
    {
        // Limpiar Colliders destruidos o
        // desactivados sin evento de salida.
        bool changed = occupants.RemoveWhere(
            col => col == null ||
                   !col.enabled ||
                   !col.gameObject.activeInHierarchy
        ) > 0;

        if (changed)
            RefreshButton();
    }
}
