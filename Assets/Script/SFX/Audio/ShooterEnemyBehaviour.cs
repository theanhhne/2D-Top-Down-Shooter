using System.Collections;
using UnityEngine;

/// Shooter (laser): tiến lại gần tới khoảng cách ưa thích, đứng lại nhìn player, lùi nếu player áp sát.
/// Mỗi chu kỳ: ngắm (tia đỏ mảnh quét theo player) -> khóa hướng (tia đậm, nhấp nháy, player kịp né)
/// -> bắn (tia dày, sát thương tức thì) -> nghỉ.
/// Dùng chung EnemyMovement có sẵn để đi tới; script này tắt EnemyMovement khi cần đứng/lùi/ngắm.
/// Không cần prefab đạn. Tia laser là LineRenderer, tự tạo lúc chạy nếu bạn không gán.
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(HealthController))]
[RequireComponent(typeof(EnemyMovement))]
public class ShooterEnemyBehaviour : MonoBehaviour
{
    // Sự kiện cho EnemyAbilitySFX (âm thanh kỹ năng)
    public event System.Action AimStarted;
    public event System.Action LockStarted;
    public event System.Action Fired;

    private enum LaserState { Off, Aim, Locked, Beam }

    [Header("Khoảng cách")]
    [SerializeField] private float _preferredDistance = 6f;
    [SerializeField] private float _distanceTolerance = 1f;
    [SerializeField] private float _retreatSpeed = 2.5f;
    [SerializeField] private float _turnSpeed = 360f;

    [Header("Chu kỳ bắn")]
    [SerializeField] private float _fireRange = 10f;
    [SerializeField] private float _fireCooldown = 3f;
    [Tooltip("Tổng thời gian ngắm (gồm cả thời gian khóa hướng ở cuối).")]
    [SerializeField] private float _aimTime = 1.4f;
    [Tooltip("Khoảng cuối của lúc ngắm mà tia đứng yên (player kịp né). Cũng là lúc chạy anim Attack, nên để ~0.25-0.3 cho khớp frame bắn.")]
    [SerializeField] private float _lockTime = 0.3f;
    [Tooltip("Tốc độ tia quét theo player (độ/giây). Càng thấp càng dễ né.")]
    [SerializeField] private float _aimTurnSpeed = 120f;
    [Tooltip("Thời gian tia dày hiển thị lúc bắn.")]
    [SerializeField] private float _beamDuration = 0.15f;
    [SerializeField] private float _afterFireTime = 0.35f;

    [Header("Laser")]
    [SerializeField] private float _laserDamage = 15f;
    [SerializeField] private float _laserLength = 25f;
    [SerializeField] private float _muzzleOffset = 0.8f;
    [Tooltip("Độ rộng vùng trúng đòn khi bắn (bằng độ dày tia dày).")]
    [SerializeField] private float _beamWidth = 0.35f;
    [Tooltip("Layer tường chắn tia. Để Nothing nếu tia xuyên tường.")]
    [SerializeField] private LayerMask _obstacleMask;

    [Header("Hiển thị tia (không bắt buộc)")]
    [Tooltip("Để trống: script tự tạo LineRenderer.")]
    [SerializeField] private LineRenderer _laserLine;
    [SerializeField] private float _aimWidth = 0.06f;
    [SerializeField] private float _lockedWidth = 0.14f;
    [SerializeField] private Color _aimColor = new Color(1f, 0.1f, 0.1f, 0.45f);
    [SerializeField] private Color _lockedColor = new Color(1f, 0.1f, 0.1f, 1f);
    [SerializeField] private Color _beamColor = new Color(1f, 0.85f, 0.85f, 1f);
    [SerializeField] private int _sortingOrder = 50;
    [Tooltip("Sorting Layer của tia. Phải nằm TRÊN layer Background thì mới thấy được (layer Default nằm dưới cùng).")]
    [SerializeField] private string _sortingLayerName = "Enemy";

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

    private LaserState _laserState = LaserState.Off;
    private Vector2 _aimDir = Vector2.up;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _movement = GetComponent<EnemyMovement>();
        _health = GetComponent<HealthController>();
        _animator = GetComponent<Animator>();
        _player = EnemyBehaviourUtil.FindPlayer();
        _hasAttackTrigger = EnemyBehaviourUtil.HasParameter(_animator, _attackTrigger);

        SetupLine();
        _health.OnDied.AddListener(HandleDied);

