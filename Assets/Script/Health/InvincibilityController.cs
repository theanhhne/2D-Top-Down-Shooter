using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InvincibilityController : MonoBehaviour
{
    private HealthController _healthController;
    private SpriteFlash _spriteFlash;
    private int _activeInvincibilityCount;

    private void Awake()
    {
        _healthController = GetComponent<HealthController>();
        _spriteFlash = GetComponent<SpriteFlash>();
    }

    private void OnDisable()
    {
        _activeInvincibilityCount = 0;

        if (_healthController != null)
        {
            _healthController.IsInvincible = false;
        }
    }

    public void StartInvincibility(float invincibilityDuration, Color flashColor, int numberOfFlashes)
    {
        if (!isActiveAndEnabled || _healthController == null || invincibilityDuration <= 0f)
        {
            return;
        }

        StartCoroutine(InvincibilityCoroutine(invincibilityDuration, flashColor, numberOfFlashes));
    }

    private IEnumerator InvincibilityCoroutine(float invincibilityDuration, Color flashColor, int numberOfFlashes)
    {
        _activeInvincibilityCount++;
        _healthController.IsInvincible = true;

        if (_spriteFlash != null)
        {
            yield return _spriteFlash.FlashCoroutine(invincibilityDuration, flashColor, numberOfFlashes);
        }
        else
        {
            yield return new WaitForSeconds(invincibilityDuration);
        }

        _activeInvincibilityCount = Mathf.Max(0, _activeInvincibilityCount - 1);
        _healthController.IsInvincible = _activeInvincibilityCount > 0;
    }
}