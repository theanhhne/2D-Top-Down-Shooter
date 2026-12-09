using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class ButtonSkin
{
    public Sprite normal;
    public Sprite hover;
    public Sprite pressed;
}

/// Một dòng nâng cấp: icon, tên, mô tả, thanh cấp (pips), chỉ số trước > sau, nút mua.
public class UpgradeRow : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _descText;
    [SerializeField] private TMP_Text _statText;
    [SerializeField] private Image[] _pips;
    [SerializeField] private Button _buyButton;
    [SerializeField] private Image _buyImage;
    [SerializeField] private TMP_Text _costText;
    [SerializeField] private GameObject _coinIcon;

    [Header("Pixel art")]
    [Tooltip("Mỗi pixel của sprite 1x hiển thị thành bao nhiêu pixel canvas (nguyên số để không bị méo pixel).")]
    [SerializeField] private float _iconScale = 4f;

    [Header("Pip (ô cấp) - nếu gán sprite thì đổi sprite, không thì đổi màu")]
    [SerializeField] private Sprite _pipOnSprite;
    [SerializeField] private Sprite _pipOffSprite;

    [Header("Màu (bảng màu ui_sprites_pixel)")]
    [SerializeField] private Color _pipFilled = new Color32(0xF5, 0xD9, 0x0A, 255);
    [SerializeField] private Color _pipEmpty = new Color32(0x1C, 0x13, 0x10, 255);
    [SerializeField] private Color _statNormal = new Color32(0xFF, 0xF4, 0xE6, 255);
    [SerializeField] private Color _statMax = new Color32(0xF5, 0xD9, 0x0A, 255);

    private UpgradeDefinition _definition;
    private UpgradeScreen _screen;
    private Coroutine _punch;

    public void Bind(UpgradeDefinition definition, UpgradeScreen screen)
    {
        _definition = definition;
        _screen = screen;

        if (_icon != null)
        {
            _icon.sprite = definition.icon;
            if (definition.icon != null)
            {
                _icon.SetNativeSize();
                _icon.rectTransform.sizeDelta *= _iconScale;
            }
        }
        if (_nameText != null) _nameText.text = definition.displayName;
        if (_descText != null) _descText.text = definition.description;

        if (_buyButton != null)
        {
            _buyButton.onClick.RemoveAllListeners();
            _buyButton.onClick.AddListener(OnBuyClicked);
        }
    }

    private void OnDisable()
    {
        _punch = null;
        transform.localScale = Vector3.one;
    }

    private void OnBuyClicked()
    {
        if (_screen != null && _definition != null)
            _screen.TryBuy(_definition, this);
    }

    public void Refresh(int coins)
    {
        if (_definition == null) return;

        int level = Mathf.Clamp(PlayerProfile.GetLevel(_definition.id), 0, _definition.maxLevel);
        bool maxed = level >= _definition.maxLevel;

        if (_pips != null)
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                if (_pips[i] == null) continue;
                _pips[i].gameObject.SetActive(i < _definition.maxLevel);
                bool filled = i < level;
                if (_pipOnSprite != null && _pipOffSprite != null)
                {
                    _pips[i].sprite = filled ? _pipOnSprite : _pipOffSprite;
                    _pips[i].color = Color.white;
                }
                else
                {
                    _pips[i].color = filled ? _pipFilled : _pipEmpty;
                }
            }
        }

        if (_statText != null)
        {
            _statText.text = maxed
                ? _definition.FormatValue(level) + "\nMAX"
                : _definition.FormatValue(level) + "\n> " + _definition.FormatValue(level + 1);
            _statText.color = maxed ? _statMax : _statNormal;
        }

        if (_buyButton == null || _buyImage == null || _screen == null) return;

        if (maxed)
        {
            ApplySkin(_screen.SkinMaxed);
            _buyButton.interactable = false;
            if (_costText != null) _costText.text = "MAX";
            if (_coinIcon != null) _coinIcon.SetActive(false);
        }
        else
        {
            int cost = _definition.GetCost(level);
            ApplySkin(coins >= cost ? _screen.SkinAvailable : _screen.SkinUnaffordable);
            _buyButton.interactable = true;
            if (_costText != null) _costText.text = cost.ToString();
            if (_coinIcon != null) _coinIcon.SetActive(true);
        }
    }

    private void ApplySkin(ButtonSkin skin)
    {
        if (skin == null || skin.normal == null) return;
        _buyImage.sprite = skin.normal;
        _buyButton.spriteState = new SpriteState
        {
            highlightedSprite = skin.hover != null ? skin.hover : skin.normal,
            selectedSprite = skin.hover != null ? skin.hover : skin.normal,
            pressedSprite = skin.pressed != null ? skin.pressed : skin.normal,
            disabledSprite = skin.normal
        };
    }

    public void Punch()
    {
        if (!isActiveAndEnabled) return;
        if (_punch != null) StopCoroutine(_punch);
        _punch = StartCoroutine(PunchRoutine());
    }

    private IEnumerator PunchRoutine()
    {
        const float duration = 0.18f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
            transform.localScale = Vector3.one * (1f + 0.04f * k);
            yield return null;
        }
        transform.localScale = Vector3.one;
        _punch = null;
    }
}
