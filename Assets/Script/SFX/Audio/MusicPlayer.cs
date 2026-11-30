using FMOD.Studio;
using FMODUnity;
using UnityEngine;

/// Phát background music bằng FMOD. Đặt 1 object trong mỗi scene (Main Menu, Game).
/// Muốn nhạc đổi theo wave / boss: tạo parameter "Intensity" trong FMOD Studio rồi gọi SetIntensity.
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    [SerializeField] private EventReference musicEvent;
    [SerializeField] private string intensityParameter = "Intensity";

    private EventInstance instance;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (musicEvent.IsNull) return;
        instance = RuntimeManager.CreateInstance(musicEvent);
        instance.start();
    }

    // Có thể nối thẳng vào UnityEvent (WaveUI...) trong Inspector
    public void SetIntensity(float value)
    {
        if (instance.isValid())
            instance.setParameterByName(intensityParameter, value);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;

        if (instance.isValid())
        {
            instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            instance.release();
        }
    }
}