        // Lệch nhịp bắn đầu tiên để nhiều shooter không bắn cùng lúc.
        _cooldown = Random.Range(0.5f, Mathf.Max(0.6f, _fireCooldown));
    }

    private void OnDestroy()
    {
        if (_health != null) _health.OnDied.RemoveListener(HandleDied);
        if (_laserLine != null && _laserLine.transform.parent == null) Destroy(_laserLine.gameObject);
    }

    private void OnDisable()
    {
        SetLaser(LaserState.Off);
    }

    private void SetupLine()
    {
        if (_laserLine == null)
        {
            // Không gắn làm con: LineRenderer dùng tọa độ thế giới, tránh bị ảnh hưởng bởi scale/xoay của enemy.
            GameObject go = new GameObject("ShooterLaser");
            _laserLine = go.AddComponent<LineRenderer>();
            _laserLine.material = new Material(Shader.Find("Sprites/Default"));
            _laserLine.numCapVertices = 4;
        }

        _laserLine.useWorldSpace = true;
        _laserLine.positionCount = 2;
        if (!string.IsNullOrEmpty(_sortingLayerName)) _laserLine.sortingLayerName = _sortingLayerName;
        _laserLine.sortingOrder = _sortingOrder;
        _laserLine.enabled = false;
    }

    private void FixedUpdate()
    {
        if (_dead || _player == null) return;

        Vector2 toPlayer = (Vector2)_player.position - _rb.position;
        float distance = toPlayer.magnitude;
        Vector2 direction = distance > 0.001f ? toPlayer / distance : (Vector2)transform.up;

        _cooldown -= Time.fixedDeltaTime;

        // Đang ngắm/bắn: đứng yên. Việc xoay do FireRoutine lo (xoay theo hướng tia).
        if (_firing)
        {
            SetMovement(false);
            _rb.linearVelocity = Vector2.zero;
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

        if (_cooldown <= 0f && distance <= _fireRange && HasLineOfSight(direction, distance))
        {
            StartCoroutine(FireRoutine(direction));
        }
    }

    // Có tường chắn giữa shooter và player thì không bắn.
    private bool HasLineOfSight(Vector2 direction, float distance)
    {
        if (_obstacleMask.value == 0) return true;
        return Physics2D.Raycast(_rb.position, direction, distance, _obstacleMask).collider == null;
    }

    private IEnumerator FireRoutine(Vector2 startDirection)
    {
        _firing = true;
        _cooldown = _fireCooldown;
        _aimDir = startDirection;
        SetLaser(LaserState.Aim);
        AimStarted?.Invoke();

        float aimTime = Mathf.Max(_aimTime, _lockTime);

        // 1) Ngắm: tia quét dần theo player, ở _lockTime cuối thì khóa hướng.
        float t = 0f;
        bool locked = false;
        while (t < aimTime)
        {
            if (!locked && t >= aimTime - _lockTime)
            {
                locked = true;
                SetLaser(LaserState.Locked);
                LockStarted?.Invoke();
                if (_hasAttackTrigger) _animator.SetTrigger(_attackTrigger);
            }

            if (!locked && _player != null)
            {
                Vector2 toPlayer = (Vector2)_player.position - _rb.position;
                if (toPlayer.sqrMagnitude > 0.0001f)
                {
                    float target = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
                    float current = Mathf.Atan2(_aimDir.y, _aimDir.x) * Mathf.Rad2Deg;
                    float next = Mathf.MoveTowardsAngle(current, target, _aimTurnSpeed * Time.fixedDeltaTime);
                    _aimDir = new Vector2(Mathf.Cos(next * Mathf.Deg2Rad), Mathf.Sin(next * Mathf.Deg2Rad));
                }
            }

            EnemyBehaviourUtil.FaceTowards(_rb, _aimDir, _turnSpeed);
            _rb.linearVelocity = Vector2.zero;
            t += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        // 2) Bắn: sát thương tức thì dọc theo tia, tia dày hiện thoáng qua.
        SetLaser(LaserState.Beam);
        Fired?.Invoke();
        DealLaserDamage();
        yield return new WaitForSeconds(_beamDuration);
        SetLaser(LaserState.Off);

        // 3) Nghỉ cho anim giật súng chạy xong.
        yield return new WaitForSeconds(_afterFireTime);
        _firing = false;
    }

    private void GetBeam(out Vector2 origin, out Vector2 end, out float length)
    {
        origin = _rb.position + _aimDir * _muzzleOffset;
        length = _laserLength;

        if (_obstacleMask.value != 0)
        {
            RaycastHit2D wall = Physics2D.Raycast(origin, _aimDir, _laserLength, _obstacleMask);
            if (wall.collider != null) length = wall.distance;
        }

        end = origin + _aimDir * length;
    }

    private void DealLaserDamage()
    {
        GetBeam(out Vector2 origin, out _, out float length);

        RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, _beamWidth * 0.5f, _aimDir, length);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null) continue;

            PlayerMovement player = hit.collider.GetComponentInParent<PlayerMovement>();
            if (player == null) continue;

            HealthController health = player.GetComponent<HealthController>();
            if (health != null) health.TakeDamage(_laserDamage);
            break; // chỉ trúng 1 lần mỗi phát
        }
    }

    private void SetLaser(LaserState state)
    {
        _laserState = state;
        if (_laserLine != null) _laserLine.enabled = state != LaserState.Off;
    }

    // Vẽ tia sau khi enemy đã xoay xong trong frame để tia không bị lệch.
    private void LateUpdate()
    {
        if (_laserLine == null || _laserState == LaserState.Off) return;

        GetBeam(out Vector2 origin, out Vector2 end, out _);
        _laserLine.SetPosition(0, origin);
        _laserLine.SetPosition(1, end);

        float width;
        Color color;
        switch (_laserState)
        {
            case LaserState.Aim:
                width = _aimWidth;
                color = _aimColor;
                break;
            case LaserState.Locked:
                width = _lockedWidth;
                // Nhấp nháy để báo sắp bắn.
                color = Color.Lerp(_lockedColor, Color.white, Mathf.PingPong(Time.time * 16f, 1f) * 0.5f);
                break;
            default:
                width = _beamWidth;
                color = _beamColor;
                break;
        }

        _laserLine.startWidth = width;
        _laserLine.endWidth = width;
        _laserLine.startColor = color;
        _laserLine.endColor = color;
    }

    private void SetMovement(bool on)
    {
        if (_movement.enabled != on) _movement.enabled = on;
    }

    private void HandleDied()
    {
        _dead = true;
        StopAllCoroutines();
        SetLaser(LaserState.Off);
        enabled = false;
    }
}