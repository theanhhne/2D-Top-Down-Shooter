using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

/// Quản lý nhạc nền xuyên scene (DontDestroyOnLoad) bằng FMOD.
/// - Crossfade equal-power giữa 2 bài (không bị tụt âm lượng ở giữa).
/// - Cùng 1 bài ở scene sau (vd Game -> Game khi Retry) thì KHÔNG phát lại từ đầu.
/// - Duck: hạ nhỏ nhạc nền (dùng lúc Game Over).
/// Chạy bằng Time.unscaledDeltaTime nên vẫn mượt khi Time.timeScale = 0.
public class MusicManager : MonoBehaviour
{
    private class Track
    {
        public EventInstance Instance;
        public FMOD.GUID Guid;
        public float Volume;          // 0..1 tuyến tính
        public float Target;
        public float Speed;           // volume / giây
        public bool StopWhenSilent;
    }

    private static MusicManager _instance;
    private static bool _quitting;

    public static MusicManager Instance
    {
        get
        {
            if (_instance == null && !_quitting)
            {
                var go = new GameObject("[MusicManager]");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<MusicManager>();
            }
            return _instance;
        }
    }

    public string IntensityParameter = "Intensity";

    private readonly List<Track> _tracks = new List<Track>();
    private Track _current;

    private float _duck = 1f;
    private float _duckTarget = 1f;
    private float _duckSpeed = 1000f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _quitting = false;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    // ------------------------------------------------------------------
    // API
    // ------------------------------------------------------------------

    /// Phát nhạc. Nếu đang có nhạc khác -> crossfade. Nếu cùng bài -> giữ nguyên.
    public void Play(EventReference ev, float fadeIn = 1.5f, float crossfade = 1.5f)
    {
        if (ev.IsNull) return;

        // Mỗi lần vào scene mới, trả âm lượng (đã duck) về bình thường
        SetDuck(1f, fadeIn);

        if (_current != null && _current.Target > 0f && SameGuid(_current.Guid, ev.Guid))
            return;

        if (_current != null)
            BeginFade(_current, 0f, crossfade, true);

        EventInstance inst = RuntimeManager.CreateInstance(ev);
        inst.setVolume(0f);
        inst.start();

        var track = new Track
        {
            Instance = inst,
            Guid = ev.Guid,
            Volume = fadeIn > 0f ? 0f : 1f,
            Target = 1f,
            Speed = SpeedFor(fadeIn),
            StopWhenSilent = false
        };

        _tracks.Add(track);
        _current = track;
    }

    /// Fade out bài hiện tại rồi dừng hẳn.
    public void FadeOut(float duration = 1f)
    {
        if (_current == null) return;
        BeginFade(_current, 0f, duration, true);
        _current = null;
    }

    /// multiplier 0..1: hạ âm lượng nhạc nền (1 = bình thường).
    public void SetDuck(float multiplier, float duration = 0.5f)
    {
        _duckTarget = Mathf.Clamp01(multiplier);
        _duckSpeed = SpeedFor(duration);
    }

    public void SetIntensity(float value)
    {
        if (_current != null && _current.Instance.isValid())
            _current.Instance.setParameterByName(IntensityParameter, value);
    }

    // ------------------------------------------------------------------
    // Nội bộ
    // ------------------------------------------------------------------

    private void Update()
    {
        // Chặn dt quá lớn (lúc load scene hay giật) để volume không nhảy vọt
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

        _duck = Mathf.MoveTowards(_duck, _duckTarget, _duckSpeed * dt);

        for (int i = _tracks.Count - 1; i >= 0; i--)
        {
            Track t = _tracks[i];
            t.Volume = Mathf.MoveTowards(t.Volume, t.Target, t.Speed * dt);

            if (t.Instance.isValid())
            {
                // sin(v * 90°): cặp fade-in / fade-out luôn có tổng công suất ~ không đổi
                float gain = Mathf.Sin(t.Volume * Mathf.PI * 0.5f);
                t.Instance.setVolume(gain * _duck);
            }

            if (t.StopWhenSilent && t.Volume <= 0f)
            {
                Kill(t);
                _tracks.RemoveAt(i);
            }
        }
    }

    private static void BeginFade(Track t, float target, float duration, bool stopWhenSilent)
    {
        t.Target = target;
        t.Speed = SpeedFor(duration);
        t.StopWhenSilent = stopWhenSilent;
    }

    private static float SpeedFor(float duration)
    {
        return duration > 0.0001f ? 1f / duration : 1000f;
    }

    private static bool SameGuid(FMOD.GUID a, FMOD.GUID b)
    {
        return a.Data1 == b.Data1 && a.Data2 == b.Data2 &&
               a.Data3 == b.Data3 && a.Data4 == b.Data4;
    }

    private static void Kill(Track t)
    {
        if (!t.Instance.isValid()) return;
        t.Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        t.Instance.release();
    }

    private void OnApplicationQuit()
    {
        _quitting = true;
    }

    private void OnDestroy()
    {
        if (_instance != this) return;
        foreach (var t in _tracks) Kill(t);
        _tracks.Clear();
        _instance = null;
    }
}
