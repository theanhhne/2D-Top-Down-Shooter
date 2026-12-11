using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// Pop-up điểm danh 7 ngày ở Main Menu. Tự mở khi vào menu nếu hôm nay chưa nhận;
/// nút DAILY (có chấm đỏ khi còn quà) để mở lại bất cứ lúc nào.
/// Dựng sẵn bằng menu Tools/UI/Build Daily Login Popup.
public class DailyLoginPopupUI : MonoBehaviour
{
    [Serializable]
    public class DayCard
    {
        public RectTransform root;
        public Image background;
        public TMP_Text dayText;
        public Image icon;
        public TMP_Text amountText;
        public TMP_Text statusText;
    }

    [Header("Panel (object con, TẮT sẵn)")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform window;

    [Header("Nội dung")]
    [SerializeField] private DayCard[] cards;
    [SerializeField] private TMP_Text subtitleText;
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private RectTransform coinBox;
    [SerializeField] private TMP_Text rewardFloatText;

    [Header("Nút")]
    [SerializeField] private Button claimButton;
    [SerializeField] private Image claimImage;
    [SerializeField] private TMP_Text claimLabel;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject notifyDot;

    [Header("Skin ô ngày")]
    [SerializeField] private Sprite cardNormal;
    [SerializeField] private Sprite cardToday;

    [Header("Skin nút CLAIM (đỏ) / đã nhận (tối)")]
    [SerializeField] private Sprite claimNormal;
    [SerializeField] private Sprite claimHover;
    [SerializeField] private Sprite claimPressed;
    [SerializeField] private Sprite doneNormal;

    [Header("Màu chữ")]
    [SerializeField] private Color textNormal = new Color32(0xFF, 0xF4, 0xE6, 255);
    [SerializeField] private Color textToday = new Color32(0x2A, 0x1D, 0x18, 255);
    [SerializeField] private Color textMuted = new Color32(0xB9, 0xA5, 0x8F, 255);
    [SerializeField] private Color amountNormal = new Color32(0xF5, 0xD9, 0x0A, 255);

    [Header("Cài đặt")]
    [SerializeField] private bool autoOpenOnStart = true;
    [SerializeField] private float fadeDuration = 0.15f;
    [SerializeField] private float popDuration = 0.25f;

    private Coroutine _openAnim;
    private bool _fxPlaying;

    private void Awake()
    {
        if (claimButton != null) claimButton.onClick.AddListener(Claim);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (openButton != null) openButton.onClick.AddListener(Open);
        if (overlay != null) overlay.SetActive(false);
        if (rewardFloatText != null) rewardFloatText.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        PlayerProfile.OnChanged += RefreshCoins;
    }

    private void OnDisable()
    {
        PlayerProfile.OnChanged -= RefreshCoins;
    }

    private void Start()
    {
        RefreshAll();
        if (autoOpenOnStart && DailyLogin.CanClaim) Open();
    }

    private void Update()
    {
        if (overlay == null || !overlay.activeSelf) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        if (_fxPlaying || cards == null) return;

        // Ô "hôm nay" đập nhẹ để thu hút mắt khi còn quà chưa nhận
        int pulse = DailyLogin.CanClaim ? DailyLogin.TodayIndex : -1;
        float s = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 5f);
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i].root != null)
                cards[i].root.localScale = Vector3.one * (i == pulse ? s : 1f);
        }
    }

    public void Open()
    {
        if (overlay == null) return;

        RefreshAll();
        transform.SetAsLastSibling();
        overlay.SetActive(true);

        if (_openAnim != null) StopCoroutine(_openAnim);
        _openAnim = StartCoroutine(PlayOpen());
    }

    public void Close()
    {
        if (_openAnim != null) { StopCoroutine(_openAnim); _openAnim = null; }
        if (overlay != null) overlay.SetActive(false);
        RefreshDot();
    }

    private void Claim()
    {
        int reward = DailyLogin.Claim();
        if (reward <= 0) return;

        RefreshAll();
        StartCoroutine(ClaimFx(DailyLogin.TodayIndex, reward));
    }

    // ===================== Hiển thị =====================

    private void RefreshAll()
    {
        bool canClaim = DailyLogin.CanClaim;
        int claimed = DailyLogin.ClaimedDays;
        int today = DailyLogin.TodayIndex;

        if (cards != null)
        {
            for (int i = 0; i < cards.Length; i++)
                ApplyCard(cards[i], i, i < claimed, canClaim && i == today);
        }

        if (subtitleText != null)
        {
            if (canClaim)
            {
                subtitleText.text = "DAY " + (today + 1) + " OF " + DailyLogin.CycleLength + " - CLAIM YOUR REWARD!";
            }
            else
            {
                int next = (claimed % DailyLogin.CycleLength) + 1;
                subtitleText.text = "COME BACK TOMORROW FOR DAY " + next;
            }
        }

        if (claimButton != null)
        {
            claimButton.interactable = canClaim;
            ApplyClaimSkin(canClaim);
        }
        if (claimLabel != null) claimLabel.text = canClaim ? "CLAIM" : "CLAIMED";

        RefreshCoins();
        RefreshDot();
    }

    private void ApplyCard(DayCard c, int index, bool claimed, bool isToday)
    {
        if (c == null) return;

        if (c.root != null) c.root.localScale = Vector3.one;
        if (c.background != null)
        {
            c.background.sprite = isToday ? cardToday : cardNormal;
            c.background.color = claimed ? new Color(0.6f, 0.6f, 0.6f, 1f) : Color.white;
        }

        Color dayColor = isToday ? textToday : (claimed ? textMuted : textNormal);
        Color amountColor = isToday ? textToday : (claimed ? textMuted : amountNormal);

        if (c.dayText != null) c.dayText.color = dayColor;
        if (c.amountText != null)
        {
            c.amountText.text = "+" + DailyLogin.RewardFor(index);
            c.amountText.color = amountColor;
        }
        if (c.icon != null) c.icon.color = claimed ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
        if (c.statusText != null)
        {
            c.statusText.text = claimed ? "CLAIMED" : (isToday ? "TODAY" : "");
            c.statusText.color = isToday ? textToday : textMuted;
        }
    }

    private void ApplyClaimSkin(bool canClaim)
    {
        if (claimImage == null || claimButton == null) return;

        SpriteState st = claimButton.spriteState;
        if (canClaim)
        {
            claimImage.sprite = claimNormal;
            st.highlightedSprite = claimHover;
            st.selectedSprite = claimHover;
            st.pressedSprite = claimPressed;
            st.disabledSprite = claimNormal;
        }
        else
        {
            claimImage.sprite = doneNormal;
            st.highlightedSprite = doneNormal;
            st.selectedSprite = doneNormal;
            st.pressedSprite = doneNormal;
            st.disabledSprite = doneNormal;
        }
        claimButton.spriteState = st;
    }

    private void RefreshCoins()
    {
        if (coinText != null) coinText.text = PlayerProfile.Coins.ToString();
    }

    private void RefreshDot()
    {
        if (notifyDot != null) notifyDot.SetActive(DailyLogin.CanClaim);
    }

    // ===================== Hiệu ứng (dùng unscaled time) =====================

    private IEnumerator PlayOpen()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (window != null) window.localScale = Vector3.one * 0.85f;

        float t = 0f;
        float total = Mathf.Max(fadeDuration, popDuration);
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            if (canvasGroup != null)
                canvasGroup.alpha = fadeDuration > 0f ? Mathf.Clamp01(t / fadeDuration) : 1f;
            if (window != null)
            {
                float k = popDuration > 0f ? Mathf.Clamp01(t / popDuration) : 1f;
                window.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, EaseOutBack(k));
            }
            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (window != null) window.localScale = Vector3.one;
        _openAnim = null;
    }

    private IEnumerator ClaimFx(int cardIndex, int reward)
    {
        _fxPlaying = true;

        RectTransform card = (cards != null && cardIndex >= 0 && cardIndex < cards.Length) ? cards[cardIndex].root : null;

        // chữ "+N" bay lên từ ô vừa nhận
        if (rewardFloatText != null && card != null)
        {
            rewardFloatText.text = "+" + reward;
            rewardFloatText.gameObject.SetActive(true);
            rewardFloatText.transform.SetAsLastSibling();
            RectTransform rt = rewardFloatText.rectTransform;
            Vector2 start = card.anchoredPosition + new Vector2(0f, 20f);

            float t = 0f;
            const float dur = 0.9f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);

                rt.anchoredPosition = start + new Vector2(0f, 110f * k);
                rewardFloatText.alpha = 1f - Mathf.Clamp01((k - 0.5f) / 0.5f);

                // ô vừa nhận nảy lên rồi về 1, ô coin nảy nhẹ
                float punch = 1f + 0.18f * Mathf.Sin(Mathf.Clamp01(k * 2f) * Mathf.PI);
                card.localScale = Vector3.one * punch;
                if (coinBox != null) coinBox.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(k * Mathf.PI));

                yield return null;
            }

            rewardFloatText.gameObject.SetActive(false);
            card.localScale = Vector3.one;
        }

        if (coinBox != null) coinBox.localScale = Vector3.one;
        _fxPlaying = false;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = x - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }

    private void OnDestroy()
    {
        if (claimButton != null) claimButton.onClick.RemoveListener(Claim);
        if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        if (openButton != null) openButton.onClick.RemoveListener(Open);
    }
}
