using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Gắn lên object Button (dùng Sprite Swap).
/// Khi nút ở trạng thái Pressed thì icon con được dịch xuống theo.
[RequireComponent(typeof(Button))]
public class ButtonPressOffset : MonoBehaviour,
    IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RectTransform icon;                 // kéo object Icon (con) vào
    [SerializeField] private Vector2 pressedOffset = new Vector2(0f, -6f); // chỉnh cho khớp sprite pressed

    private Button button;
    private Vector2 startPos;
    private bool pointerDown, pointerInside;

    private void Awake()
    {
        button = GetComponent<Button>();
        if (icon != null) startPos = icon.anchoredPosition;
    }

    private void OnDisable() { pointerDown = pointerInside = false; Apply(); }

    public void OnPointerDown(PointerEventData e)  { pointerDown = true;  Apply(); }
    public void OnPointerUp(PointerEventData e)    { pointerDown = false; Apply(); }
    public void OnPointerEnter(PointerEventData e) { pointerInside = true;  Apply(); }
    public void OnPointerExit(PointerEventData e)  { pointerInside = false; Apply(); }

    private void Apply()
    {
        if (icon == null) return;
        bool pressed = button.interactable && pointerDown && pointerInside; // giống logic Pressed của Selectable
        icon.anchoredPosition = startPos + (pressed ? pressedOffset : Vector2.zero);
    }
}
