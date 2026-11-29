using UnityEngine;
using UnityEngine.UI;

// Viền đỏ toàn màn hình: nhấp nháy chậm khi máu thấp, flash mạnh một nhịp khi bị trúng đòn.
// Gắn lên một UI Image phủ kín Canvas (Stretch), Source Image = vignette_red.
public class DamageVignette : MonoBehaviour
{
    [SerializeField] private HealthController _health;
    [SerializeField] private Image _image;

    [Header("Máu thấp")]
    [SerializeField, Range(0f, 1f)] private float _lowHealthThreshold = 0.3f;
    [SerializeField, Range(0f, 1f)] private float _lowHealthAlpha = 0.45f;
    [SerializeField] private float _pulseSpeed = 4f;

    [Header("Bị trúng đòn")]
    [SerializeField, Range(0f, 1f)] private float _hitFlashAlpha = 0.7f;
    [SerializeField] private float _hitFlashFadeSpeed = 2.5f;

    private float _flash;

    private void Awake()
    {
        if (_image == null) _image = GetComponent<Image>();
        // Vignette không được chặn click lên nút UI
        if (_image != null) _image.raycastTarget = false;

        if (_health == null)
        {
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player != null) _health = player.GetComponent<HealthController>();
        }
        SetAlpha(0f);
    }

    private void OnEnable()
    {
        if (_health != null) _health.OnDamaged.AddListener(OnHit);
    }

    private void OnDisable()
    {
        if (_health != null) _health.OnDamaged.RemoveListener(OnHit);
        _flash = 0f;
        if (_image != null) SetAlpha(0f);
    }

    private void OnHit()
    {
        _flash = _hitFlashAlpha;
    }

    private void Update()
    {
        // unscaled để vẫn chạy mượt khi hit-stop làm timeScale giảm
        float dt = Time.unscaledDeltaTime;
        _flash = Mathf.MoveTowards(_flash, 0f, _hitFlashFadeSpeed * dt);

        float low = 0f;
        if (_health != null)
        {
            float hp = _health.RemainingHealthPercentage;
            if (hp > 0f && hp <= _lowHealthThreshold)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _pulseSpeed);
                low = Mathf.Lerp(_lowHealthAlpha * 0.5f, _lowHealthAlpha, pulse);
            }
        }

        SetAlpha(Mathf.Max(_flash, low));
    }

    private void SetAlpha(float a)
    {
        Color c = _image.color;
        c.a = a;
        _image.color = c;
    }
}
