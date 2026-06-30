using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("Coin UI")]
    public TextMeshProUGUI coinText;
    public Image coinIcon;

    [Header("Checkpoint UI")]
    public TextMeshProUGUI checkpointText;
    public Image checkpointIcon;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        UpdateCoin(GameManager.Instance.coinCount);
        UpdateCheckpoint(GameManager.Instance.checkpointCount);
    }

    public void UpdateCoin(int value)
    {
        coinText.text = "x " + value;
        coinIcon.transform.localScale = Vector3.one * 1.3f;
        Invoke(nameof(ResetCoinScale), 0.1f);
    }

    public void UpdateCheckpoint(int count)
    {
        checkpointText.text = "x " + count;

        if (count > 0)
            checkpointIcon.color = Color.white;
        else
            checkpointIcon.color = Color.gray;
    }
    void ResetCoinScale()
    {
        coinIcon.transform.localScale = Vector3.one;
    }
}