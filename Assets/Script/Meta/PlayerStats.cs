using UnityEngine;

/// Phần chỉ số được cộng thêm từ các nâng cấp đã mua (đọc từ PlayerProfile).
/// Giá trị gốc nằm ở prefab; số "perLevel" ở đây phải khớp "Bonus Per Level"
/// của từng dòng trong UpgradeScreen (scene Upgrade).
public static class PlayerStats
{
    private const int MaxLevel = 5;

    private static float Bonus(string id, float perLevel)
    {
        int level = Mathf.Clamp(PlayerProfile.GetLevel(id), 0, MaxLevel);
        return level * perLevel;
    }

    public static float HealthBonus   => Bonus("max_health", 10f);
    public static int   AmmoBonus     => Mathf.RoundToInt(Bonus("max_ammo", 10f));
    public static float SpeedBonus    => Bonus("move_speed", 0.2f);
    public static float DamageBonus   => Bonus("damage", 2f);
    public static float FireRateBonus => Bonus("fire_rate", 0.3f);
    public static float MagnetBonus   => Bonus("magnet", 0.5f);
}