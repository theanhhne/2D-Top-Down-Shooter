using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum BoosterType
{
    Health,
    Invincibility,
    Ammo,
    MultiShot,
    GunUpgrade
}

/// Pop-up giới thiệu booster: hiện LẦN ĐẦU người chơi nhặt mỗi loại (Health / Invincible / Ammo).
/// Game tạm dừng (Time.timeScale = 0) cho tới khi bấm GOT IT (hoặc Enter / Space).
///
/// Cách dùng:
///  - Menu  Tools/UI/Build Booster Popup  dựng sẵn UI trong Canvas của scene Game và nối mọi field.
///  - Các script booster gọi  BoosterPopupUI.Instance.Notify(loại, "+10 HP")  khi được nhặt.
///  - Test lại: bật "Force Show Every Time" hoặc menu Tools/UI/Reset Booster Popup Seen.
public class BoosterPopupUI : MonoBehaviour
{
    [Serializable]
    public class BoosterInfo
    {
        public BoosterType type;
        public string title;
        [TextArea(2, 4)] public string description;
        public Sprite icon;
        public Color accent = Color.white;
    }

    public static BoosterPopupUI Instance { get; private set; }

    /// true khi pop-up đang mở (PauseMenu dùng để không cho bật Pause chồng lên).
    public static bool IsOpen { get; private set; }

    private const string SeenKeyPrefix = "BoosterPopupSeen_";

    [Header("Panel (object con, TẮT sẵn - object chứa script này phải luôn BẬT)")]
    [SerializeField] private GameObject overlay;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform window;

    [Header("Nội dung")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text effectText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button confirmButton;

    [Header("Dữ liệu từng loại booster")]
    [SerializeField] private BoosterInfo[] boosters;

    [Header("Cài đặt")]
    [Tooltip("Tắt game (timeScale = 0) trong lúc pop-up đang mở.")]
    [SerializeField] private bool pauseGame = true;
    [Tooltip("Bật để test: pop-up hiện ở MỌI lần nhặt, không lưu trạng thái đã xem.")]
    [SerializeField] private bool forceShowEveryTime = false;
    [SerializeField] private float fadeDuration = 0.15f;
    [SerializeField] private float popDuration = 0.25f;

    private readonly Queue<KeyValuePair<BoosterType, string>> _queue = new Queue<KeyValuePair<BoosterType, string>>();
    private Coroutine _anim;
    private float _timeScaleBefore = 1f;
    private bool _pausedByUs;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Có nhiều hơn một BoosterPopupUI trong scene!", this);
            enabled = false;
            return;
        }

        Instance = this;
        IsOpen = false;

        if (confirmButton != null)
            confirmButton.onClick.AddListener(Close);

        if (overlay != null)
            overlay.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen || Keyboard.current == null) return;

        if (Keyboard.current.enterKey.wasPressedThisFrame ||
            Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    /// Gọi khi người chơi nhặt một booster. effect là dòng giá trị (vd "+10 HP"), có thể để trống.
    public void Notify(BoosterType type, string effect = null)
    {
        if (GameManager.IsGameOver) return;
        if (!forceShowEveryTime && HasSeen(type)) return;

        if (!forceShowEveryTime)
        {
            PlayerPrefs.SetInt(SeenKeyPrefix + type, 1);
            PlayerPrefs.Save();
        }

        if (IsOpen)
        {
            _queue.Enqueue(new KeyValuePair<BoosterType, string>(type, effect));
            return;
        }

        Open(type, effect);
    }

    public static bool HasSeen(BoosterType type)
    {
        return PlayerPrefs.GetInt(SeenKeyPrefix + type, 0) == 1;
    }

    public static void ResetSeen()
    {
        foreach (BoosterType t in Enum.GetValues(typeof(BoosterType)))
            PlayerPrefs.DeleteKey(SeenKeyPrefix + t);
        PlayerPrefs.Save();
    }

    private void Open(BoosterType type, string effect)
    {
        BoosterInfo info = Find(type);
        if (info == null || overlay == null)
        {
            Debug.LogWarning("BoosterPopupUI: thiếu dữ liệu hoặc chưa gán overlay cho " + type, this);
            return;
        }

        if (iconImage != null) { iconImage.sprite = info.icon; iconImage.enabled = info.icon != null; }
        if (titleText != null) { titleText.text = info.title; titleText.color = info.accent; }
        if (descriptionText != null) descriptionText.text = info.description;
        if (effectText != null)
        {
            effectText.text = effect ?? "";
            if (effectText.transform.parent != null)
                effectText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(effect));
        }

        if (pauseGame && !_pausedByUs)
        {
            _timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            _pausedByUs = true;
        }

        IsOpen = true;
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();   // không bị HUD che; Crosshair vẫn do Canvas tự xếp

        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(PlayOpen());
    }

    public void Close()
    {
        if (!IsOpen) return;

        if (_anim != null) { StopCoroutine(_anim); _anim = null; }

        // Còn booster khác đang chờ thì hiện tiếp ngay
        if (_queue.Count > 0)
        {
            KeyValuePair<BoosterType, string> next = _queue.Dequeue();
            Open(next.Key, next.Value);
            return;
        }

        IsOpen = false;
        if (overlay != null) overlay.SetActive(false);

        if (_pausedByUs)
        {
            Time.timeScale = _timeScaleBefore;
            _pausedByUs = false;
        }
    }

    private IEnumerator PlayOpen()
    {
        if (canvasGroup != null) canvasGroup.alpha = 0f;
        if (window != null) window.localScale = Vector3.one * 0.8f;

        float t = 0f;
        float total = Mathf.Max(fadeDuration, popDuration);
        while (t < total)
        {
            t += Time.unscaledDeltaTime;   // timeScale = 0 vẫn chạy được

            if (canvasGroup != null)
                canvasGroup.alpha = fadeDuration > 0f ? Mathf.Clamp01(t / fadeDuration) : 1f;

            if (window != null)
            {
                float k = popDuration > 0f ? Mathf.Clamp01(t / popDuration) : 1f;
                window.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(k));
            }

            yield return null;
        }

        if (canvasGroup != null) canvasGroup.alpha = 1f;
        if (window != null) window.localScale = Vector3.one;
        _anim = null;
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float p = x - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }

    private BoosterInfo Find(BoosterType type)
    {
        if (boosters == null) return null;
        foreach (BoosterInfo b in boosters)
            if (b != null && b.type == type) return b;
        return null;
    }

    private void OnDestroy()
    {
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(Close);

        if (_pausedByUs)
            Time.timeScale = _timeScaleBefore;

        if (Instance == this)
        {
            Instance = null;
            IsOpen = false;
        }
    }
}
