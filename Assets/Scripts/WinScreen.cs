using UnityEngine;
using UnityEngine.SceneManagement;

// Final "You Win" scene: press R (or Space) to start again from level 1.
public class WinScreen : MonoBehaviour
{
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space))
            SceneManager.LoadScene(0);
    }
}
