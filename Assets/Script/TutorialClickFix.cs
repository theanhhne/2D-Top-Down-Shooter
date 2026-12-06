using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// Gắn lên object TurtorialPanel (cùng chỗ với TutorialManager).
///
/// 1) Tự tắt Raycast Target của mọi Graphic KHÔNG thuộc về một nút (Title, Text, Image nền...)
///    để chúng không thể chặn click lên Skip/Next.
/// 2) In ra Console: EventSystem có tồn tại không, nút nào nhận click,
///    và object UI nào đang nằm trên cùng dưới con trỏ mỗi khi bấm chuột trái.
///
/// Debug xong thì có thể xóa script này.
public class TutorialClickFix : MonoBehaviour
{
    private readonly List<RaycastResult> _hits = new List<RaycastResult>();

    private void Start()
    {
        int disabled = 0;
        foreach (Graphic g in GetComponentsInChildren<Graphic>(true))
        {
            // Graphic nằm trong một nút (ảnh nút, chữ trên nút) thì giữ nguyên
            if (g.GetComponentInParent<Selectable>(true) != null) continue;

            if (g.raycastTarget)
            {
                g.raycastTarget = false;
                disabled++;
            }
        }
        Debug.Log("[TutorialClickFix] Đã tắt Raycast Target của " + disabled + " object không phải nút.");

        foreach (Button b in GetComponentsInChildren<Button>(true))
        {
            Button captured = b;
            captured.onClick.AddListener(
                () => Debug.Log("[TutorialClickFix] Nút '" + captured.name + "' đã nhận được click."));
        }

        if (EventSystem.current == null)
        {
            Debug.LogError("[TutorialClickFix] KHÔNG có EventSystem nào trong scene -> UI không nhận chuột!");
        }
        else
        {
            BaseInputModule module = EventSystem.current.GetComponent<BaseInputModule>();
            Debug.Log("[TutorialClickFix] EventSystem OK, input module: " +
                      (module != null ? module.GetType().Name : "KHÔNG CÓ"));
        }
    }

    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
        if (EventSystem.current == null) return;

        var data = new PointerEventData(EventSystem.current)
        {
            position = Mouse.current.position.ReadValue()
        };

        _hits.Clear();
        EventSystem.current.RaycastAll(data, _hits);

        string log = "[TutorialClickFix] Click tại " + data.position + " -> ";
        if (_hits.Count == 0)
        {
            log += "không trúng UI nào.";
        }
        else
        {
            log += "trên cùng: '" + _hits[0].gameObject.name + "'";
            for (int i = 1; i < _hits.Count && i < 4; i++)
                log += ", rồi '" + _hits[i].gameObject.name + "'";
        }

        Debug.Log(log);
    }
}
