
using UnityEngine;
using UnityEngine.InputSystem;

public class ToolSwitcher : MonoBehaviour
{
    [Header("Scripts")]
    [SerializeField] private PlayerController player;
    [SerializeField] private CoinThrow coinThrow;
    [SerializeField] private WoolRope woolRope;

    [Header("Objeto visual")]
    [SerializeField] private GameObject woolVisual;

    public bool UsingWool { get; private set; }

    void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();

        if (coinThrow == null)
            coinThrow = GetComponent<CoinThrow>();

        if (woolRope == null)
            woolRope = GetComponent<WoolRope>();
    }

    void Start()
    {
        if (player == null ||
            coinThrow == null ||
            woolRope == null ||
            woolVisual == null)
        {
            Debug.LogError(
                "Faltan referencias en ToolSwitcher.",
                this
            );

            enabled = false;
            return;
        }

        // CoinThrow debe seguir activo siempre,
        // incluso al utilizar Wool.
        coinThrow.enabled = true;

        // Comenzar con la moneda.
        SelectTool(false);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        // No se puede equipar Wool
        // antes de obtener el lazo.
        if (!player.lazo)
            return;

        if (keyboard.leftShiftKey.wasPressedThisFrame)
        {
            SelectTool(!UsingWool);
        }
    }

    void SelectTool(bool selectWool)
    {
        if (selectWool && !player.lazo)
            return;

        UsingWool = selectWool;

        if (selectWool)
        {
            // Desequipar Coin sin desactivar
            // su script ni recuperar la moneda.
            coinThrow.SetSelected(false);

            woolVisual.SetActive(true);
            woolRope.enabled = true;
        }
        else
        {
            // Desconectar Wool si estaba enlazado.
            woolRope.enabled = false;
            woolVisual.SetActive(false);

            // Volver a equipar Coin.
            coinThrow.SetSelected(true);
        }
    }
}
