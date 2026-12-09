using UnityEngine;
using UnityEngine.UI;

/// Chạy animation frame-by-frame cho Image (UI) hoặc SpriteRenderer (trong world).
/// Dùng cho coin xoay: gắn lên object có Image hoặc SpriteRenderer, kéo các frame coin_0..coin_6 vào.
public class UISpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] _frames;
    [SerializeField] private float _fps = 12f;
    [Tooltip("Dừng ở frame đầu (mặt trước) bao lâu sau mỗi vòng quay.")]
    [SerializeField] private float _holdSeconds = 0.8f;
    [SerializeField] private bool _unscaledTime = true;

    private Image _image;
    private SpriteRenderer _renderer;
    private float _time;

    private void Awake()
    {
        _image = GetComponent<Image>();
        _renderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable()
    {
        _time = 0f;
        Apply(0);
    }

    private void Update()
    {
        if (_frames == null || _frames.Length == 0 || _fps <= 0f) return;

        _time += _unscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        int holdFrames = Mathf.Max(0, Mathf.RoundToInt(_holdSeconds * _fps));
        int cycle = _frames.Length + holdFrames;
        int index = Mathf.FloorToInt(_time * _fps) % cycle;
        Apply(index < _frames.Length ? index : 0);
    }

    private void Apply(int index)
    {
        if (_frames == null || _frames.Length == 0) return;
        Sprite sprite = _frames[Mathf.Clamp(index, 0, _frames.Length - 1)];
        if (_image != null) _image.sprite = sprite;
        if (_renderer != null) _renderer.sprite = sprite;
    }
}
