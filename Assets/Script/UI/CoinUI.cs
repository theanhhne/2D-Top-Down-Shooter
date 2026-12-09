using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TMP_Text))]
public class CoinUI : MonoBehaviour
{
    [SerializeField] private string _prefix = "";
    [SerializeField] private float _punchScale = 1.25f;
    [SerializeField] private float _punchDuration = 0.15f;

    private TMP_Text _text;
    private Vector3 _originalScale;
    private int _lastCoins = -1;
    private Coroutine _punch;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
        _originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        PlayerProfile.OnChanged += Refresh;
        _lastCoins = PlayerProfile.Coins;
        SetText(_lastCoins);
    }

    private void OnDisable()
    {
        PlayerProfile.OnChanged -= Refresh;
        if (_punch != null) { StopCoroutine(_punch); _punch = null; }
        transform.localScale = _originalScale;
    }

    private void Refresh()
    {
        int coins = PlayerProfile.Coins;
        bool gained = coins > _lastCoins;
        _lastCoins = coins;
        SetText(coins);

        if (gained && isActiveAndEnabled)
        {
            if (_punch != null) StopCoroutine(_punch);
            _punch = StartCoroutine(PunchRoutine());
        }
    }

    private void SetText(int coins)
    {
        _text.text = _prefix + coins;
    }

    private IEnumerator PunchRoutine()
    {
        float t = 0f;
        while (t < _punchDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / _punchDuration) * Mathf.PI);
            transform.localScale = _originalScale * (1f + (_punchScale - 1f) * k);
            yield return null;
        }
        transform.localScale = _originalScale;
        _punch = null;
    }
}
