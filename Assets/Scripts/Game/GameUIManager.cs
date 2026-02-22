using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUIManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Slider expSlider;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI timeText;

    private void Start()
    {
        if (LevelManager.Instance != null)
        {
            // Subscribe to events
            LevelManager.Instance.OnExpChanged.AddListener(UpdateExpBar);
            LevelManager.Instance.OnLevelUp.AddListener(UpdateLevel);

            // Initialize display
            UpdateLevel(LevelManager.Instance.CurrentLevel);
            UpdateExpBar(LevelManager.Instance.CurrentExp, 100); // Initial maxExp
        }
        
        if (ScoreManager.Instance != null)
        {
            // Subscribe to score and time events
            ScoreManager.Instance.OnScoreChanged.AddListener(UpdateScore);
            ScoreManager.Instance.OnTimeChanged.AddListener(UpdateTime);
            
            // Initialize displays
            UpdateScore(ScoreManager.Instance.CurrentScore);
            UpdateTime(ScoreManager.Instance.SurvivalTime);
        }
    }

    private void UpdateExpBar(int currentExp, int maxExp)
    {
        if (expSlider != null)
        {
            expSlider.value = (float)currentExp / maxExp;
        }
    }

    private void UpdateLevel(int level)
    {
        if (levelText != null)
        {
            levelText.text = $"Level: {level}";
        }
    }

    private void UpdateScore(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score: {score:N0}";
        }
    }

    private void UpdateTime(float time)
    {
        if (timeText != null)
        {
            int minutes = Mathf.FloorToInt(time / 60f);
            int seconds = Mathf.FloorToInt(time % 60f);
            timeText.text = $"{minutes:00}:{seconds:00}";
        }
    }

    private void OnDestroy()
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.OnExpChanged.RemoveListener(UpdateExpBar);
            LevelManager.Instance.OnLevelUp.RemoveListener(UpdateLevel);
        }
        
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.OnScoreChanged.RemoveListener(UpdateScore);
            ScoreManager.Instance.OnTimeChanged.RemoveListener(UpdateTime);
        }
    }
}
