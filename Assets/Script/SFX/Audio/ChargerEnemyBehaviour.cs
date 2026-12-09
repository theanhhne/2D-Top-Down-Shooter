using System.Collections;
using UnityEngine;

/// Charger: đuổi theo như zombie thường. Khi vào tầm thì đứng lại gồng (báo hiệu), khóa hướng, lao thẳng, rồi nghỉ.
/// Sát thương khi lao dùng EnemyAttack có sẵn (OnCollisionStay2D), script này chỉ đổi mức sát thương trong lúc lao.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthController))]
[RequireComponent(typeof(EnemyMovement))]
public class ChargerEnemyBehaviour : MonoBehaviour
{
    // Sự kiện cho EnemyAbilitySFX (âm thanh kỹ năng)
    public event System.Action WindupStarted;
    public event System.Action LungeStarted;

    [Header("Điều kiện kích hoạt")]
    [SerializeField] private float _triggerRange = 7f;
    [SerializeField] private float _minTriggerRange = 2.5f;
    [SerializeField] private float _cooldown = 3f;

    [Header("Gồng (báo hiệu)")]
    [SerializeField] private float _windupTime = 0.5f;
    [Tooltip("Khoảng thời gian cuối của lúc gồng mà hướng lao bị khóa (player kịp né).")]
    [SerializeField] private float _lockTime = 0.2f;
    [SerializeField] private float _turnSpeed = 540f;

    [Header("Lao")]
    [SerializeField] private float _lungeSpeed = 14f;
    [SerializeField] private float _lungeDuration = 0.35f;
    [SerializeField] private float _recoverTime = 0.6f;

    [Header("Sát thương (cần EnemyAttack trên cùng object)")]
    [Tooltip("Phải bằng Damage Amount của EnemyAttack trên prefab.")]
    [SerializeField] private float _normalDamage = 15f;
    [SerializeField] private float _lungeDamage = 25f;

    [Header("Cảnh báo (không bắt buộc)")]
    [SerializeField] private GameObject _warningIcon;
    [SerializeField] private float _iconOffset = 1.1f;
    [SerializeField] private SpriteRenderer _warningLane;
    [SerializeField] private float _laneLength = 4.5f;
    [SerializeField] private float _laneWidth = 1f;
    [SerializeField] private float _laneStartOffset = 0.4f;

    [Header("Animator")]
    [SerializeField] private string _attackTrigger = "Attack";

    private Rigidbody2D _rb;
    private EnemyMovement _movement;
    private HealthController _health;
    private EnemyAttack _attack;
    private Animator _animator;
    private Transform _player;
    private bool _hasAttackTrigger;

    private bool _busy;
    private bool _dead;
    private bool _lunging;
    private bool _locked;
    private Vector2 _lockedDir = Vector2.up;
    private float _cooldownTimer;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _movement = GetComponent<EnemyMovement>();
        _health = GetComponent<HealthController>();
        _attack = GetComponent<EnemyAttack>();
        _animator = GetComponent<Animator>();
        _player = EnemyBehaviourUtil.FindPlayer();
        _hasAttackTrigger = EnemyBehaviourUtil.HasParameter(_animator, _attackTrigger);

        _health.OnDied.AddListener(HandleDied);
        ShowWarning(false);

        _cooldownTimer = Random.Range(0.5f, _cooldown);
    }

    private void OnDestroy()
    {
        if (_health != null) _health.OnDied.RemoveListener(HandleDied);
    }

    private void FixedUpdate()
    {
        if (_dead || _busy || _player == null) return;

        _cooldownTimer -= Time.fixedDeltaTime;
        if (_cooldownTimer > 0f) return;

        float distance = Vector2.Distance(_player.position, transform.position);
        if (distance <= _triggerRange && distance >= _minTriggerRange)
        {
            StartCoroutine(ChargeRoutine());
        }
    }

    private IEnumerator ChargeRoutine()
    {
        _busy = true;
        _movement.enabled = false;
        _rb.linearVelocity = Vector2.zero;
        _locked = false;
        _lockedDir = transform.up;

        if (_hasAttackTrigger) _animator.SetTrigger(_attackTrigger);
        ShowWarning(true);
        WindupStarted?.Invoke();

        // 1) Gồng: bám theo player, ở _lockTime cuối thì khóa hướng.
        float t = 0f;
        while (t < _windupTime)
        {
            if (t < _windupTime - _lockTime)
            {
                Vector2 toPlayer = DirectionToPlayer();
                if (toPlayer.sqrMagnitude > 0.0001f) _lockedDir = toPlayer;
            }
            else
            {
                _locked = true;
            }

            EnemyBehaviourUtil.FaceTowards(_rb, _lockedDir, _turnSpeed);
            _rb.linearVelocity = Vector2.zero;
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        _locked = true;

        // 2) Lao thẳng theo hướng đã khóa.
        if (_attack != null) _attack.SetDamage(_lungeDamage);
        _lunging = true;
        LungeStarted?.Invoke();
        float lungeTimer = 0f;
        while (lungeTimer < _lungeDuration && _lunging)
        {
            _rb.linearVelocity = _lockedDir * _lungeSpeed;
            lungeTimer += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }
        _lunging = false;
        if (_attack != null) _attack.SetDamage(_normalDamage);
        ShowWarning(false);

        // 3) Nghỉ sau khi lao.
        _rb.linearVelocity = Vector2.zero;
        yield return new WaitForSeconds(_recoverTime);

        _movement.enabled = true;
        _cooldownTimer = _cooldown;
        _busy = false;
    }

    // Đâm trúng player thì kết thúc cú lao sớm.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_lunging && collision.gameObject.GetComponentInParent<PlayerMovement>() != null)
        {
            _lunging = false;
        }
    }

    private Vector2 DirectionToPlayer()
    {
        return ((Vector2)_player.position - (Vector2)transform.position).normalized;
    }

    private void ShowWarning(bool show)
    {
        if (_warningIcon != null) _warningIcon.SetActive(show);
        if (_warningLane != null) _warningLane.gameObject.SetActive(show);
    }

    // Icon luôn nằm trên đầu và không xoay theo enemy; vệt báo hướng nằm đúng hướng lao.
    private void LateUpdate()
    {
        if (_warningIcon != null && _warningIcon.activeSelf)
        {
            _warningIcon.transform.SetPositionAndRotation(
                transform.position + Vector3.up * _iconOffset, Quaternion.identity);
        }

        if (_warningLane != null && _warningLane.gameObject.activeSelf && _warningLane.sprite != null)
        {
            Vector2 size = _warningLane.sprite.bounds.size;
            float angle = Mathf.Atan2(_lockedDir.y, _lockedDir.x) * Mathf.Rad2Deg - 90f;
            Transform lane = _warningLane.transform;

            lane.SetPositionAndRotation(
                transform.position + (Vector3)(_lockedDir * (_laneLength * 0.5f + _laneStartOffset)),
                Quaternion.Euler(0f, 0f, angle));
            lane.localScale = new Vector3(_laneWidth / size.x, _laneLength / size.y, 1f);

            Color c = _warningLane.color;
            c.a = _locked ? 1f : 0.45f;
            _warningLane.color = c;
        }
    }

    private void HandleDied()
    {
        _dead = true;
        _lunging = false;
        StopAllCoroutines();
        ShowWarning(false);
        if (_attack != null) _attack.SetDamage(_normalDamage);
        enabled = false;
    }
}
