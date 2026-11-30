using FMODUnity;
using UnityEngine;

[RequireComponent(typeof(HealthController))]
public class PlayerDamagedSFX : MonoBehaviour
{
    [Header("FMOD")]
    [SerializeField] private EventReference damageEvent; // event:/SFX/PlayerHit

    private HealthController health;

    private void Awake()
    {
        health = GetComponent<HealthController>();
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<HealthController>();

        if (health != null && health.OnDamaged != null)
            health.OnDamaged.AddListener(PlayDamageSound);
    }

    private void OnDisable()
    {
        if (health != null && health.OnDamaged != null)
            health.OnDamaged.RemoveListener(PlayDamageSound);
    }

    private void PlayDamageSound()
    {
        if (health == null || health.RemainingHealthPercentage <= 0f)
            return;

        if (!damageEvent.IsNull)
            RuntimeManager.PlayOneShot(damageEvent, transform.position);
    }
}