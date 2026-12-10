/// Số liệu của MỘT lượt chơi (reset mỗi lần vào scene Game).
/// PlayerProfile giữ tổng coin lâu dài, còn RunStats chỉ đếm coin nhặt được trong lượt này
/// để bảng Game Over hiện "COINS +N".
public static class RunStats
{
    public static int CoinsCollected { get; private set; }

    public static void Reset()
    {
        CoinsCollected = 0;
    }

    public static void AddCoins(int amount)
    {
        if (amount > 0) CoinsCollected += amount;
    }
}
