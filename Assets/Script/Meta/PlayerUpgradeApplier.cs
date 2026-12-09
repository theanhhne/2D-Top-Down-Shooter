using UnityEngine;

/// Gắn lên object Player trong scene Game. Cộng máu tối đa từ nâng cấp khi vào game.
/// (Tốc độ, đạn, tốc độ bắn, sát thương được áp trong PlayerMovement, PlayerShoot, Bullet.)
[RequireComponent(typeof(HealthController))]
public class PlayerUpgradeApplier : MonoBehaviour
{
    private void Start()
    {
        HealthController health = GetComponent<HealthController>();
        health.SetMaxHealth(health.MaximumHealth + PlayerStats.HealthBonus);
    }
}
