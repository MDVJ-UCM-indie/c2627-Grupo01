using UnityEngine;

public class Lazo : MonoBehaviour
{
    public bool lazo;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            lazo = true;
            Debug.Log("Lazo: player detectado");
            gameObject.SetActive(false);
        }
    }
}
