using UnityEngine;

public class Lazo : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        var playerController = other.GetComponentInParent<PlayerController>();
        if (playerController == null) return;

        playerController.lazo = true;
        Debug.Log("Lazo: player detectado");
        Destroy(gameObject);
    }
}
