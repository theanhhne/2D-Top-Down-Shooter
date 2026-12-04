using System.Collections;
using FMODUnity;
using UnityEngine;

/// Đặt 1 object có component này trong MỖI scene (Main Menu, Game) và chọn bài nhạc của scene đó.
/// Nó chỉ "báo" cho MusicManager (persistent) biết bài nào cần phát; MusicManager lo crossfade.
/// Giữ nguyên tên field cũ (musicEvent, intensityParameter) nên scene Game không bị mất dữ liệu.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    [SerializeField] private EventReference musicEvent;
    [SerializeField] private string intensityParameter = "Intensity";

    [Header("Chuyển nhạc")]
    [Tooltip("Thời gian nhạc scene này fade-in (giây)")]
    [SerializeField] private float fadeInDuration = 1.5f;
    [Tooltip("Thời gian bài nhạc scene trước fade-out (giây)")]
    [SerializeField] private float crossfadeDuration = 1.5f;

    private void Awake()
    {
        Instance = this;
    }

    private IEnumerator Start()
    {
        if (musicEvent.IsNull) yield break;

        // Chờ FMOD load xong bank, tránh lỗi event not found khi vào scene quá sớm
        while (!RuntimeManager.HaveAllBanksLoaded)
            yield return null;

        MusicManager manager = MusicManager.Instance;
        if (manager == null) yield break;

        manager.IntensityParameter = intensityParameter;
        manager.Play(musicEvent, fadeInDuration, crossfadeDuration);
    }

    // Vẫn nối được vào UnityEvent (WaveUI...) trong Inspector như trước
    public void SetIntensity(float value)
    {
        MusicManager manager = MusicManager.Instance;
        if (manager != null) manager.SetIntensity(value);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        // KHÔNG stop nhạc ở đây: MusicManager sẽ crossfade sang bài của scene mới.
    }
}