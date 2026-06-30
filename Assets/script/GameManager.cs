using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public Vector3 lastCheckpointPos;
    public int coinCount = 0;
    public bool hasCheckpoint = false;
    public int checkpointCount = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SetCheckpoint(Vector3 pos)
    {
        lastCheckpointPos = pos;
        hasCheckpoint = true;
        checkpointCount++;
        Debug.Log("Checkpoint updated: " + pos);

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateCheckpoint(checkpointCount);
    }

    public void AddCoin(int amount)
    {
        coinCount += amount;
        Debug.Log("Coin: " + coinCount);

        if (UIManager.Instance != null)
            UIManager.Instance.UpdateCoin(coinCount);
    }

    public bool UseCoin(int amount)
    {
        if (coinCount >= amount)
        {
            coinCount -= amount;
            return true;
        }
        return false;
    }

}