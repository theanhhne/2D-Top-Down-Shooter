using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Crosshair thay con trỏ chuột hệ thống trong Game.
// Gắn lên một UI Image nằm trong Canvas (Screen Space - Overlay), đặt cuối danh sách con để vẽ đè lên mọi UI khác.
public class CrosshairCursor : MonoBehaviour
{
    [SerializeField] private PlayerShoot _playerShoot;
    [SerializeField] private Image _image;
    [SerializeField] private Sprite _normalSprite;
    [SerializeField] private Sprite _emptySprite;

    [Header("Nảy khi bắn")]
    [SerializeField] private float _shootPunchScale = 1.25f;
    [SerializeField] private float _punchRecoverSpeed = 12f;

    private RectTransform _rect;
    private float _currentScale = 1f;
    private bool _wasEmpty;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        if (_image == null) _image = GetComponent<Image>();
        if (_playerShoot == null) _playerShoot = FindFirstObjectByType<PlayerShoot>();
        // Crosshair không được chặn click lên nút UI
        if (_image != null) _image.raycastTarget = false;
    }

    private void OnDisable()
    {
        // Luôn trả con trỏ hệ thống khi rời scene hoặc tắt object
        Cursor.visible = true;
    }

    private void Update()
    {
        // Khi pause (timeScale = 0) thì hiện con trỏ thật để bấm nút, ẩn crosshair
        bool paused = Time.timeScale <= 0f;
        Cursor.visible = paused;
        if (_image != null) _image.enabled = !paused;
        if (paused) return;

        if (Mouse.current != null)
        {
            // Canvas Overlay: position của RectTransform chính là toạ độ pixel màn hình (pivot nên đặt 0.5, 0.5)
            _rect.position = Mouse.current.position.ReadValue();
        }

        // Đổi sprite khi hết đạn / có đạn trở lại
        bool isEmpty = _playerShoot != null && !_playerShoot.HasAmmo;
        if (isEmpty != _wasEmpty)
        {
            _wasEmpty = isEmpty;
            Sprite target = isEmpty ? _emptySprite : _normalSprite;
            if (_image != null && target != null) _image.sprite = target;
        }

        // Nảy nhẹ khi bấm bắn rồi trả về 1
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !isEmpty)
        {
            _currentScale = _shootPunchScale;
        }
        _currentScale = Mathf.MoveTowards(_currentScale, 1f, _punchRecoverSpeed * Time.unscaledDeltaTime);
        _rect.localScale = Vector3.one * _currentScale;
    }
}
