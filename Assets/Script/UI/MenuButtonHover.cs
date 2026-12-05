using UnityEngine;
using UnityEngine.EventSystems;

/// Gắn lên mỗi nút menu (Play, Exit).
/// Khi chuột chỉ vào: hiện mũi tên phía trước và phóng to nút.
/// Khi chuột rời đi: ẩn mũi tên và thu nút về cỡ cũ.
public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Mũi tên (object con của nút)")]
    [SerializeField] private RectTransform arrow;
    [SerializeField] private float bobAmount = 6f;   // biên độ mũi tên nhún qua lại
    [SerializeField] private float bobSpeed = 8f;

    [Header("Phóng to")]
    [SerializeField] private float hoverScale = 1.15f;
    [SerializeField] private float smoothSpeed = 14f;

    private Vector3 _baseScale;
    private Vector3 _targetScale;
    private Vector2 _arrowStartPos;
    private bool _hovered;

    private void Awake()
    {
        _baseScale = transform.localScale;
        _targetScale = _baseScale;

        if (arrow != null)
        {
            _arrowStartPos = arrow.anchoredPosition;
            arrow.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        _hovered = false;
        _targetScale = _baseScale;
        transform.localScale = _baseScale;
        if (arrow != null) arrow.gameObject.SetActive(false);
    }

    private void Update()
    {
        // Dùng unscaledDeltaTime để vẫn chạy khi Time.timeScale = 0
        float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, _targetScale, t);

        if (_hovered && arrow != null)
        {
            float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobAmount;
            arrow.anchoredPosition = _arrowStartPos + new Vector2(bob, 0f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => SetHover(true);
    public void OnPointerExit(PointerEventData eventData) => SetHover(false);

    private void SetHover(bool on)
    {
        _hovered = on;
        _targetScale = on ? _baseScale * hoverScale : _baseScale;

        if (arrow != null)
        {
            arrow.gameObject.SetActive(on);
            if (on) arrow.anchoredPosition = _arrowStartPos;
        }
    }
}
