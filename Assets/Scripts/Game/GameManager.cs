using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Game State")]
    [SerializeField] private GameObject resultPanel;

    private bool bossSpawned = false;
    private bool gameCleared = false;

    public static GameManager Instance { get; private set; }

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

    private void Start()
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
    }

    public void SetBossSpawned(bool spawned)
    {
        bossSpawned = spawned;
    }

    public bool IsBossSpawned()
    {
        return bossSpawned;
    }

    public void OnBossDefeated()
    {
        if (gameCleared) return;

        gameCleared = true;
        Debug.Log("GAME CLEAR!");

        // Show result screen
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
        }

        // Pause game
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        // Resume time
        Time.timeScale = 1f;

        // Reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
