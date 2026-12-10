using FMODUnity;
using UnityEngine;

[RequireComponent(typeof(HealthController))]
public class EnemySFX : MonoBehaviour
{
    [Header("FMOD")]
    [SerializeField] private EventReference idleEvent;   // event:/SFX/ZombieIdle (3D, Spatializer min 1 - max 15)
    [SerializeField] private EventReference damageEvent; // event:/SFX/ZombieHit  (3D)

    [Header("Distance")]
    [SerializeField] private Transform player;
    [Tooltip("Xa hơn mức này thì không phát (đỡ tốn). Âm to/nhỏ theo khoảng cách do FMOD lo.")]
    [SerializeField] private float maxHearingDistance = 15f;

    [Header("Timing")]
    [SerializeField] private float soundInterval = 4f;

    private HealthController health;
    private float soundTimer;

    private void Awake()
    {
        health = GetComponent<HealthController>();
        soundTimer = Random.Range(0f, soundInterval);
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }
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

    private void Update()
    {
        // Người chơi đã chết: mob im lặng hết
        if (GameManager.IsGameOver)
            return;

        if (idleEvent.IsNull || player == null)
            return;

        soundTimer -= Time.deltaTime;
        if (soundTimer > 0f)
            return;

        soundTimer = soundInterval;

        if (IsInRange())
            EnemyAudio.PlayOneShot(idleEvent, transform.position);
    }

    private void PlayDamageSound()
    {
        if (GameManager.IsGameOver || damageEvent.IsNull)
            return;

        if (IsInRange())
            EnemyAudio.PlayOneShot(damageEvent, transform.position);
    }

    private bool IsInRange()
    {
        if (player == null)
            return true;

        return Vector2.Distance(transform.position, player.position) <= maxHearingDistance;
    }
}