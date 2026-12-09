using System.Collections;
using UnityEngine;

/// Exploder: đuổi theo như zombie thường. Khi vào tầm thì bắt đầu "châm ngòi" (nhấp nháy đỏ),
/// hết thời gian ngòi thì nổ: gây sát thương cho Player nếu còn trong bán kính, rồi tự chết.
/// Tự chết bằng cách gọi HealthController.TakeDamage nên các event OnDied có sẵn trên prefab
/// (anim Die, điểm, drop item, EnemyWaveMember báo wave...) vẫn chạy bình thường.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthController))]
[RequireComponent(typeof(EnemyMovement))]
public class ExploderEnemyBehaviour : MonoBehaviour
{
    // Sự kiện cho EnemyAbilitySFX (âm thanh kỹ năng)
    public event System.Action FuseStarted;
    public event System.Action Exploded;

    [Header("Kích hoạt ngòi")]
    [SerializeField] private float _triggerRange = 2.2f;
    [SerializeField] private float _fuseTime = 0.9f;
    [Tooltip("Bật: vẫn đuổi theo player trong lúc châm ngòi (kiểu kamikaze). Tắt: đứng lại gồng rồi nổ.")]
    [SerializeField] private bool _keepChasingDuringFuse = true;
    [SerializeField] private float _turnSpeed = 540f;

    [Header("Vụ nổ")]
    [SerializeField] private float _explosionRadius = 2.5f;
    [SerializeField] private float _explosionDamage = 30f;
    [SerializeField] private GameObject _explosionEffectPrefab;
    [Tooltip("Bị bắn chết trước khi kịp nổ thì vẫn nổ (gây sát thương nếu player đứng gần).")]
    [SerializeField] private bool _explodeOnDeath = true;

    [Header("Nhấp nháy khi châm ngòi (không bắt buộc)")]
    [SerializeField] private Color _flashColor = new Color(1f, 0.25f, 0.2f, 1f);
    [SerializeField] private float _flashSpeed = 12f;
    [Tooltip("Vòng tròn báo bán kính nổ. Nên là sprite hình tròn, KHÔNG phải con của enemy xoay. Để trống nếu không dùng.")]
    [SerializeField] private SpriteRenderer _radiusIndicator;

    [Header("Animator")]
    [SerializeField] private string _attackTrigger = "Attack";

    private Rigidbody2D _rb;
    private EnemyMovement _movement;
    private HealthController _health;
    private Animator _animator;
    private Transform _player;
    private SpriteRenderer[] _renderers;
    private Color[] _originalColors;
    private bool _hasAttackTrigger;

    private bool _fusing;
    private bool _exploded;
    private bool _dead;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _movement = GetComponent<EnemyMovement>();
        _health = GetComponent<HealthController>();
        _animator = GetComponent<Animator>();
        _player = EnemyBehaviourUtil.FindPlayer();
        _hasAttackTrigger = EnemyBehaviourUtil.HasParameter(_animator, _attackTrigger);

        _renderers = GetComponentsInChildren<SpriteRenderer>();
        _originalColors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++) _originalColors[i] = _renderers[i].color;

        Debug.Log($"[EXPLODER DEBUG] AWAKE. pos={transform.position} player={(_player != null ? _player.name + " " + _player.position : "NULL")} t={Time.time:F2}", this);
        _health.OnDied.AddListener(HandleDied);
        ShowIndicator(false);
    }

    private void OnDestroy()
    {
        if (_health != null) _health.OnDied.RemoveListener(HandleDied);
    }

    private void FixedUpdate()
    {
        if (_dead || _fusing || _player == null) return;

        float distance = Vector2.Distance(_player.position, transform.position);
        if (distance <= _triggerRange)
        {
            StartCoroutine(FuseRoutine());
        }
    }

    private IEnumerator FuseRoutine()
    {
        _fusing = true;
        Debug.Log($"[EXPLODER DEBUG] FUSE START. enemyPos={transform.position} playerPos={_player.position} dist={Vector2.Distance(_player.position, transform.position):F2} triggerRange={_triggerRange} t={Time.time:F2}", this);
        if (_hasAttackTrigger) _animator.SetTrigger(_attackTrigger);
        ShowIndicator(true);
        FuseStarted?.Invoke();

        if (!_keepChasingDuringFuse)
        {
            _movement.enabled = false;
            _rb.linearVelocity = Vector2.zero;
        }

        float t = 0f;
        while (t < _fuseTime)
        {
            if (!_keepChasingDuringFuse && _player != null)
            {
                Vector2 toPlayer = (Vector2)_player.position - _rb.position;
                EnemyBehaviourUtil.FaceTowards(_rb, toPlayer, _turnSpeed);
                _rb.linearVelocity = Vector2.zero;
            }

            // Nhấp nháy nhanh dần về cuối.
            float speed = _flashSpeed * (1f + t / _fuseTime);
            float blink = Mathf.PingPong(t * speed, 1f);
            SetTint(blink);

            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        Explode();
    }

    private void Explode()
    {
        if (_exploded) return;
        _exploded = true;
        Debug.Log($"[EXPLODER DEBUG] EXPLODE (fuse xong). t={Time.time:F2}", this);

        DealExplosionDamage();
        _health.TakeDamage(float.MaxValue); // kích hoạt OnDied -> HandleDied dọn dẹp
    }

    private void DealExplosionDamage()
    {
        Exploded?.Invoke();
        if (_explosionEffectPrefab != null)
        {
            Instantiate(_explosionEffectPrefab, transform.position, Quaternion.identity);
        }

        if (_player == null) return;

        float distance = Vector2.Distance(_player.position, transform.position);
        if (distance <= _explosionRadius)
        {
            HealthController playerHealth = _player.GetComponent<HealthController>();
            if (playerHealth != null) playerHealth.TakeDamage(_explosionDamage);
        }
    }

    private void HandleDied()
    {
        if (_dead) return;
        _dead = true;
        Debug.Log($"[EXPLODER DEBUG] DIED. fusing={_fusing} exploded={_exploded} t={Time.time:F2}\n{System.Environment.StackTrace}", this);
        StopAllCoroutines();

        // Bị giết khi chưa nổ -> nổ ngay tại chỗ.
        if (_explodeOnDeath && !_exploded)
        {
            _exploded = true;
            DealExplosionDamage();
        }

        ShowIndicator(false);
        RestoreColors();
        enabled = false;
    }

    private void SetTint(float amount)
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null || _renderers[i] == _radiusIndicator) continue;
            _renderers[i].color = Color.Lerp(_originalColors[i], _flashColor, amount);
        }
    }

    private void RestoreColors()
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            if (_renderers[i] == null || _renderers[i] == _radiusIndicator) continue;
            _renderers[i].color = _originalColors[i];
        }
    }

    private void ShowIndicator(bool show)
    {
        if (_radiusIndicator != null) _radiusIndicator.gameObject.SetActive(show);
    }

    // Vòng báo bán kính luôn nằm dưới chân enemy và không xoay theo.
    private void LateUpdate()
    {
        if (_radiusIndicator == null || !_radiusIndicator.gameObject.activeSelf || _radiusIndicator.sprite == null) return;

        Vector2 size = _radiusIndicator.sprite.bounds.size;
        float diameter = _explosionRadius * 2f;
        Transform ring = _radiusIndicator.transform;
        ring.SetPositionAndRotation(transform.position, Quaternion.identity);
        ring.localScale = new Vector3(diameter / size.x, diameter / size.y, 1f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, _triggerRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, _explosionRadius);
    }
}