using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SnakeHead : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float turnSpeed = 180f;

    [Header("Body Settings")]
    [SerializeField] private GameObject bodyPrefab;
    [SerializeField] private float bodyGap = 0.5f;
    [SerializeField] private int initialBodyCount = 3;

    [Header("Shooting Settings")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float fireRate = 1f;
    [SerializeField] private Transform firePoint;
    [SerializeField] private int shotCount = 1;
    [SerializeField] private float spreadAngle = 30f;
    [SerializeField] private bool enableTailShot = false;
    [SerializeField] private int tailShotCount = 1; // Number of tail shots
    [SerializeField] private int piercingLevel = 0;

    [Header("Sub-Weapons")]
    [SerializeField] private StationaryProjectile stationaryPrefab;
    [SerializeField] private HomingProjectile homingPrefab;
    [SerializeField] private ReflectiveProjectile reflectivePrefab;
    [SerializeField] private ExplosiveProjectile explosivePrefab;

    [SerializeField] private int stationaryLevel = 0;
    [SerializeField] private int homingLevel = 0;
    [SerializeField] private int reflectiveLevel = 0;
    [SerializeField] private int sideShotLevel = 0;
    [SerializeField] private int explosiveLevel = 0;

    [Header("Sub-Weapon Intervals")]
    [SerializeField] private float stationaryInterval = 3f;
    [SerializeField] private float homingInterval = 2f;
    [SerializeField] private float reflectiveInterval = 2f;
    [SerializeField] private float sideShotInterval = 1f;
    [SerializeField] private float explosiveInterval = 4f;

    private float nextStationaryTime = 0f;
    private float nextHomingTime = 0f;
    private float nextReflectiveTime = 0f;
    private float nextSideShotTime = 0f;
    private float nextExplosiveTime = 0f;

    private List<SnakeBody> bodyParts = new List<SnakeBody>();

    private void Start()
    {
        // Initialize body parts
        for (int i = 0; i < initialBodyCount; i++)
        {
            Grow();
        }

        StartCoroutine(AutoFireRoutine());
    }

    private IEnumerator AutoFireRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(fireRate);
            Fire();
            // FireSubWeapons is now handled independently in Update
        }
    }

    private void Fire()
    {
        if (projectilePrefab == null) return;

        // --- Head Shot ---
        Vector3 spawnPos = transform.position;
        Quaternion baseRot = transform.rotation;

        if (firePoint != null)
        {
            spawnPos = firePoint.position;
            baseRot = firePoint.rotation;
        }

        if (shotCount == 1)
        {
            GameObject proj = ProjectilePool.Instance != null 
                ? ProjectilePool.Instance.GetProjectile(spawnPos, baseRot)
                : Instantiate(projectilePrefab, spawnPos, baseRot);
                
            if (proj != null && proj.TryGetComponent<Projectile>(out Projectile projectile))
            {
                projectile.SetDurability(1 + piercingLevel);
            }
        }
        else
        {
            float angleStep = spreadAngle / (shotCount - 1);
            float startAngle = -spreadAngle / 2f;

            for (int i = 0; i < shotCount; i++)
            {
                float currentAngle = startAngle + (angleStep * i);
                Quaternion rotation = baseRot * Quaternion.Euler(0, 0, currentAngle);
                
                GameObject proj = ProjectilePool.Instance != null 
                    ? ProjectilePool.Instance.GetProjectile(spawnPos, rotation)
                    : Instantiate(projectilePrefab, spawnPos, rotation);
                    
                if (proj != null && proj.TryGetComponent<Projectile>(out Projectile projectile))
                {
                    projectile.SetDurability(1 + piercingLevel);
                }
            }
        }

        // --- Tail Shot ---
        if (enableTailShot && bodyParts.Count > 0)
        {
            SnakeBody tail = bodyParts[bodyParts.Count - 1];
            if (tail != null)
            {
                Vector3 tailPos = tail.transform.position;
                Quaternion baseTailRot = tail.transform.rotation * Quaternion.Euler(0, 0, 180f);

                if (tailShotCount == 1)
                {
                    // Single tail shot
                    GameObject proj = ProjectilePool.Instance != null 
                        ? ProjectilePool.Instance.GetProjectile(tailPos, baseTailRot)
                        : Instantiate(projectilePrefab, tailPos, baseTailRot);
                        
                    if (proj != null && proj.TryGetComponent<Projectile>(out Projectile projectile))
                    {
                        projectile.SetDurability(1 + piercingLevel);
                    }
                }
                else
                {
                    // Multiple tail shots with spread
                    float angleStep = spreadAngle / (tailShotCount - 1);
                    float startAngle = -spreadAngle / 2f;

                    for (int i = 0; i < tailShotCount; i++)
                    {
                        float currentAngle = startAngle + (angleStep * i);
                        Quaternion rotation = baseTailRot * Quaternion.Euler(0, 0, currentAngle);
                        
                        GameObject proj = ProjectilePool.Instance != null 
                            ? ProjectilePool.Instance.GetProjectile(tailPos, rotation)
                            : Instantiate(projectilePrefab, tailPos, rotation);
                            
                        if (proj != null && proj.TryGetComponent<Projectile>(out Projectile projectile))
                        {
                            projectile.SetDurability(1 + piercingLevel);
                        }
                    }
                }
            }
        }


        FireSubWeapons();
    }

    private void FireSubWeapons()
    {
        float currentTime = Time.time;

        // 1. Placement Internal (Stationary)
        if (stationaryLevel > 0 && stationaryPrefab != null && currentTime >= nextStationaryTime)
        {
            Transform spawnTarget = bodyParts.Count > 0 ? bodyParts[bodyParts.Count - 1].transform : transform;
            StationaryProjectile mine = Instantiate(stationaryPrefab, spawnTarget.position, Quaternion.identity);
            mine.SetStats(5f + (stationaryLevel * 1f), 1 + stationaryLevel);
            nextStationaryTime = currentTime + stationaryInterval;
        }

        // 2. Search (Homing)
        if (homingLevel > 0 && homingPrefab != null && currentTime >= nextHomingTime)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            HomingProjectile missile = Instantiate(homingPrefab, spawnPos, transform.rotation);
            missile.SetStats(1 + homingLevel);
            nextHomingTime = currentTime + homingInterval;
        }

        // 3. Reflection
        if (reflectiveLevel > 0 && reflectivePrefab != null && currentTime >= nextReflectiveTime)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            ReflectiveProjectile refl = Instantiate(reflectivePrefab, spawnPos, transform.rotation);
            refl.SetStats(1 + reflectiveLevel, 1 + reflectiveLevel);
            nextReflectiveTime = currentTime + reflectiveInterval;
        }

        // 4. Side Shot
        if (sideShotLevel > 0 && projectilePrefab != null && currentTime >= nextSideShotTime)
        {
            Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
            Quaternion leftRot = transform.rotation * Quaternion.Euler(0, 0, 90);
            CreateNormalProjectile(spawnPos, leftRot, 1 + sideShotLevel);
            
            Quaternion rightRot = transform.rotation * Quaternion.Euler(0, 0, -90);
            CreateNormalProjectile(spawnPos, rightRot, 1 + sideShotLevel);
            nextSideShotTime = currentTime + sideShotInterval;
        }

        // 5. Explosive
        if (explosiveLevel > 0 && explosivePrefab != null && currentTime >= nextExplosiveTime)
        {
             Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;
             ExplosiveProjectile bomb = Instantiate(explosivePrefab, spawnPos, transform.rotation);
             bomb.SetStats(1 + explosiveLevel, 1.5f + (explosiveLevel * 0.5f));
             nextExplosiveTime = currentTime + explosiveInterval;
        }
    }

    private void CreateNormalProjectile(Vector3 pos, Quaternion rot, int durability)
    {
        GameObject proj = ProjectilePool.Instance != null 
            ? ProjectilePool.Instance.GetProjectile(pos, rot)
            : Instantiate(projectilePrefab, pos, rot);
            
        if (proj != null && proj.TryGetComponent<Projectile>(out Projectile projectile))
        {
            projectile.SetDurability(durability);
        }
    }

    private void Update()
    {
        HandleMovement();
        FireSubWeapons();
    }

    [Header("Field Settings")]
    [SerializeField] private Vector2 fieldSize = new Vector2(20, 20); // Width/Height from center

    private void HandleMovement()
    {
        // Move forward
        transform.position += transform.up * moveSpeed * Time.deltaTime;

        // Boundary Reflection
        CheckBounds();

        // Rotation Input
        float horizontal = Input.GetAxis("Horizontal");

        float vertical = Input.GetAxis("Vertical");

        Vector2 inputDir = new Vector2(horizontal, vertical);

        if (inputDir.sqrMagnitude > 0.1f)
        {
            // Calculate target direction based on input
            // Note: If we want absolute control (stick up = up), we use inputDir directly.
            // If we want relative control (left = turn left), we use different logic.
            // User said: "Stick changes direction... max change angle is fixed... turns towards stick direction"
            // This implies Absolute direction control but with limited turn speed.

            float targetAngle = Mathf.Atan2(inputDir.y, inputDir.x) * Mathf.Rad2Deg - 90f; // -90 because Up is 0 for 2D sprites usually
            Quaternion targetRotation = Quaternion.Euler(0, 0, targetAngle);

            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    public void Grow()
    {
        GameObject newPartObj = Instantiate(bodyPrefab);
        SnakeBody newPart = newPartObj.GetComponent<SnakeBody>();

        // Determine target for the new part
        Transform targetTransform;
        if (bodyParts.Count == 0)
        {
            targetTransform = this.transform;
        }
        else
        {
            targetTransform = bodyParts[bodyParts.Count - 1].transform;
        }

        // Setup the new part
        newPart.Initialize(targetTransform, bodyGap);
        
        // Place it at the target's position initially to avoid jumping
        newPart.transform.position = targetTransform.position - (targetTransform.up * bodyGap);
        newPart.transform.rotation = targetTransform.rotation;

        bodyParts.Add(newPart);
    }



    [Header("Attack Settings")]
    [SerializeField] private AttackType currentAttackType = AttackType.Normal;
    [SerializeField] private float explosionRadius = 1.5f; // Base explosion radius

    public void SetAttackType(AttackType type)
    {
        currentAttackType = type;
    }

    public void IncreaseExplosionRadius()
    {
        explosionRadius += 0.5f;
        Debug.Log($"Explosion Radius Up: {explosionRadius}");
    }

    public void IncreaseFireRate()
    {
        fireRate = Mathf.Max(0.1f, fireRate * 0.9f); // Decrease interval by 10%
        Debug.Log($"Fire Rate Up: {fireRate}");
    }

    public void IncreaseMoveSpeed()
    {
        moveSpeed *= 1.1f; // Increase speed by 10%
        Debug.Log($"Speed Up: {moveSpeed}");
    }

    public void IncreaseShotCount()
    {
        shotCount++;
        Debug.Log($"Shot Count Up: {shotCount}");
    }

    public void IncreasePiercing()
    {
        piercingLevel++;
        Debug.Log($"Piercing Level Up: {piercingLevel} (Durability: {1 + piercingLevel})");
    }


    public void EnableTailShot()
    {
        if (!enableTailShot)
        {
            enableTailShot = true;
            tailShotCount = 1;
            Debug.Log("Tail Shot Enabled");
        }
        else
        {
            tailShotCount++;
            Debug.Log($"Tail Shot Count Up: {tailShotCount}");
        }
    }

    public void IncreasePlacementLevel() { stationaryLevel++; Debug.Log($"Placement Lv: {stationaryLevel}"); }
    public void IncreaseSearchLevel() { homingLevel++; Debug.Log($"Search Lv: {homingLevel}"); }
    public void IncreaseReflectionLevel() { reflectiveLevel++; Debug.Log($"Reflection Lv: {reflectiveLevel}"); }
    public void IncreaseSideShotLevel() { sideShotLevel++; Debug.Log($"SideShot Lv: {sideShotLevel}"); }
    public void IncreaseExplosiveLevel() { explosiveLevel++; Debug.Log($"Explosive Lv: {explosiveLevel}"); }

    // --- Downgrade Methods ---

    public void DowngradeUpgrade(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.FireRateUp: DecreaseFireRate(); break;
            case UpgradeType.MoveSpeedUp: DecreaseMoveSpeed(); break;
            case UpgradeType.ShotCountUp: DecreaseShotCount(); break;
            case UpgradeType.ShotPenetration: DecreasePiercing(); break;
            case UpgradeType.TailShot: DecreaseTailShot(); break;
            case UpgradeType.DetachDamageUp: DecreaseExplosionRadius(); break;
            // Detach types (Normal, Bomb, Search) are modes, maybe switch to Normal if current matches?
            // For now, let's assume we don't downgrade the mode itself, or maybe revert to Normal if it's the active one.
            // But UpgradeStatusUI tracks them as levels. If we have "Search Lv1", downgrading it might mean losing it?
            // Let's just handle stats for now. If it's a mode, we might not be able to easily "downgrade" unless we track previous mode.
            // Actually, if we "lose" the upgrade, we just don't select it next time? 
            // If the user has "Search Lv1", and we downgrade, it becomes Lv0. 
            // If currentAttackType is Search, we should probably reset to Normal if level hits 0?
            // Let's handle modes simply: if level becomes 0, switch to Normal.
            case UpgradeType.DetachTypeNormal:
            case UpgradeType.DetachTypeBomb: 
            case UpgradeType.DetachTypeSearch:
                // Logic handled in Detach or UpgradeStatusUI.
                if (currentAttackType == AttackType.Explosion && type == UpgradeType.DetachTypeBomb) currentAttackType = AttackType.Normal;
                if (currentAttackType == AttackType.Search && type == UpgradeType.DetachTypeSearch) currentAttackType = AttackType.Normal;
                break;
            
            case UpgradeType.PlacementAttack: stationaryLevel = Mathf.Max(0, stationaryLevel - 1); break;
            case UpgradeType.SearchAttack: homingLevel = Mathf.Max(0, homingLevel - 1); break;
            case UpgradeType.ReflectionAttack: reflectiveLevel = Mathf.Max(0, reflectiveLevel - 1); break;
            case UpgradeType.SideAttack: sideShotLevel = Mathf.Max(0, sideShotLevel - 1); break;
            case UpgradeType.ExplosiveAttack: explosiveLevel = Mathf.Max(0, explosiveLevel - 1); break;
        }
        Debug.Log($"Downgraded: {type}");
    }

    private void DecreaseFireRate()
    {
        fireRate = Mathf.Min(1.0f, fireRate / 0.9f); // Limit to base 1.0f
    }

    private void DecreaseMoveSpeed()
    {
        moveSpeed = Mathf.Max(5f, moveSpeed / 1.1f); // Limit to base 5f
    }

    private void DecreaseShotCount()
    {
        shotCount = Mathf.Max(1, shotCount - 1);
    }

    private void DecreasePiercing()
    {
        piercingLevel = Mathf.Max(0, piercingLevel - 1);
    }

    private void DecreaseTailShot()
    {
        if (tailShotCount > 1)
        {
            tailShotCount--;
        }
        else
        {
            enableTailShot = false;
            tailShotCount = 1;
        }
    }

    private void DecreaseExplosionRadius()
    {
        explosionRadius = Mathf.Max(1.5f, explosionRadius - 0.5f);
    }

    public void Detach(SnakeBody hitPart)
    {
        int index = bodyParts.IndexOf(hitPart);
        if (index == -1) return;

        List<SnakeBody> detachedParts = new List<SnakeBody>();

        // Remove this part and all subsequent parts
        // We iterate backwards to safely remove from main list, but we want to preserve order for the attack group
        for (int i = bodyParts.Count - 1; i >= index; i--)
        {
            SnakeBody part = bodyParts[i];
            bodyParts.RemoveAt(i);
            detachedParts.Insert(0, part); // Add to front to keep order A->B->C
        }

        if (detachedParts.Count > 0)
        {
            // The first part (the one that was hit) becomes the leader of the attack group visually,
            // but we need a separate controller to manage them so the group persists even if the leader dies.
            SnakeBody leader = detachedParts[0];
            leader.StopFollowing(); // Stop following the player

            // Create a dedicated controller object
            GameObject controllerObj = new GameObject("DetachedAttackController");
            // Set position for visual purposes (e.g. Explosion center)
            controllerObj.transform.position = leader.transform.position;

            // Add DetachedAttack component to the controller
            DetachedAttack attack = controllerObj.AddComponent<DetachedAttack>();
            attack.Initialize(detachedParts, currentAttackType, explosionRadius);
            
            Debug.Log($"Detached {detachedParts.Count} parts as attack! Type: {currentAttackType}");
        }
    }

    private void CheckBounds()
    {
        Vector3 pos = transform.position;
        Vector3 dir = transform.up;
        bool reflected = false;

        // Check X bounds
        if (pos.x > fieldSize.x)
        {
            pos.x = fieldSize.x;
            dir = Vector3.Reflect(dir, Vector3.left);
            reflected = true;
        }
        else if (pos.x < -fieldSize.x)
        {
            pos.x = -fieldSize.x;
            dir = Vector3.Reflect(dir, Vector3.right);
            reflected = true;
        }

        // Check Y bounds
        if (pos.y > fieldSize.y)
        {
            pos.y = fieldSize.y;
            dir = Vector3.Reflect(dir, Vector3.down);
            reflected = true;
        }
        else if (pos.y < -fieldSize.y)
        {
            pos.y = -fieldSize.y;
            dir = Vector3.Reflect(dir, Vector3.up);
            reflected = true;
        }

        if (reflected)
        {
            transform.position = pos;
            transform.up = dir;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(fieldSize.x * 2, fieldSize.y * 2, 0));
    }

    private bool isInvincible = false;
    private float invincibilityDuration = 1.5f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Food"))
        {
            if (other.TryGetComponent<Food>(out Food food))
            {
                Grow();
                Destroy(other.gameObject);
            }
        }
        else if (other.CompareTag("Enemy") || other.CompareTag("Boss"))
        {
            TakeDamage();
        }
    }

    public void TakeDamage()
    {
        if (isInvincible) return;

        StartCoroutine(InvincibilityRoutine());

        if (bodyParts.Count == 0)
        {
            // Downgrade logic if no body parts left
            if (UpgradeStatusUI.Instance != null)
            {
                UpgradeType type = UpgradeStatusUI.Instance.GetRandomActiveUpgrade();
                if ((int)type != -1) // Check for valid type
                {
                    DowngradeUpgrade(type);
                    UpgradeStatusUI.Instance.DecreaseUpgradeLevel(type);
                }
            }
        }
        else
        {
            // Lose up to 3 body parts
            int removeCount = Mathf.Min(bodyParts.Count, 3);
            for (int i = 0; i < removeCount; i++)
            {
                // Remove from tail
                int lastIndex = bodyParts.Count - 1;
                SnakeBody part = bodyParts[lastIndex];
                bodyParts.RemoveAt(lastIndex);
                Destroy(part.gameObject);
            }
        }
    }

    private IEnumerator InvincibilityRoutine()
    {
        isInvincible = true;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Color originalColor = sr != null ? sr.color : Color.white;
        float elapsed = 0f;
        float flashInterval = 0.1f;

        while (elapsed < invincibilityDuration)
        {
            if (sr != null)
            {
                sr.enabled = !sr.enabled;
            }
            yield return new WaitForSeconds(flashInterval);
            elapsed += flashInterval;
        }

        if (sr != null)
        {
            sr.enabled = true;
            sr.color = originalColor;
        }
        isInvincible = false;
    }
}
