using FMODUnity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Gắn lên UI Slider (Min 0, Max 1). Chọn kênh Master / Music / SFX.
/// Dùng được cả khi pause (Time.timeScale = 0) vì UI Slider không phụ thuộc timeScale.
[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour, IPointerUpHandler
{
    public enum Channel { Master, Music, SFX }

    [SerializeField] private Channel channel = Channel.Master;

    [Header("Tiếng thử khi nhả chuột (tuỳ chọn, hợp cho SFX)")]
    [SerializeField] private EventReference previewSound;

    private Slider slider;

    private string BusPath => channel switch
    {
        Channel.Music => GameVolume.MusicBus,
        Channel.SFX   => GameVolume.SfxBus,
        _             => GameVolume.MasterBus,
    };

    private void Awake()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
    }

    private void OnEnable()
    {
        // Hiện đúng giá trị đã lưu mỗi lần mở panel, không kích hoạt onValueChanged
        slider.SetValueWithoutNotify(GameVolume.Load(BusPath));
        slider.onValueChanged.AddListener(OnValueChanged);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(OnValueChanged);
    }

    private void OnValueChanged(float value)
    {
        GameVolume.Set(BusPath, value);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!previewSound.IsNull)
            RuntimeManager.PlayOneShot(previewSound);
    }
}
