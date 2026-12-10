using UnityEngine;

public class GameManager : MonoBehaviour
{
    /// true khi người chơi đã chết (PauseMenu dùng để chặn bật pause).
    public static bool IsGameOver { get; private set; }

    [Tooltip("Chờ bao lâu sau khi chết thì hiện bảng Game Over (để animation chết kịp chạy)")]
    [SerializeField]
    private float _timeToWaitBeforeExit = 1.5f;   // giữ tên cũ để không mất giá trị đã serialize

    [SerializeField]
    private SceneController _sceneController;

    [Header("Game Over")]
    [SerializeField] private GameOverUI _gameOverUI;
    [Range(0f, 1f)]
    [SerializeField] private float _musicDuckOnDeath = 0.25f;
    [SerializeField] private float _duckDuration = 0.5f;

    private void Awake()
    {
        IsGameOver = false;
        RunStats.Reset();   // coin nhặt trong lượt mới bắt đầu từ 0
    }

    // Đã được nối sẵn vào HealthController.OnDied của Player trong scene -> không cần nối lại
    public void OnPlayerDied()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        // Hạ nhỏ nhạc nền ngay lúc chết, tiếng chết / stinger sẽ nổi lên rõ hơn
        MusicManager music = MusicManager.Instance;
        if (music != null)
            music.SetDuck(_musicDuckOnDeath, _duckDuration);

        Invoke(nameof(EndGame), _timeToWaitBeforeExit);
    }

    private void EndGame()
    {
        if (_gameOverUI != null)
            _gameOverUI.Show();
        else if (_sceneController != null)
            _sceneController.LoadScene("Main Menu"); // hành vi cũ nếu chưa gán UI
    }
}