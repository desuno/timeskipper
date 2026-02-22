using UnityEngine;
using UnityEngine.Events;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Level Settings")]
    [SerializeField] private int maxExp = 30;
    
    public int CurrentLevel { get; private set; } = 1;
    public int CurrentExp { get; private set; } = 0;
    public int TotalExp { get; private set; } = 0; // Cumulative EXP

    // Event for UI or other systems to listen to
    public UnityEvent<int> OnLevelUp;
    public UnityEvent<int, int> OnExpChanged; // current, max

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

    public void AddExp(int amount)
    {
        CurrentExp += amount;
        TotalExp += amount;
        
        // Add score for EXP gained
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddExpScore(amount);
        }
        
        // Check for Level Up (can level up multiple times if enough EXP)
        while (CurrentExp >= maxExp)
        {
            LevelUp();
        }

        OnExpChanged?.Invoke(CurrentExp, maxExp);
        Debug.Log($"EXP: {CurrentExp}/{maxExp} (Total: {TotalExp})");
    }

    private void LevelUp()
    {
        CurrentExp -= maxExp; // Carry over excess EXP
        CurrentLevel++;
        
        // Increase required EXP for next level
        maxExp += 20; // Linear increase of 20 per level

        Debug.Log($"<color=yellow>LEVEL UP! Level: {CurrentLevel}</color>");
        Debug.Log($"Next level requires: {maxExp} EXP");
        
        OnLevelUp?.Invoke(CurrentLevel);
        
        // Update UI with new maxExp after level up
        OnExpChanged?.Invoke(CurrentExp, maxExp);
    }
}
