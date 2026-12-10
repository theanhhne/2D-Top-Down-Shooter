using UnityEngine;
using UnityEngine.InputSystem;

/// Mở / đóng màn Settings ở Main Menu.
/// Gắn lên Canvas (luôn active) để Esc vẫn hoạt động khi Menu Panel bị ẩn.
/// Slider Music / SFX bên trong là VolumeSlider, tự đọc và lưu âm lượng qua GameVolume,
/// nên script này không phải xử lý âm thanh.
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private GameObject settingsPanel;

    private void Awake()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    private void Update()
    {
        if (settingsPanel != null && settingsPanel.activeSelf &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    public void Open()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void Close()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }
}