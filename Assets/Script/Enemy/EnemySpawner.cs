using UnityEngine;

/// Spawner sinh quái. Mỗi con quái xuất hiện ở một vị trí NGẪU NHIÊN trong toàn bộ map
/// (giới hạn bởi ArenaBounds), không đè lên tường và không quá gần người chơi.
/// Vị trí của chính GameObject spawner không còn quan trọng nữa (chỉ dùng làm vị trí dự phòng).
public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject _enemyPrefab;
    [SerializeField] private float _minimumSpawnTime = 0.5f;
    [SerializeField] private float _maximumSpawnTime = 1.5f;

    [Header("Random Position (toàn map)")]
    [Tooltip("Bật: quái xuất hiện ngẫu nhiên khắp map. Tắt: xuất hiện tại vị trí spawner như cũ.")]
    [SerializeField] private bool _spawnAnywhereInMap = true;

    [Tooltip("Cách mép ArenaBounds bao nhiêu đơn vị để quái không sinh sát biên.")]
    [SerializeField, Min(0f)] private float _edgeMargin = 1f;

    [Tooltip("Quái không được sinh trong bán kính này quanh người chơi.")]
    [SerializeField, Min(0f)] private float _minDistanceFromPlayer = 6f;

    [Tooltip("Bán kính kiểm tra va chạm với tường tại điểm sinh.")]
    [SerializeField, Min(0.05f)] private float _clearanceRadius = 0.6f;

    [Tooltip("Layer bị coi là vật cản (tường). Để trống thì tự dùng layer \"Wall\".")]
    [SerializeField] private LayerMask _blockedMask;

    [Tooltip("Số lần thử tìm vị trí hợp lệ trước khi dùng vị trí dự phòng.")]
    [SerializeField, Min(1)] private int _maxAttempts = 40;

    private float _timeUntilSpawn;
    private int _remainingToSpawn;
    private WaveManager _waveManager;
    private bool _isSpawning;

    private bool _isBossSpawn;
    private float _bossHealth;
    private float _bossDamage;

    private Transform _player;
    private int _resolvedMask;
    private bool _maskResolved;
    private bool _warnedNoBounds;

    public bool IsSpawning => _isSpawning;
    public int RemainingToSpawn => _remainingToSpawn;

    public void StartWave(int enemyCount, WaveManager manager)
    {
        _isBossSpawn = false;
        BeginSpawning(enemyCount, manager);
    }

    public void StartBoss(
        WaveManager manager,
        float health,
        float damage)
    {
        _isBossSpawn = true;
        _bossHealth = health;
        _bossDamage = damage;

        BeginSpawning(1, manager);
    }

    private void BeginSpawning(int enemyCount, WaveManager manager)
    {
        _waveManager = manager;
        _remainingToSpawn = enemyCount;
        _timeUntilSpawn = 0f;
        _isSpawning = enemyCount > 0;
    }

    public void StopSpawning()
    {
        _isSpawning = false;
        _remainingToSpawn = 0;
    }

    private void Update()
    {
        if (!_isSpawning) return;

        _timeUntilSpawn -= Time.deltaTime;
        if (_timeUntilSpawn > 0f) return;

        SpawnEnemy();
    }

    // ---------- Chọn vị trí ngẫu nhiên ----------

    private Vector2 GetSpawnPosition()
    {
        if (!_spawnAnywhereInMap) return transform.position;

        ArenaBounds arena = ArenaBounds.Instance;
        if (arena == null)
        {
            if (!_warnedNoBounds)
            {
                Debug.LogWarning("EnemySpawner: không có ArenaBounds trong scene, dùng vị trí spawner.", this);
                _warnedNoBounds = true;
            }

            return transform.position;
        }

        Vector2 min = arena.Min + Vector2.one * _edgeMargin;
        Vector2 max = arena.Max - Vector2.one * _edgeMargin;

        if (min.x >= max.x || min.y >= max.y) return transform.position;

        int mask = GetBlockedMask();
        Transform player = GetPlayer();

        float minDistSqr = _minDistanceFromPlayer * _minDistanceFromPlayer;

        Vector2 fallback = transform.position;
        float bestDistSqr = -1f;

        for (int i = 0; i < _maxAttempts; i++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(min.x, max.x),
                Random.Range(min.y, max.y));

            if (mask != 0 && Physics2D.OverlapCircle(candidate, _clearanceRadius, mask) != null)
                continue;

            if (player == null) return candidate;

            float distSqr = ((Vector2)player.position - candidate).sqrMagnitude;

            if (distSqr >= minDistSqr) return candidate;

            // Nhớ điểm xa người chơi nhất để dùng nếu hết lượt thử.
            if (distSqr > bestDistSqr)
            {
                bestDistSqr = distSqr;
                fallback = candidate;
            }
        }

        return fallback;
    }

    private int GetBlockedMask()
    {
        if (_maskResolved) return _resolvedMask;

        _resolvedMask = _blockedMask.value != 0
            ? _blockedMask.value
            : LayerMask.GetMask("Wall");

        _maskResolved = true;
        return _resolvedMask;
    }

    private Transform GetPlayer()
    {
        if (_player != null) return _player;

        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        if (movement != null) _player = movement.transform;

        return _player;
    }

    // ---------- Sinh quái ----------

    private void SpawnEnemy()
    {
        if (_enemyPrefab == null)
        {
            Debug.LogError("EnemySpawner chưa được gán Enemy Prefab!", this);
            StopSpawning();
            return;
        }

        Vector2 spawnPosition = GetSpawnPosition();

        GameObject enemy = Instantiate(
            _enemyPrefab,
            spawnPosition,
            Quaternion.identity
        );

        EnemyWaveMember member = enemy.GetComponent<EnemyWaveMember>();

        if (member == null)
        {
            Debug.LogError("Enemy Prefab cần có EnemyWaveMember!", enemy);
            Destroy(enemy);
            StopSpawning();
            return;
        }

        if (_isBossSpawn)
        {
            HealthController health = enemy.GetComponent<HealthController>();
            EnemyAttack attack = enemy.GetComponent<EnemyAttack>();

            if (health == null || attack == null)
            {
                Debug.LogError(
                    "Boss Prefab cần có HealthController và EnemyAttack!",
                    enemy
                );

                Destroy(enemy);
                StopSpawning();
                return;
            }

            health.SetMaxHealth(_bossHealth);
            attack.SetDamage(_bossDamage);
        }

        _waveManager.RegisterEnemySpawned();
        member.Initialize(_waveManager);

        if (_isBossSpawn)
        {
            _waveManager.NotifyBossSpawned();
        }

        _remainingToSpawn--;

        if (_remainingToSpawn <= 0)
        {
            _isSpawning = false;
        }
        else
        {
            _timeUntilSpawn = Random.Range(
                _minimumSpawnTime,
                _maximumSpawnTime
            );
        }
    }
}