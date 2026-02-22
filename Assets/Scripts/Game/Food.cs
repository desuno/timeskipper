using UnityEngine;

public class Food : MonoBehaviour
{
    // Tag or Type identification can be done here if needed.
    // For now, just existing is enough.
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // Add score for food collection
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.AddFoodScore();
            }
            
            Destroy(gameObject);
        }
    }
}
