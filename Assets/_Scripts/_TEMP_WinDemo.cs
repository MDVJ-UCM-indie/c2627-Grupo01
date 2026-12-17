using UnityEngine;
using UnityEngine.SceneManagement;

public class _TEMP_WinDemo : MonoBehaviour
{
    [SerializeField] string win_demo_scene = "";
    private void OnTriggerEnter(Collider other) {
        if (other.GetComponent<PlayerController>() != null) {
            SceneManager.LoadScene(win_demo_scene);
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
