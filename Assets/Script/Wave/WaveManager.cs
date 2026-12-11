using System.Collections;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    [Header("Normal Enemy Spawners")]
    [SerializeField] private EnemySpawner[] normalSpawners;

    [Header("Strong Mob Spawners")]
    [SerializeField] private EnemySpawner[] strongMobSpawners;

    [Header("Boss Spawner")]
    [SerializeField] private EnemySpawner bossSpawner;

    [Header("Special Enemy Rules (mỗi loại mob một dòng: số lượng theo từng wave)")]
    [Tooltip("Mỗi phần tử = 1 loại mob (Shooter, Charger, Exploder...). Dùng spawner RIÊNG, không đặt chung với Normal/Strong/Boss.")]
    [SerializeField] private SpecialEnemyRule[] specialRules;

    [Header("Normal Enemy Counts")]
    [SerializeField, Min(0)] private int wave1EnemyCount = 15;
    [SerializeField, Min(0)] private int wave2EnemyCount = 20;
    [SerializeField, Min(0)] private int wave3EnemyCount = 25;

    [Header("Difficulty Scaling")]
    [SerializeField, Min(0f)] private float normalEnemyGrowthPercent = 25f;
    [SerializeField, Min(1)] private int strongMobStartCount = 1;
    [SerializeField, Min(1)] private int strongMobEveryWaves = 2;

    [Header("Boss Scaling")]
    [SerializeField, Min(1)] private int bossEveryWaves = 5;
    [SerializeField, Min(1)] private float bossHealthPerMilestone = 500f;
    [SerializeField, Min(0)] private float bossBaseDamage = 30f;
    [SerializeField, Min(0)] private float bossDamagePerMilestone = 10f;

    [Header("Wave Settings")]
    [SerializeField, Min(0f)] private float timeBetweenWaves = 3f;
    [SerializeField, Min(1)] private int startingWave = 1;

    [Header("Wave UI")]
    [SerializeField] private WaveUI waveUI;

    [Header("Debug")]
    [Tooltip("Cuối mỗi wave, ghi log so sánh số quái đã sinh với số quái dự kiến.")]
    [SerializeField] private bool logWaveCountCheck = true;

    public int CurrentWave => currentWave;

    public int RemainingEnemies
    {
        get
        {
            int total = aliveEnemies;
            total += SumRemainingToSpawn(normalSpawners);
            total += SumRemainingToSpawn(strongMobSpawners);
            total += SumRemainingToSpawnSpecial();

            if (bossSpawner != null)
            {
                total += bossSpawner.RemainingToSpawn;
            }

            if (currentWave > 0 && IsBossWave(currentWave) && !bossSpawned)
            {
                total++;
            }

            return total;
        }
    }

    private int currentWave;
    private int aliveEnemies;
    private bool waitingForNextWave;
    private bool bossSpawned;

    // Đếm để đảm bảo mỗi wave sinh đủ số quái theo kế hoạch.
    private int expectedThisWave;
    private int spawnedThisWave;

    private void Start()
    {
        if (!ValidateSpawners()) return;
        StartNextWave();
    }

    private bool ValidateSpawners()
    {
        if (normalSpawners == null || normalSpawners.Length == 0)
        {
            Debug.LogError("Chưa gán Normal Enemy Spawners!", this);
            return false;
        }

        if (strongMobSpawners == null || strongMobSpawners.Length == 0)
        {
            Debug.LogError("Chưa gán Strong Mob Spawners!", this);
            return false;
        }

        if (bossSpawner == null)
        {
            Debug.LogError("Chưa gán Boss Spawner!", this);
            return false;
        }

        foreach (EnemySpawner spawner in normalSpawners)
        {
            if (spawner == null)
            {
                Debug.LogError("Normal Spawner bị thiếu!", this);
                return false;
            }
        }

        foreach (EnemySpawner spawner in strongMobSpawners)
        {
            if (spawner == null)
            {
                Debug.LogError("Strong Mob Spawner bị thiếu!", this);
                return false;
            }
        }

        ValidateSpecialRules();
        return true;
    }

    private int GetNormalEnemyCount(int wave)
    {
        if (wave == 1) return wave1EnemyCount;
        if (wave == 2) return wave2EnemyCount;
        if (wave == 3) return wave3EnemyCount;

        float growth = 1f + normalEnemyGrowthPercent / 100f;
        float count = wave3EnemyCount;

        for (int i = 4; i <= wave; i++)
            count = Mathf.Ceil(count * growth);

        return Mathf.CeilToInt(count);
    }

    private int GetStrongMobCount(int wave)
    {
        return strongMobStartCount
            + (wave - 1) / strongMobEveryWaves;
    }

    private bool IsBossWave(int wave)
    {
        return bossEveryWaves > 0 && wave % bossEveryWaves == 0;
    }

    private void StartNextWave()
    {
        if (currentWave == 0)
            currentWave = startingWave - 1;

        currentWave++;

        if (waveUI != null)
        {
            waveUI.ShowWave(currentWave, IsBossWave(currentWave));
        }

        aliveEnemies = 0;
        bossSpawned = false;
        spawnedThisWave = 0;

        int normalCount = GetNormalEnemyCount(currentWave);
        int strongCount = GetStrongMobCount(currentWave);

        Debug.Log(
            $"Wave {currentWave} started | Normal: {normalCount} | " +
            $"Strong: {strongCount} | Boss wave: {IsBossWave(currentWave)}"
        );

        // Mỗi spawner tự chọn vị trí ngẫu nhiên khắp map cho từng con quái,
        // nên chỉ cần chia đúng tổng số lượng cho các spawner.
        StartSpawners(normalSpawners, normalCount);
        StartSpawners(strongMobSpawners, strongCount);
        int specialCount = StartSpecialRules(currentWave);

        expectedThisWave = normalCount + strongCount + specialCount;
        RefreshRemainingUI();
    }

    // ---------- Special Enemy Rules ----------

    private static bool RuleUsable(SpecialEnemyRule rule)
    {
        return rule != null && !rule.disabled && rule.spawners != null && rule.spawners.Length > 0;
    }

    // Kiểm tra cấu hình: spawner không được null và không được dùng chung với nhóm khác / rule khác.
    private void ValidateSpecialRules()
    {
        if (specialRules == null) return;

        var used = new System.Collections.Generic.HashSet<EnemySpawner>();
        foreach (EnemySpawner s in normalSpawners) used.Add(s);
        foreach (EnemySpawner s in strongMobSpawners) used.Add(s);
        used.Add(bossSpawner);

        foreach (SpecialEnemyRule rule in specialRules)
        {
            if (rule == null) continue;
            rule.disabled = false;

            if (rule.spawners == null || rule.spawners.Length == 0)
            {
                Debug.LogError($"Special rule '{rule.label}' chưa gán spawner, bỏ qua rule này.", this);
                rule.disabled = true;
                continue;
            }

            foreach (EnemySpawner spawner in rule.spawners)
            {
                if (spawner == null)
                {
                    Debug.LogError($"Special rule '{rule.label}' có spawner bị thiếu, bỏ qua rule này.", this);
                    rule.disabled = true;
                    break;
                }

                if (!used.Add(spawner))
                {
                    Debug.LogError(
                        $"Special rule '{rule.label}': spawner '{spawner.name}' đang được dùng ở nhóm/rule khác, bỏ qua rule này.",
                        this);
                    rule.disabled = true;
                    break;
                }
            }
        }
    }

    // Trả về tổng số mob đặc biệt của wave này.
    private int StartSpecialRules(int wave)
    {
        if (specialRules == null) return 0;

        int total = 0;

        foreach (SpecialEnemyRule rule in specialRules)
        {
            if (!RuleUsable(rule)) continue;

            int count = rule.GetCount(wave);
            Debug.Log($"Wave {wave} | {rule.label}: {count}");
            StartSpawners(rule.spawners, count);
            total += count;
        }

        return total;
    }

    private bool AnySpecialSpawning()
    {
        if (specialRules == null) return false;

        foreach (SpecialEnemyRule rule in specialRules)
        {
            if (!RuleUsable(rule)) continue;

            foreach (EnemySpawner spawner in rule.spawners)
            {
                if (spawner != null && spawner.IsSpawning) return true;
            }
        }

        return false;
    }

    private int SumRemainingToSpawnSpecial()
    {
        if (specialRules == null) return 0;

        int sum = 0;
        foreach (SpecialEnemyRule rule in specialRules)
        {
            if (RuleUsable(rule)) sum += SumRemainingToSpawn(rule.spawners);
        }

        return sum;
    }

    private static int SumRemainingToSpawn(EnemySpawner[] spawners)
    {
        if (spawners == null) return 0;

        int sum = 0;
        foreach (EnemySpawner spawner in spawners)
        {
            if (spawner != null)
            {
                sum += spawner.RemainingToSpawn;
            }
        }

        return sum;
    }

    private void RefreshRemainingUI()
    {
        if (waveUI != null)
        {
            waveUI.UpdateRemainingEnemies(RemainingEnemies);
        }
    }

    // Chia đúng totalEnemies cho các spawner (tổng luôn bằng totalEnemies, phần dư chia lần lượt).
    private void StartSpawners(EnemySpawner[] spawners, int totalEnemies)
    {
        int baseCount = totalEnemies / spawners.Length;
        int remainder = totalEnemies % spawners.Length;

        for (int i = 0; i < spawners.Length; i++)
        {
            int count = baseCount + (i < remainder ? 1 : 0);
            spawners[i].StartWave(count, this);
        }
    }

    public void RegisterEnemySpawned()
    {
        aliveEnemies++;
        spawnedThisWave++;
    }

    public void OnEnemyDied(EnemyWaveMember enemy)
    {
        aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
        RefreshRemainingUI();
        CheckWaveComplete();
    }

    private void Update()
    {
        CheckWaveComplete();
    }

    private void CheckWaveComplete()
    {
        if (currentWave == 0 || waitingForNextWave) return;

        foreach (EnemySpawner spawner in normalSpawners)
            if (spawner.IsSpawning) return;

        foreach (EnemySpawner spawner in strongMobSpawners)
            if (spawner.IsSpawning) return;

        if (bossSpawner.IsSpawning) return;
        if (AnySpecialSpawning()) return;
        if (aliveEnemies > 0) return;

        if (IsBossWave(currentWave) && !bossSpawned)
        {
            int milestone = currentWave / bossEveryWaves;
            float bossHealth = milestone * bossHealthPerMilestone;
            float bossDamage = bossBaseDamage + (milestone - 1) * bossDamagePerMilestone;

            bossSpawned = true;
            expectedThisWave++;

            Debug.Log(
                $"Boss Round {currentWave} | HP: {bossHealth} | " +
                $"Damage: {bossDamage}"
            );

            bossSpawner.StartBoss(this, bossHealth, bossDamage);
            RefreshRemainingUI();
            return;
        }

        waitingForNextWave = true;
        StartCoroutine(NextWaveAfterDelay());
    }

    public void NotifyBossSpawned()
    {
        if (waveUI != null)
        {
            waveUI.ShowBossWarning();
        }
        else
        {
            Debug.LogError("WaveUI chưa được gán trong WaveManager!");
        }
    }

    private IEnumerator NextWaveAfterDelay()
    {
        waitingForNextWave = true;

        if (logWaveCountCheck)
        {
            if (spawnedThisWave == expectedThisWave)
            {
                Debug.Log($"Wave {currentWave} completed! Đã sinh đủ {spawnedThisWave}/{expectedThisWave} quái.");
            }
            else
            {
                Debug.LogWarning(
                    $"Wave {currentWave} completed nhưng số quái đã sinh = {spawnedThisWave}, " +
                    $"dự kiến = {expectedThisWave}. Kiểm tra Enemy Prefab của spawner.", this);
            }
        }
        else
        {
            Debug.Log($"Wave {currentWave} completed!");
        }

        yield return new WaitForSeconds(timeBetweenWaves);

        waitingForNextWave = false;
        StartNextWave();
    }
}

