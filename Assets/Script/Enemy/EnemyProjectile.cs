using UnityEngine;

/// Đạn của Shooter. Bay thẳng theo transform.up, trúng Player thì gây sát thương rồi biến mất.
/// Prefab cần: SpriteRenderer, Rigidbody2D, Collider2D (Is Trigger = true), và script này.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private float _lifetime = 4f;
    [SerializeField] private GameObject _hitEffectPrefab;

    [Tooltip("Layer của tường/vật cản làm đạn biến mất. Để Nothing nếu đạn bay xuyên tường.")]
    [SerializeField] private LayerMask _obstacleMask;

    private Rigidbody2D _rb;
    private float _damage = 10f;
    private bool _used;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.gravityScale = 0f;
    }

    public void Launch(float damage, float speed)
    {
        _damage = damage;
        _rb.linearVelocity = (Vector2)transform.up * speed;
        Destroy(gameObject, _lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_used) return;

        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
        {
            HealthController health = player.GetComponent<HealthController>();
            if (health != null) health.TakeDamage(_damage);
            Hit();
            return;
        }

        if (((1 << other.gameObject.layer) & _obstacleMask.value) != 0)
        {
            Hit();
        }
    }

    private void Hit()
    {
        _used = true;
        if (_hitEffectPrefab != null)
        {
            Instantiate(_hitEffectPrefab, transform.position, Quaternion.identity);
        }
        Destroy(gameObject);
    }
}
