using UnityEngine;

/// Gắn cùng object có Collectable. Khi người chơi chạm vào, cộng coin vào PlayerProfile
/// và ghi nhận vào RunStats (để bảng Game Over hiện số coin nhặt trong lượt này).
public class CoinCollectableBehaviour : MonoBehaviour, ICollectableBehaviour
{
    [SerializeField]
    private int _value = 1;

    public void OnCollected(GameObject player)
    {
        PlayerProfile.AddCoins(_value);
        RunStats.AddCoins(_value);
    }
}