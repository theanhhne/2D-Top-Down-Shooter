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
    [Tooltip("Bật: tắt hẳn nhạc nền (fade out) khi game over. Tắt: chỉ hạ nhỏ nhạc như trước.")]
    [SerializeField] private bool _stopMusicOnGameOver = true;
    [SerializeField] private float _musicFadeOutDuration = 1f;
    [Range(0f, 1f)]
    [SerializeField] private float _musicDuckOnDeath = 0.25f;   // chỉ dùng khi tắt _stopMusicOnGameOver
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

        // Cắt sạch tiếng zombie / mob đang phát (kể cả tiếng đã bắt đầu trước lúc chết)
        EnemyAudio.StopAll();

        // Tắt nhạc nền ngay lúc chết để tiếng chết / stinger Game Over nổi lên rõ.
        // Retry hay về Main Menu thì MusicPlayer của scene mới tự phát lại nhạc.
        MusicManager music = MusicManager.Instance;
        if (music != null)
        {
            if (_stopMusicOnGameOver)
                music.FadeOut(_musicFadeOutDuration);
            else
                music.SetDuck(_musicDuckOnDeath, _duckDuration);
        }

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