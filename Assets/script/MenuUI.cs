using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button restartButton;
    public Button exitButton;

    void Start()
    {
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);

        if (exitButton != null)
            exitButton.onClick.AddListener(ExitGame);
    }

    public void RestartGame()
    {
        Debug.Log("Restart Game");

        if (GameManager.Instance != null)
        {
            GameManager.Instance.coinCount = 0;
            GameManager.Instance.checkpointCount = 0;
            GameManager.Instance.hasCheckpoint = false;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ExitGame()
    {
        Debug.Log("Exit Game");
        Application.Quit();
    }
}