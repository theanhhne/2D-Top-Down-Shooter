using FMODUnity;
using UnityEngine;
using UnityEngine.UI;

/// Gắn lên object có Button. Bấm nút thì phát event FMOD đã chọn.
[RequireComponent(typeof(Button))]
public class ButtonClickSFX : MonoBehaviour
{
    [Header("FMOD")]
    [SerializeField] private EventReference clickEvent; // event:/UI/ButtonClick (2D)

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        button.onClick.AddListener(PlayClick);
    }

    private void OnDisable()
    {
        button.onClick.RemoveListener(PlayClick);
    }

    private void PlayClick()
    {
        if (clickEvent.IsNull)
        {
            Debug.LogWarning("ButtonClickSFX: chưa chọn Click Event trên " + name, this);
            return;
        }

        RuntimeManager.PlayOneShot(clickEvent);
    }
}