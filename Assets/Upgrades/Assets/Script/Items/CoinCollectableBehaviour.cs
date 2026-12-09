using UnityEngine;

/// Gắn cùng object có Collectable. Khi người chơi chạm vào, cộng coin vào PlayerProfile.
public class CoinCollectableBehaviour : MonoBehaviour, ICollectableBehaviour
{
    [SerializeField]
    private int _value = 1;

    public void OnCollected(GameObject player)
    {
        PlayerProfile.AddCoins(_value);
    }
}
