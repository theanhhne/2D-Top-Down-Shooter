
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollectableSpawner : MonoBehaviour
{
    [SerializeField]
    private List<GameObject> _collectablePrefabs;

    // Trọng số cùng thứ tự với danh sách prefab.
    // Weight càng nhỏ thì vật phẩm càng hiếm.
    [SerializeField]
    private List<float> _weights;

    [Header("Ammo Settings")]
    [SerializeField]
    private GameObject _ammoPrefab;

    [SerializeField]
    private float _emptyAmmoRescueDelay = 3f;

    [SerializeField]
    private float _rescueSpawnRadius = 2.5f;

    private PlayerShoot _playerShoot;
    private Coroutine _rescueCoroutine;

    private void Start()
    {
        HookPlayerShoot();
    }

    private void OnDestroy()
    {
        if (_playerShoot != null)
        {
            _playerShoot.OnAmmoChanged -= HandlePlayerAmmoChanged;
        }
    }

    private void HookPlayerShoot()
    {
        if (_playerShoot == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                _playerShoot = player.GetComponent<PlayerShoot>();
            }
        }

        if (_playerShoot != null)
        {
            _playerShoot.OnAmmoChanged -= HandlePlayerAmmoChanged;
            _playerShoot.OnAmmoChanged += HandlePlayerAmmoChanged;
            HandlePlayerAmmoChanged(_playerShoot.CurrentAmmo, _playerShoot.MaxAmmo);
        }
    }

    private void HandlePlayerAmmoChanged(int current, int max)
    {
        if (current == 0)
        {
            if (_rescueCoroutine == null && gameObject.activeInHierarchy)
            {
                _rescueCoroutine = StartCoroutine(EmptyAmmoRescueRoutine());
            }
        }
        else
        {
            if (_rescueCoroutine != null)
            {
                StopCoroutine(_rescueCoroutine);
                _rescueCoroutine = null;
            }
        }
    }

    private IEnumerator EmptyAmmoRescueRoutine()
    {
        while (_playerShoot != null && _playerShoot.CurrentAmmo == 0)
        {
            yield return new WaitForSeconds(_emptyAmmoRescueDelay);

            if (_playerShoot != null && _playerShoot.CurrentAmmo == 0)
            {
                // Chỉ tự spawn nếu trong scene không còn hộp đạn nào
                if (AmmoCollectableBehaviour.ActiveCount == 0)
                {
                    Vector2 randomOffset = Random.insideUnitCircle.normalized * _rescueSpawnRadius;
                    Vector2 spawnPos = (Vector2)_playerShoot.transform.position + randomOffset;
                    SpawnAmmo(spawnPos);
                }
            }
        }

        _rescueCoroutine = null;
    }

    public void SpawnAmmo(Vector2 position)
    {
        GameObject prefabToSpawn = GetAmmoPrefab();
        if (prefabToSpawn != null)
        {
            SpawnAndNotify(prefabToSpawn, position);
        }
    }

    private GameObject GetAmmoPrefab()
    {
        if (_ammoPrefab != null)
            return _ammoPrefab;

        if (_collectablePrefabs != null)
        {
            for (int i = 0; i < _collectablePrefabs.Count; i++)
            {
                if (_collectablePrefabs[i] != null && _collectablePrefabs[i].GetComponent<AmmoCollectableBehaviour>() != null)
                {
                    return _collectablePrefabs[i];
                }
            }
        }

        return null;
    }

    public void SpawnCollectable(Vector2 position)
    {
        if (_collectablePrefabs == null ||
            _collectablePrefabs.Count == 0)
        {
            return;
        }

        float totalWeight = 0f;

        for (int i = 0; i < _collectablePrefabs.Count; i++)
        {
            if (_collectablePrefabs[i] != null)
                totalWeight += GetWeight(i);
        }

        if (totalWeight <= 0f)
            return;

        float roll = Random.Range(0f, totalWeight);

        for (int i = 0; i < _collectablePrefabs.Count; i++)
        {
            GameObject prefab = _collectablePrefabs[i];

            if (prefab == null)
                continue;

            float weight = GetWeight(i);

            if (roll < weight)
            {
                SpawnAndNotify(prefab, position);
                return;
            }

            roll -= weight;
        }

        // Dự phòng sai số số thực.
        for (int i = _collectablePrefabs.Count - 1; i >= 0; i--)
        {
            if (_collectablePrefabs[i] != null)
            {
                SpawnAndNotify(_collectablePrefabs[i], position);
                return;
            }
        }
    }

    private void SpawnAndNotify(GameObject prefab, Vector2 position)
    {
        GameObject spawnedObject = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        if (spawnedObject != null)
        {
            TutorialManager.Instance?.NotifyCollectableSpawned();
        }
    }

    private float GetWeight(int index)
    {
        if (_weights != null && index < _weights.Count)
            return Mathf.Max(0f, _weights[index]);

        return 1f;
    }
}
