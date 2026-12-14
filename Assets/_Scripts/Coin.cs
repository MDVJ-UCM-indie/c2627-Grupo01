using System;
using UnityEngine;

public class Coin : MonoBehaviour
{
    [Header("Suelo")]
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float groundCheckDistance = 2f;
    [SerializeField] private bool debugCoin = true;

    public Collider GroundCollider { get; private set; }

    // ========================================
    // SUELO
    // ========================================

    public bool SnapToGround(
        float coinRadius,
        Transform ignoreRoot,
        Rigidbody ignoreBody)
    {
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        float maxDistance = groundCheckDistance + 0.1f;

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            maxDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );

        Array.Sort(
            hits,
            (a, b) => a.distance.CompareTo(b.distance)
        );

        foreach (RaycastHit hit in hits)
        {
            Collider col = hit.collider;

            if (ignoreRoot != null &&
                col.transform.IsChildOf(ignoreRoot))
                continue;

            if (ignoreBody != null &&
                col.attachedRigidbody == ignoreBody)
                continue;

            ApplyGroundHit(hit, coinRadius);
            return true;
        }

        if (debugCoin)
        {
            Debug.Log(
                "COIN - No se encontro suelo al " +
                "iniciar el rodado."
            );
        }

        return false;
    }

    void ApplyGroundHit(RaycastHit hit, float coinRadius)
    {
        transform.position = new Vector3(
            transform.position.x,
            hit.point.y + coinRadius,
            transform.position.z
        );

        GroundCollider = hit.collider;

        if (debugCoin)
        {
            Debug.Log(
                "COIN - Suelo encontrado en: " +
                hit.collider.name +
                " | Altura: " +
                hit.point.y.ToString("F3")
            );
        }
    }
}
