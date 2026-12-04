using System.Collections;
using FMODUnity;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// Gắn lên GameOverPanel (nên để panel TẮT sẵn trong Inspector).
/// GameManager gọi Show() sau khi người chơi chết.
public class GameOverUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private CanvasGroup canvasGroup;     // CanvasGroup trên chính GameOverPanel
    [SerializeField] private RectTransform window;        // khung giữa (để hiệu ứng "pop")
    [SerializeField] private float fadeDuration = 0.6f;

    [Header("Texts")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text bestText;
    [SerializeField] private GameObject newBestBadge;     // chữ/ảnh "NEW BEST!" (tuỳ chọn)
    [SerializeField] private float countDuration = 0.9f;

    [Header("Buttons")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button menuButton;

    [Header("Scene")]
    [SerializeField] private SceneController sceneController;
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField] private string menuSceneName = "Main Menu";

    [Header("Dữ liệu")]
    [SerializeField] private ScoreController scoreController;
    [SerializeField] private WaveManager waveManager;

    [Header("Ẩn khi hiện Game Over (HUD, nút pause...)")]
    [SerializeField] private GameObject[] hideOnShow;

    [Header("Âm thanh (tuỳ chọn)")]
    [SerializeField] private EventReference gameOverStinger;   // event:/SFX/GameOver

    private const string BestScoreKey = "best_score";
    private bool _busy;

    private void Awake()
    {
        // Awake chạy ở lần SetActive(true) đầu tiên, trước khi Show() bắt đầu coroutine
        if (retryButton != null) retryButton.onClick.AddListener(() => GoTo(gameSceneName));
        if (menuButton != null) menuButton.onClick.AddListener(() => GoTo(menuSceneName));

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }
    }

    public void Show()
    {
        gameObject.SetActive(true);

        foreach (GameObject go in hideOnShow)
            if (go != null) go.SetActive(false);

        int score = scoreController != null ? scoreController.Score : 0;
        int wave = waveManager != null ? waveManager.CurrentWave : 1;

        int best = PlayerPrefs.GetInt(BestScoreKey, 0);
        bool isNewBest = score > best;
        if (isNewBest)
        {
            best = score;
            PlayerPrefs.SetInt(BestScoreKey, best);
            PlayerPrefs.Save();
        }

        if (!gameOverStinger.IsNull)
            RuntimeManager.PlayOneShot(gameOverStinger);

        StartCoroutine(ShowRoutine(score, wave, best, isNewBest));
    }

    private IEnumerator ShowRoutine(int score, int wave, int best, bool isNewBest)
    {
        if (scoreText != null) scoreText.text = "0";
        if (waveText != null) waveText.text = $"Wave {wave}";
        if (bestText != null) bestText.text = $"Best: {best}";
        if (newBestBadge != null) newBestBadge.SetActive(false);

        canvasGroup.blocksRaycasts = true;   // chặn click xuyên xuống game

        // 1) Fade in + pop (dùng unscaled time nên không phụ thuộc timeScale)
        Vector3 baseScale = window != null ? window.localScale : Vector3.one;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / fadeDuration);
            canvasGroup.alpha = p;
            if (window != null) window.localScale = baseScale * Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(p));
            yield return null;
        }
        canvasGroup.alpha = 1f;
        if (window != null) window.localScale = baseScale;

        // 2) Đếm điểm chạy lên
        if (scoreText != null)
        {
            t = 0f;
            while (t < countDuration)
            {
                t += Time.unscaledDeltaTime;
                float p = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / countDuration), 3f); // ease-out
                scoreText.text = Mathf.RoundToInt(score * p).ToString();
                yield return null;
            }
            scoreText.text = score.ToString();
        }

        if (newBestBadge != null) newBestBadge.SetActive(isNewBest);

        canvasGroup.interactable = true;

        // 3) Đóng băng game (zombie đứng im) - nút vẫn bấm được vì UI dùng unscaled time
        Time.timeScale = 0f;
    }

    private void GoTo(string sceneName)
    {
        if (_busy) return;
        _busy = true;

        canvasGroup.interactable = false;
        Time.timeScale = 1f;   // BẮT BUỘC trả lại, nếu không Main Menu sẽ bị đứng

        if (sceneController != null)
            sceneController.LoadScene(sceneName);   // có fade; nhạc được MusicManager crossfade
        else
            SceneManager.LoadScene(sceneName);
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
