using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class UpgradeStatusUI : MonoBehaviour
{
    [Header("UI Settings")]
    [SerializeField] private GameObject statusTextPrefab; // TextMeshPro prefab for each upgrade
    [SerializeField] private Transform statusContainer; // Parent container for status texts
    [SerializeField] private float lineSpacing = 25f;

    private Dictionary<UpgradeType, int> upgradeLevels = new Dictionary<UpgradeType, int>();
    private Dictionary<UpgradeType, TextMeshProUGUI> statusTexts = new Dictionary<UpgradeType, TextMeshProUGUI>();

    public static UpgradeStatusUI Instance { get; private set; }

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

    public void AddUpgradeLevel(UpgradeType type)
    {
        // Increment level
        if (!upgradeLevels.ContainsKey(type))
        {
            upgradeLevels[type] = 1;
        }
        else
        {
            upgradeLevels[type]++;
        }

        // Update or create UI
        UpdateStatusDisplay(type);
    }

    public void DecreaseUpgradeLevel(UpgradeType type)
    {
        if (upgradeLevels.ContainsKey(type))
        {
            upgradeLevels[type]--;
            if (upgradeLevels[type] <= 0)
            {
                upgradeLevels.Remove(type);
                // Remove UI text
                if (statusTexts.ContainsKey(type))
                {
                    Destroy(statusTexts[type].gameObject);
                    statusTexts.Remove(type);
                    // Reposition remaining texts? For now, simple destroy is fine, 
                    // but ideally we should refresh layout. VerticalLayoutGroup would be better but manual pos is used.
                    RefreshLayout();
                }
            }
            else
            {
                UpdateStatusDisplay(type);
            }
        }
    }

    public UpgradeType GetRandomActiveUpgrade()
    {
        List<UpgradeType> activeTypes = new List<UpgradeType>(upgradeLevels.Keys);
        if (activeTypes.Count == 0) return (UpgradeType)(-1); // Invalid/None

        int index = Random.Range(0, activeTypes.Count);
        return activeTypes[index];
    }

    private void RefreshLayout()
    {
        int index = 0;
        foreach (var kvp in statusTexts)
        {
            RectTransform rectTransform = kvp.Value.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = new Vector2(0, -index * lineSpacing);
            }
            index++;
        }
    }

    private void UpdateStatusDisplay(UpgradeType type)
    {
        int level = upgradeLevels[type];

        // If text doesn't exist, create it
        if (!statusTexts.ContainsKey(type))
        {
            CreateStatusText(type);
        }

        // Update text
        if (statusTexts.ContainsKey(type))
        {
            statusTexts[type].text = $"{GetUpgradeName(type)} Lv.{level}";
        }
    }

    private void CreateStatusText(UpgradeType type)
    {
        if (statusTextPrefab == null || statusContainer == null) return;

        GameObject textObj = Instantiate(statusTextPrefab, statusContainer);
        TextMeshProUGUI textComponent = textObj.GetComponent<TextMeshProUGUI>();

        if (textComponent != null)
        {
            statusTexts[type] = textComponent;
            
            // Position based on number of existing texts
            RectTransform rectTransform = textObj.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                int index = statusTexts.Count - 1;
                rectTransform.anchoredPosition = new Vector2(0, -index * lineSpacing);
            }
        }
    }

    private string GetUpgradeName(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.FireRateUp: return "Fire Rate";
            case UpgradeType.MoveSpeedUp: return "Move Speed";
            case UpgradeType.ShotCountUp: return "Multi Shot";
            case UpgradeType.ShotPenetration: return "Piercing";
            case UpgradeType.TailShot: return "Tail Shot";
            case UpgradeType.DetachTypeBomb: return "Bomb";
            case UpgradeType.DetachTypeSearch: return "Search";
            case UpgradeType.DetachTypeNormal: return "Normal";
            default: return type.ToString();
        }
    }
}
