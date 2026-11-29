using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyCollectableDrop : MonoBehaviour
{
    [SerializeField]
    private float _chanceOfCollectableDrop;

    [SerializeField]
    private float _lowAmmoDropChance = 0.6f;

    [SerializeField]
    private int _lowAmmoThreshold = 15;

    private CollectableSpawner _collectableSpawner;
    private PlayerShoot _cachedPlayerShoot;

    private void Awake()
    {
        _collectableSpawner = FindObjectOfType<CollectableSpawner>();
    }

    private void Start()
    {
        CachePlayerShoot();
    }

    private void CachePlayerShoot()
    {
        if (_cachedPlayerShoot != null) return;

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _cachedPlayerShoot = player.GetComponent<PlayerShoot>();
        }
        if (_cachedPlayerShoot == null)
        {
            _cachedPlayerShoot = FindObjectOfType<PlayerShoot>();
        }
    }

    public void RandomlyDropCollectable()
    {
        if (_cachedPlayerShoot == null)
        {
            CachePlayerShoot();
        }

        bool isLowAmmo = _cachedPlayerShoot != null && _cachedPlayerShoot.CurrentAmmo <= _lowAmmoThreshold;
        float dropChance = isLowAmmo ? _lowAmmoDropChance : _chanceOfCollectableDrop;

        float random = Random.Range(0f, 1f);

        if (dropChance >= random && _collectableSpawner != null)
        {
            if (isLowAmmo)
            {
                _collectableSpawner.SpawnAmmo(transform.position);
            }
            else
            {
                _collectableSpawner.SpawnCollectable(transform.position);
            }
        }
    }
}
