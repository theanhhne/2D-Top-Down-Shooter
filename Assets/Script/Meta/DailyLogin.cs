using System;
using System.Globalization;
using UnityEngine;

/// Logic điểm danh hằng ngày (chu kỳ 7 ngày), lưu bằng PlayerPrefs. Quà là Coin (PlayerProfile).
///  - Nhận mỗi ngày 1 lần. Nhận liên tiếp thì sang ngày kế tiếp trong chu kỳ.
///  - Bỏ lỡ 1 ngày trở lên -> chuỗi quay về DAY 1. Nhận xong DAY 7 -> chu kỳ mới bắt đầu lại từ DAY 1.
///  - Test không cần chờ sang ngày: menu Tools/UI/Daily Login (Next Day / Reset).
public static class DailyLogin
{
    public const int CycleLength = 7;

    private static readonly int[] Rewards = { 50, 75, 100, 125, 150, 200, 300 };

    private const string LastClaimKey = "daily.lastClaim";
    private const string StreakKey = "daily.streak";
    private const string DebugOffsetKey = "daily.debugOffset";
    private const string DateFormat = "yyyy-MM-dd";

    /// Ngày hiện tại (cộng thêm số ngày giả lập khi test).
    public static DateTime Today => DateTime.Now.Date.AddDays(PlayerPrefs.GetInt(DebugOffsetKey, 0));

    private static bool TryGetLast(out DateTime last)
    {
        string raw = PlayerPrefs.GetString(LastClaimKey, string.Empty);
        return DateTime.TryParseExact(raw, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out last);
    }

    /// Số ngày đã nhận trong chu kỳ TRƯỚC lần nhận hôm nay (đã áp dụng luật bỏ lỡ / hết chu kỳ).
    private static int EffectiveStreak()
    {
        if (!TryGetLast(out DateTime last)) return 0;

        int streak = PlayerPrefs.GetInt(StreakKey, 0);
        int gap = (Today - last).Days;

        if (gap <= 0) return streak;                       // cùng ngày
        if (gap > 1) return 0;                             // bỏ lỡ
        return streak >= CycleLength ? 0 : streak;         // liền ngày: hết chu kỳ thì bắt đầu lại
    }

    public static bool CanClaim
    {
        get
        {
            if (!TryGetLast(out DateTime last)) return true;
            return (Today - last).Days >= 1;
        }
    }

    /// Số ô đã nhận (các ô 0..ClaimedDays-1 hiển thị là CLAIMED).
    public static int ClaimedDays => CanClaim ? EffectiveStreak() : PlayerPrefs.GetInt(StreakKey, 0);

    /// Ô của "hôm nay": chưa nhận thì là ô sắp nhận, nhận rồi thì là ô vừa nhận.
    public static int TodayIndex => CanClaim ? EffectiveStreak() : Mathf.Max(0, PlayerPrefs.GetInt(StreakKey, 0) - 1);

    public static int RewardFor(int dayIndex)
    {
        return Rewards[Mathf.Clamp(dayIndex, 0, Rewards.Length - 1)];
    }

    /// Nhận quà hôm nay. Trả về số coin nhận được (0 nếu hôm nay đã nhận rồi).
    public static int Claim()
    {
        if (!CanClaim) return 0;

        int index = EffectiveStreak();
        int reward = RewardFor(index);

        PlayerPrefs.SetInt(StreakKey, index + 1);
        PlayerPrefs.SetString(LastClaimKey, Today.ToString(DateFormat, CultureInfo.InvariantCulture));
        PlayerPrefs.Save();

        PlayerProfile.AddCoins(reward);
        return reward;
    }

    // ===== Dùng để test =====
    public static void DebugNextDay()
    {
        PlayerPrefs.SetInt(DebugOffsetKey, PlayerPrefs.GetInt(DebugOffsetKey, 0) + 1);
        PlayerPrefs.Save();
    }

    public static void DebugReset()
    {
        PlayerPrefs.DeleteKey(LastClaimKey);
        PlayerPrefs.DeleteKey(StreakKey);
        PlayerPrefs.DeleteKey(DebugOffsetKey);
        PlayerPrefs.Save();
    }
}
