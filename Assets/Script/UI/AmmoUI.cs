using System.Collections;
using UnityEngine;
using TMPro;

public class AmmoUI : MonoBehaviour
{
    [SerializeField] private float _punchScale = 1.25f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private Color _normalColor = Color.white;
    [SerializeField] private Color _lowAmmoColor = Color.red;
    [SerializeField] private float _blinkInterval = 0.25f;

    private TMP_Text _ammoText;
    private Vector3 _originalScale;
    private PlayerShoot _playerShoot;
    private Coroutine _punchCoroutine;
    private Coroutine _blinkCoroutine;
    private int _lastCurrentAmmo = -1;
    private int _lastMaxAmmo = -1;

    private void Awake()
    {
        _ammoText = GetComponent<TMP_Text>();
        _originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        HookPlayerShoot();
    }

    private void Start()
    {
        // Refresh lại ở Start để không bị hiển thị sai 0/30 lúc mới vào game (yêu cầu c)
        HookPlayerShoot();
        if (_playerShoot != null)
        {
            UpdateAmmoDisplay(_playerShoot.CurrentAmmo, _playerShoot.MaxAmmo, shouldPunch: false);
        }
    }

    private void OnDisable()
    {
        UnhookPlayerShoot();
        ResetVisuals();
    }

    private void HookPlayerShoot()
    {
        if (_playerShoot == null)
        {
            _playerShoot = FindObjectOfType<PlayerShoot>();
        }

        if (_playerShoot != null)
        {
            _playerShoot.OnAmmoChanged -= HandleAmmoChanged;
            _playerShoot.OnAmmoChanged += HandleAmmoChanged;
            UpdateAmmoDisplay(_playerShoot.CurrentAmmo, _playerShoot.MaxAmmo, shouldPunch: false);
        }
    }

    private void UnhookPlayerShoot()
    {
        if (_playerShoot != null)
        {
            _playerShoot.OnAmmoChanged -= HandleAmmoChanged;
        }
    }

    private void HandleAmmoChanged(int current, int max)
    {
        bool changed = (current != _lastCurrentAmmo || max != _lastMaxAmmo);
        UpdateAmmoDisplay(current, max, shouldPunch: changed);
    }

    public void UpdateAmmoDisplay(int current, int max, bool shouldPunch = true)
    {
        _lastCurrentAmmo = current;
        _lastMaxAmmo = max;

        if (_ammoText != null)
        {
            _ammoText.text = $"Ammo: {current}/{max}";
        }

        if (shouldPunch && gameObject.activeInHierarchy)
        {
            if (_punchCoroutine != null)
            {
                StopCoroutine(_punchCoroutine);
            }
            _punchCoroutine = StartCoroutine(PunchRoutine());
        }

        UpdateColorAndBlink(current, max);
    }

    private void UpdateColorAndBlink(int current, int max)
    {
        if (_ammoText == null) return;

        float ratio = max > 0 ? (float)current / max : 0f;

        if (current == 0)
        {
            if (_blinkCoroutine == null && gameObject.activeInHierarchy)
            {
                _blinkCoroutine = StartCoroutine(BlinkRoutine());
            }
        }
        else
        {
            if (_blinkCoroutine != null)
            {
                StopCoroutine(_blinkCoroutine);
                _blinkCoroutine = null;
            }

            if (ratio <= 0.2f)
            {
                _ammoText.color = _lowAmmoColor;
            }
            else
            {
                _ammoText.color = _normalColor;
            }
        }
    }

    private IEnumerator PunchRoutine()
    {
        transform.localScale = _originalScale;
        float elapsed = 0f;
        while (elapsed < _punchDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = _punchDuration > 0f ? Mathf.Clamp01(elapsed / _punchDuration) : 1f;
            float scaleMultiplier = Mathf.Lerp(1f, _punchScale, Mathf.Sin(progress * Mathf.PI));
            transform.localScale = _originalScale * scaleMultiplier;
            yield return null;
        }

        transform.localScale = _originalScale;
        _punchCoroutine = null;
    }

    private IEnumerator BlinkRoutine()
    {
        bool isRed = true;
        while (true)
        {
            if (_ammoText != null)
            {
                _ammoText.color = isRed ? _lowAmmoColor : new Color(_lowAmmoColor.r, _lowAmmoColor.g, _lowAmmoColor.b, 0.15f);
            }
            isRed = !isRed;
            yield return new WaitForSecondsRealtime(_blinkInterval);
        }
    }

    private void ResetVisuals()
    {
        if (_punchCoroutine != null)
        {
            StopCoroutine(_punchCoroutine);
            _punchCoroutine = null;
        }

        if (_blinkCoroutine != null)
        {
            StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = null;
        }

        transform.localScale = _originalScale;
        if (_ammoText != null)
        {
            _ammoText.color = _normalColor;
        }
    }
}
