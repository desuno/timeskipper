using UnityEngine;
using UnityEngine.Events;

public class ScoreManager : MonoBehaviour
{
    [Header("Score Settings")]
    [SerializeField] private int survivalScorePerSecond = 10;
    [SerializeField] private int expScoreMultiplier = 10;
    [SerializeField] private int foodScore = 100;

    private int currentScore = 0;
    private float survivalTime = 0f;
    private float lastSurvivalScoreTime = 0f;

    public static ScoreManager Instance { get; private set; }

    public UnityEvent<int> OnScoreChanged = new UnityEvent<int>();
    public UnityEvent<float> OnTimeChanged = new UnityEvent<float>();

    public int CurrentScore => currentScore;
    public float SurvivalTime => survivalTime;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        // Track survival time
        survivalTime += Time.deltaTime;
        OnTimeChanged?.Invoke(survivalTime);

        // Add survival score every second
        if (survivalTime - lastSurvivalScoreTime >= 1f)
        {
            AddScore(survivalScorePerSecond);
            lastSurvivalScoreTime = survivalTime;
        }
    }

    public void AddScore(int amount)
    {
        currentScore += amount;
        OnScoreChanged?.Invoke(currentScore);
        Debug.Log($"Score: {currentScore} (+{amount})");
    }

    public void AddExpScore(int exp)
    {
        int score = exp * expScoreMultiplier;
        AddScore(score);
    }

    public void AddFoodScore()
    {
        AddScore(foodScore);
    }

    public void ResetScore()
    {
        currentScore = 0;
        survivalTime = 0f;
        lastSurvivalScoreTime = 0f;
        OnScoreChanged?.Invoke(currentScore);
    }
}
