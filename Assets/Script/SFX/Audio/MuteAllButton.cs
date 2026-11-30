using UnityEngine;
using UnityEngine.UI;

/// Gắn lên Button "tắt tất cả âm thanh". Bấm để mute / unmute bus Master.
/// Icon con đổi giữa 2 sprite: loa có tiếng và loa bị gạch.
[RequireComponent(typeof(Button))]
public class MuteAllButton : MonoBehaviour
{
    [SerializeField] private Image icon;            // Image CON chứa icon loa (không phải Image nền của nút)
    [SerializeField] private Sprite soundOnSprite;  // icon_master
    [SerializeField] private Sprite soundOffSprite; // icon_master_muted

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (icon == null)
            Debug.LogWarning("MuteAllButton: chưa gán ô Icon (kéo object con 'Image' vào).", this);
        else if (icon.gameObject == gameObject)
            Debug.LogWarning("MuteAllButton: ô Icon đang trỏ vào chính nút. Phải là Image con chứa hình loa.", this);
    }

    private void OnEnable()
    {
        button.onClick.AddListener(Toggle);
        Refresh();
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(Toggle);
    }

    private void Toggle()
    {
        bool newState = !GameVolume.IsMuted;
        GameVolume.SetMuted(newState);
        Debug.Log($"MuteAllButton: đã bấm, muted = {newState}");
        Refresh();
    }

    private void Refresh()
    {
        if (icon != null)
            icon.sprite = GameVolume.IsMuted ? soundOffSprite : soundOnSprite;
    }
}