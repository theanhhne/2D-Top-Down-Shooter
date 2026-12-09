using System;
using UnityEngine;

/// Dữ liệu người chơi lưu giữa các lần chơi (coin + cấp nâng cấp), lưu bằng PlayerPrefs.
/// Static nên Game scene và Upgrade scene dùng chung được, không cần object nào giữ.
public static class PlayerProfile
{
    private const string CoinsKey = "profile.coins";
    private const string LevelKeyPrefix = "profile.upgrade.";

    /// Bắn ra mỗi khi coin hoặc cấp nâng cấp thay đổi.
    public static event Action OnChanged;

    public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);

    public static void AddCoins(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(CoinsKey, Coins + amount);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    /// Trừ coin nếu đủ. Trả về false (và không đổi gì) nếu không đủ.
    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Coins < amount) return false;
        PlayerPrefs.SetInt(CoinsKey, Coins - amount);
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        return true;
    }

    public static int GetLevel(string upgradeId)
    {
        return PlayerPrefs.GetInt(LevelKeyPrefix + upgradeId, 0);
    }

    public static void SetLevel(string upgradeId, int level)
    {
        PlayerPrefs.SetInt(LevelKeyPrefix + upgradeId, Mathf.Max(0, level));
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    /// Xóa coin và toàn bộ cấp nâng cấp trong danh sách id.
    public static void ResetAll(string[] upgradeIds)
    {
        PlayerPrefs.SetInt(CoinsKey, 0);
        if (upgradeIds != null)
        {
            foreach (string id in upgradeIds)
                PlayerPrefs.DeleteKey(LevelKeyPrefix + id);
        }
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }
}
