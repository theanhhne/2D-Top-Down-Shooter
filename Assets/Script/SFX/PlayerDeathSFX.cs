using FMODUnity;
using UnityEngine;

[RequireComponent(typeof(HealthController))]
public class PlayerDeathSFX : MonoBehaviour
{
    [Header("FMOD")]
    [SerializeField] private EventReference deathEvent; // event:/SFX/PlayerDeath

    private HealthController health;

    private void Awake()
    {
        health = GetComponent<HealthController>();
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<HealthController>();

        if (health != null && health.OnDied != null)
            health.OnDied.AddListener(PlayDeathSound);
    }

    private void OnDisable()
    {
        if (health != null && health.OnDied != null)
            health.OnDied.RemoveListener(PlayDeathSound);
    }

    private void PlayDeathSound()
    {
        if (!deathEvent.IsNull)
            RuntimeManager.PlayOneShot(deathEvent, transform.position);
    }
}