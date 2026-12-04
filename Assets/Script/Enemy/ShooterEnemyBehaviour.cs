using System.Collections;
using UnityEngine;

/// Shooter: tiến lại gần tới khoảng cách ưa thích, đứng lại nhìn player, lùi nếu player áp sát, và bắn theo chu kỳ.
/// Dùng chung EnemyMovement có sẵn để đi tới; script này chỉ tắt EnemyMovement khi cần đứng/lùi/bắn.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthController))]
[RequireComponent(typeof(EnemyMovement))]
public class ShooterEnemyBehaviour : MonoBehaviour
{
    [Header("Khoảng cách")]
    [SerializeField] private float _preferredDistance = 6f;
    [SerializeField] private float _distanceTolerance = 1f;
    [SerializeField] private float _retreatSpeed = 2.5f;
    [SerializeField] private float _turnSpeed = 360f;

    [Header("Bắn")]
    [SerializeField] private EnemyProjectile _projectilePrefab;
    [SerializeField] private float _fireRange = 10f;
    [SerializeField] private float _fireCooldown = 2f;
    [Tooltip("Từ lúc bắt đầu anim Attack tới lúc đạn bay ra. Frame bắn là frame thứ 4 (0.25s ở 12 FPS).")]
    [SerializeField] private float _fireDelay = 0.25f;
    [Tooltip("Thời gian đứng yên sau khi bắn để anim giật súng chạy xong.")]
    [SerializeField] private float _afterFireTime = 0.25f;
    [SerializeField] private float _muzzleOffset = 0.8f;
    [SerializeField] private float _projectileDamage = 10f;
    [SerializeField] private float _projectileSpeed = 8f;

    [Header("Animator")]
    [SerializeField] private string _attackTrigger = "Attack";

    private Rigidbody2D _rb;
    private EnemyMovement _movement;
    private HealthController _health;
    private Animator _animator;
    private Transform _player;
    private bool _hasAttackTrigger;
    private bool _firing;
    private bool _dead;
    private float _cooldown;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _movement = GetComponent<EnemyMovement>();
        _health = GetComponent<HealthController>();
        _animator = GetComponent<Animator>();
        _player = EnemyBehaviourUtil.FindPlayer();
        _hasAttackTrigger = EnemyBehaviourUtil.HasParameter(_animator, _attackTrigger);

        _health.OnDied.AddListener(HandleDied);

        // Lệch nhịp bắn đầu tiên để nhiều shooter không bắn cùng lúc.
        _cooldown = Random.Range(0.5f, Mathf.Max(0.6f, _fireCooldown));
    }

    private void OnDestroy()
    {
        if (_health != null) _health.OnDied.RemoveListener(HandleDied);
    }

    private void FixedUpdate()
    {
        if (_dead || _player == null) return;

        Vector2 toPlayer = (Vector2)_player.position - _rb.position;
        float distance = toPlayer.magnitude;
        Vector2 direction = distance > 0.001f ? toPlayer / distance : (Vector2)transform.up;

        _cooldown -= Time.fixedDeltaTime;

        // Đang bắn: đứng yên, vẫn xoay theo player.
        if (_firing)
        {
            SetMovement(false);
            _rb.linearVelocity = Vector2.zero;
            EnemyBehaviourUtil.FaceTowards(_rb, direction, _turnSpeed);
            return;
        }

        bool tooFar = distance > _preferredDistance + _distanceTolerance;
        bool tooClose = distance < _preferredDistance - _distanceTolerance;

        if (tooFar)
        {
            // Để EnemyMovement tự đi tới / đuổi theo như zombie thường.
            SetMovement(true);
            return;
        }

        // Đã vào tầm: đứng lại hoặc lùi, luôn nhìn player.
        SetMovement(false);
        EnemyBehaviourUtil.FaceTowards(_rb, direction, _turnSpeed);
        _rb.linearVelocity = tooClose ? -direction * _retreatSpeed : Vector2.zero;

        if (_cooldown <= 0f && distance <= _fireRange)
        {
            StartCoroutine(FireRoutine());
        }
    }

    private IEnumerator FireRoutine()
    {
        _firing = true;
        _cooldown = _fireCooldown;

        if (_hasAttackTrigger) _animator.SetTrigger(_attackTrigger);

        yield return new WaitForSeconds(_fireDelay);
        Shoot();

        yield return new WaitForSeconds(_afterFireTime);
        _firing = false;
    }

    private void Shoot()
    {
        if (_projectilePrefab == null)
        {
            Debug.LogError("ShooterEnemyBehaviour: chưa gán Projectile Prefab!", this);
            return;
        }

        Vector2 position = (Vector2)transform.position + (Vector2)transform.up * _muzzleOffset;
        EnemyProjectile projectile = Instantiate(_projectilePrefab, position, transform.rotation);
        projectile.Launch(_projectileDamage, _projectileSpeed);
    }

    private void SetMovement(bool on)
    {
        if (_movement.enabled != on) _movement.enabled = on;
    }

    private void HandleDied()
    {
        _dead = true;
        StopAllCoroutines();
        enabled = false;
    }
}