/// Cấu hình số lượng cho MỘT loại mob đặc biệt (Shooter, Charger, Exploder...).
/// Số lượng wave W = overrideCounts[W - firstWave] nếu có, nếu không thì
/// startCount + ((W - firstWave) / everyWaves) * addPerStep, tối đa maxCount.
[System.Serializable]
public class SpecialEnemyRule
{
    [Tooltip("Tên cho dễ nhìn, không ảnh hưởng gameplay.")]
    public string label = "Enemy";

    [Tooltip("Spawner ra loại mob này. Nhiều spawner thì tổng số mob được chia đều. Không đặt chung với Normal/Strong/Boss.")]
    public EnemySpawner[] spawners;

    [Tooltip("Wave đầu tiên loại này xuất hiện. Trước wave này số lượng = 0.")]
    [Min(1)] public int firstWave = 1;

    [Tooltip("Số lượng ở wave đầu tiên (theo công thức).")]
    [Min(0)] public int startCount = 1;

    [Tooltip("Mỗi lần tăng, cộng thêm bao nhiêu con.")]
    [Min(0)] public int addPerStep = 1;

    [Tooltip("Cứ bao nhiêu wave thì tăng một lần.")]
    [Min(1)] public int everyWaves = 2;

    [Tooltip("Trần số lượng của công thức (không áp cho Override Counts).")]
    [Min(0)] public int maxCount = 10;

    [Tooltip("Tùy chọn: số lượng chỉ định cho từng wave bắt đầu từ First Wave. " +
             "Phần tử 0 = First Wave, phần tử 1 = wave kế tiếp... Hết danh sách thì quay về công thức.")]
    public int[] overrideCounts;

    [System.NonSerialized] public bool disabled;

    public int GetCount(int wave)
    {
        if (wave < firstWave) return 0;

        int index = wave - firstWave;

        if (overrideCounts != null && index < overrideCounts.Length)
            return Mathf.Max(0, overrideCounts[index]);

        int count = startCount + (index / Mathf.Max(1, everyWaves)) * addPerStep;
        return Mathf.Clamp(count, 0, maxCount);
    }
}