using UnityEngine;

/// Gắn lên prefab "Coin Collectable". Khi người chơi vào trong bán kính nam châm,
/// coin tự bay về phía người chơi. Chạm người chơi thì Collectable lo việc nhặt như cũ.
/// Bán kính = Base Radius + cộng thêm từ nâng cấp "magnet" (PlayerStats.MagnetBonus).
public class CoinMagnet : MonoBehaviour
{
    [Tooltip("Bán kính hút gốc (world unit). 0 = chưa có nam châm thì coin không bay.")]
    [SerializeField] private float _baseRadius = 0f;

    [Tooltip("Tốc độ bay về phía người chơi.")]
    [SerializeField] private float _pullSpeed = 10f;

    [Tooltip("Càng gần người chơi càng bay nhanh (1 = không tăng thêm).")]
    [SerializeField] private float _closeSpeedBoost = 1.5f;

    private static PlayerMovement _player;
    private float _radius;

    private void Awake()
    {
        _radius = _baseRadius + PlayerStats.MagnetBonus;
    }

    private void Update()
    {
        if (_radius <= 0f) return;

        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerMovement>();
            if (_player == null) return;
        }

        Vector2 current = transform.position;
        Vector2 target = _player.transform.position;
        float distance = Vector2.Distance(current, target);
        if (distance > _radius) return;

        float closeness = 1f - Mathf.Clamp01(distance / _radius);
        float speed = _pullSpeed * Mathf.Lerp(1f, _closeSpeedBoost, closeness);
        transform.position = Vector2.MoveTowards(current, target, speed * Time.deltaTime);
    }
}
