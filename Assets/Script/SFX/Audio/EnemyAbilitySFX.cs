using FMOD.Studio;
using FMODUnity;
using UnityEngine;

/// Âm thanh kỹ năng cho Charger / Exploder / Shooter.
///
/// Gắn lên prefab enemy (cùng chỗ với EnemySFX). Chỉ cần gán những event mà enemy đó dùng,
/// event nào để trống thì bỏ qua. Script tự nghe các sự kiện từ ChargerEnemyBehaviour,
/// ExploderEnemyBehaviour, ShooterEnemyBehaviour nếu prefab có component đó.
///
/// Các âm thanh dài (gồng, ngòi, ngắm) được dừng ngay khi enemy chết giữa chừng.
public class EnemyAbilitySFX : MonoBehaviour
{
    [Header("Charger")]
    [SerializeField] private EventReference windupEvent;     // gầm gừ lúc gồng
    [SerializeField] private EventReference lungeEvent;      // vút khi lao

    [Header("Exploder")]
    [SerializeField] private EventReference fuseEvent;       // bíp bíp lúc châm ngòi
    [SerializeField] private EventReference explosionEvent;  // nổ

    [Header("Shooter")]
    [SerializeField] private EventReference aimEvent;        // nạp tia lúc ngắm
    [SerializeField] private EventReference lockEvent;       // bíp khóa mục tiêu
    [SerializeField] private EventReference fireEvent;       // bắn tia

    [Header("Distance")]
    [SerializeField] private Transform player;
    [Tooltip("Xa hơn mức này thì không phát (đỡ tốn). Âm to/nhỏ theo khoảng cách do FMOD lo.")]
    [SerializeField] private float maxHearingDistance = 15f;

    private ChargerEnemyBehaviour _charger;
    private ExploderEnemyBehaviour _exploder;
    private ShooterEnemyBehaviour _shooter;
    private HealthController _health;

    private EventInstance _windupInstance;
    private EventInstance _fuseInstance;
    private EventInstance _aimInstance;

    private void Awake()
    {
        _charger = GetComponent<ChargerEnemyBehaviour>();
        _exploder = GetComponent<ExploderEnemyBehaviour>();
        _shooter = GetComponent<ShooterEnemyBehaviour>();
        _health = GetComponent<HealthController>();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        // OnDied được HealthController tạo trong Awake, nên nối ở Start cho chắc.
        if (_health != null && _health.OnDied != null)
            _health.OnDied.AddListener(StopAllTracked);
    }

    private void OnEnable()
    {
        if (_charger != null)
        {
            _charger.WindupStarted += OnWindupStarted;
            _charger.LungeStarted += OnLungeStarted;
        }

        if (_exploder != null)
        {
            _exploder.FuseStarted += OnFuseStarted;
            _exploder.Exploded += OnExploded;
        }

        if (_shooter != null)
        {
            _shooter.AimStarted += OnAimStarted;
            _shooter.LockStarted += OnLockStarted;
            _shooter.Fired += OnFired;
        }
    }

    private void OnDisable()
    {
        if (_charger != null)
        {
            _charger.WindupStarted -= OnWindupStarted;
            _charger.LungeStarted -= OnLungeStarted;
        }

        if (_exploder != null)
        {
            _exploder.FuseStarted -= OnFuseStarted;
            _exploder.Exploded -= OnExploded;
        }

        if (_shooter != null)
        {
            _shooter.AimStarted -= OnAimStarted;
            _shooter.LockStarted -= OnLockStarted;
            _shooter.Fired -= OnFired;
        }

        StopAllTracked();
    }

    private void OnDestroy()
    {
        if (_health != null && _health.OnDied != null)
            _health.OnDied.RemoveListener(StopAllTracked);

        StopAllTracked();
    }

    // Âm thanh đang phát bám theo enemy (Exploder vẫn đuổi theo trong lúc châm ngòi).
    private void LateUpdate()
    {
        // Người chơi đã chết: cắt các âm thanh dài đang phát (gồng, ngòi, ngắm)
        if (GameManager.IsGameOver)
        {
            StopAllTrackedImmediate();
            return;
        }

        UpdatePosition(_windupInstance);
        UpdatePosition(_fuseInstance);
        UpdatePosition(_aimInstance);
    }

    // ---------- Charger ----------
    private void OnWindupStarted() => StartTracked(windupEvent, ref _windupInstance);

    private void OnLungeStarted()
    {
        StopTracked(ref _windupInstance);
        PlayOneShot(lungeEvent);
    }

    // ---------- Exploder ----------
    private void OnFuseStarted() => StartTracked(fuseEvent, ref _fuseInstance);

    private void OnExploded()
    {
        StopTracked(ref _fuseInstance);
        PlayOneShot(explosionEvent, false);
    }

    // ---------- Shooter ----------
    private void OnAimStarted() => StartTracked(aimEvent, ref _aimInstance);

    private void OnLockStarted() => PlayOneShot(lockEvent);

    private void OnFired()
    {
        StopTracked(ref _aimInstance);
        PlayOneShot(fireEvent, false);
    }

    // ---------- Helpers ----------
    // cutOnGameOver = false: nổ / bắn tia có thể chính là cú giết người chơi, để nó nghe trọn vẹn
    private void PlayOneShot(EventReference reference, bool cutOnGameOver = true)
    {
        if (GameManager.IsGameOver || reference.IsNull || !IsInRange())
            return;

        EnemyAudio.PlayOneShot(reference, transform.position, cutOnGameOver);
    }

    private void StartTracked(EventReference reference, ref EventInstance instance)
    {
        StopTracked(ref instance);

        if (GameManager.IsGameOver || reference.IsNull || !IsInRange())
            return;

        instance = RuntimeManager.CreateInstance(reference);
        instance.set3DAttributes(RuntimeUtils.To3DAttributes(transform));
        instance.start();
    }

    private static void StopTracked(ref EventInstance instance,
        FMOD.Studio.STOP_MODE mode = FMOD.Studio.STOP_MODE.ALLOWFADEOUT)
    {
        if (!instance.isValid())
            return;

        instance.stop(mode);
        instance.release();
        instance.clearHandle();
    }

    private void UpdatePosition(EventInstance instance)
    {
        if (instance.isValid())
            instance.set3DAttributes(RuntimeUtils.To3DAttributes(transform));
    }

    private void StopAllTrackedImmediate()
    {
        StopTracked(ref _windupInstance, FMOD.Studio.STOP_MODE.IMMEDIATE);
        StopTracked(ref _fuseInstance, FMOD.Studio.STOP_MODE.IMMEDIATE);
        StopTracked(ref _aimInstance, FMOD.Studio.STOP_MODE.IMMEDIATE);
    }

    private void StopAllTracked()
    {
        StopTracked(ref _windupInstance);
        StopTracked(ref _fuseInstance);
        StopTracked(ref _aimInstance);
    }

    private bool IsInRange()
    {
        if (player == null)
            return true;

        return Vector2.Distance(player.position, transform.position) <= maxHearingDistance;
    }
}