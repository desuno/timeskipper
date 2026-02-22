using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Assuming TextMeshPro is used, or use Text if legacy

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject upgradePanel;
    [SerializeField] private Button[] optionButtons;
    [SerializeField] private TextMeshProUGUI[] optionTexts; // Or Text

    [Header("References")]
    [SerializeField] private SnakeHead player;
    [SerializeField] private FoodSpawner foodSpawner;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (upgradePanel != null) upgradePanel.SetActive(false);
    }

    private void Start()
    {
        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.OnLevelUp.AddListener(ShowOptions);
        }
    }

    public void ShowOptions(int level)
    {
        // Pause Game
        Time.timeScale = 0;
        upgradePanel.SetActive(true);

        // Pick 3 unique random upgrades
        List<UpgradeType> choices = GetUniqueRandomUpgrades(optionButtons.Length);

        for (int i = 0; i < optionButtons.Length; i++)
        {
            if (i < choices.Count)
            {
                SetupButton(i, choices[i]);
                optionButtons[i].gameObject.SetActive(true);
            }
            else
            {
                optionButtons[i].gameObject.SetActive(false);
            }
        }
    }

    private List<UpgradeType> GetUniqueRandomUpgrades(int count)
    {
        List<UpgradeType> allTypes = new List<UpgradeType>((UpgradeType[])System.Enum.GetValues(typeof(UpgradeType)));
        
        // Remove DetachDamageUp since it's merged with DetachTypeBomb
        allTypes.Remove(UpgradeType.DetachDamageUp);
        
        List<UpgradeType> selected = new List<UpgradeType>();

        for (int i = 0; i < count; i++)
        {
            if (allTypes.Count == 0) break;
            int index = Random.Range(0, allTypes.Count);
            selected.Add(allTypes[index]);
            allTypes.RemoveAt(index);
        }
        return selected;
    }

    private void SetupButton(int index, UpgradeType type)
    {
        if (index >= optionButtons.Length) return;

        optionTexts[index].text = GetUpgradeDescription(type);
        optionButtons[index].onClick.RemoveAllListeners();
        optionButtons[index].onClick.AddListener(() => SelectUpgrade(type));
    }

    private string GetUpgradeDescription(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.FireRateUp: return "Fire Rate Up\n(Shoot Faster)";
            case UpgradeType.MoveSpeedUp: return "Move Speed Up\n(Go Faster)";
            case UpgradeType.FoodSpawnRateUp: return "Food Luck Up\n(More Food)";
            case UpgradeType.TailShot: return "Tail Shot\n(Shoot from Tail)";
            case UpgradeType.ShotPenetration: return "Piercing Shot\n(Through Enemies)";
            case UpgradeType.DetachDamageUp: return "Bomb Radius Up\n(Bigger Explosion)";
            case UpgradeType.DetachTypeNormal: return "Detach: Normal\n(Standard Attack)";
            case UpgradeType.DetachTypeBomb: return "Detach: Bomb+\n(Explosion & Radius Up)";
            case UpgradeType.DetachTypeSearch: return "Detach: Search\n(Homing Attack)";
            case UpgradeType.HealPlayer: return "Heal\n(Recover HP)";
            case UpgradeType.ShotCountUp: return "Multi Shot\n(More Bullets)";
            case UpgradeType.ShotDamageUp: return "Damage Up\n(Stronger Bullets)";
            case UpgradeType.ExtraShot: return "Extra Shot\n(Additional Projectile)";
            case UpgradeType.PlacementAttack: return "Placement Shot\n(Lay Mines)";
            case UpgradeType.SearchAttack: return "Search Shot\n(Homing Missile)";
            case UpgradeType.ReflectionAttack: return "Reflection Shot\n(Bouncing Bullets)";
            case UpgradeType.SideAttack: return "Side Shot\n(Lateral Fire)";
            case UpgradeType.ExplosiveAttack: return "Explosive Shot\n(Area Damage)";

            default: return type.ToString();
        }
    }

    public void SelectUpgrade(UpgradeType type)
    {
        ApplyUpgrade(type);
        
        // Track upgrade level for UI display
        if (UpgradeStatusUI.Instance != null)
        {
            UpgradeStatusUI.Instance.AddUpgradeLevel(type);
        }
        
        // Resume Game
        upgradePanel.SetActive(false);
        Time.timeScale = 1;
    }

    private void ApplyUpgrade(UpgradeType type)
    {
        Debug.Log($"Applied Upgrade: {type}");

        switch (type)
        {
            case UpgradeType.FireRateUp:
                if (player) player.IncreaseFireRate();
                break;
            case UpgradeType.MoveSpeedUp:
                if (player) player.IncreaseMoveSpeed();
                break;
            case UpgradeType.FoodSpawnRateUp:
                if (foodSpawner) foodSpawner.IncreaseSpawnRate();
                break;
            case UpgradeType.ShotCountUp:
                if (player) player.IncreaseShotCount();
                break;
            case UpgradeType.TailShot:
                if (player) player.EnableTailShot();
                break;
            case UpgradeType.ShotPenetration:
                if (player) player.IncreasePiercing();
                break;
            case UpgradeType.DetachTypeNormal:
                if (player) player.SetAttackType(AttackType.Normal);
                break;
            case UpgradeType.DetachTypeBomb:
                if (player)
                {
                    player.SetAttackType(AttackType.Explosion);
                    player.IncreaseExplosionRadius(); // Also increase radius
                }
                break;
            case UpgradeType.DetachTypeSearch:
                if (player) player.SetAttackType(AttackType.Search);
                break;
            case UpgradeType.DetachDamageUp:
                if (player)
                {
                    player.SetAttackType(AttackType.Explosion);
                    player.IncreaseExplosionRadius();
                }
                break;
            case UpgradeType.PlacementAttack:
                if (player) player.IncreasePlacementLevel();
                break;
            case UpgradeType.SearchAttack:
                if (player) player.IncreaseSearchLevel();
                break;
            case UpgradeType.ReflectionAttack:
                if (player) player.IncreaseReflectionLevel();
                break;
            case UpgradeType.SideAttack:
                if (player) player.IncreaseSideShotLevel();
                break;
            case UpgradeType.ExplosiveAttack:
                if (player) player.IncreaseExplosiveLevel();
                break;
            // Implement others later
            default:
                Debug.LogWarning("Upgrade logic not implemented yet for: " + type);
                break;
        }
    }
}
