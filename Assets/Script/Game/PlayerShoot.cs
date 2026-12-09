using System.Collections;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerShoot : MonoBehaviour
{
    [SerializeField]
    private GameObject _bulletPrefab;

    [SerializeField]
    private float _bulletSpeed = 12f;

    [SerializeField]
    private Transform _gunOffset;

    [SerializeField]
    private float _timeBetweenShots = 0.3f;

    private bool _fireContinuously;
    private bool _fireSingle;
    private float _lastFireTime;
    [SerializeField] private int _bulletCount = 1;
    [SerializeField] private int _maxBulletCount = 7;
    [SerializeField] private float _spreadAngle = 10f;

    [Header("Visual Effects")]
    [SerializeField] private MuzzleFlash _muzzleFlash;

    [Header("Ammo System")]
    [SerializeField] private int _maxAmmo = 80;
    [SerializeField] private int _startingAmmo = 80;
    [SerializeField] private int _ammoPerShot = 1;
    private int _currentAmmo;

    public int CurrentAmmo => _currentAmmo;
    public int MaxAmmo => _maxAmmo;
    public bool HasAmmo => _currentAmmo >= _ammoPerShot;

    public event System.Action<int, int> OnAmmoChanged;

    [Header("FMOD SFX")]
    [SerializeField] private EventReference shootEvent;   // event:/SFX/GunShot (pitch ngẫu nhiên cài trong FMOD)
    [SerializeField] private EventReference reloadEvent;  // event:/SFX/Reload

    private void Awake()
    {
        _maxAmmo += PlayerStats.AmmoBonus;
        _startingAmmo += PlayerStats.AmmoBonus;

        float baseRate = 1f / _timeBetweenShots;
        _timeBetweenShots = 1f / (baseRate + PlayerStats.FireRateBonus);

        _currentAmmo = _startingAmmo;
        OnAmmoChanged?.Invoke(_currentAmmo, _maxAmmo);
    }

    private void Start()
    {
        // Đảm bảo các listener khởi tạo muộn vẫn nhận được giá trị đạn ban đầu
        OnAmmoChanged?.Invoke(_currentAmmo, _maxAmmo);
    }

    void Update()
    {
        if (_fireContinuously || _fireSingle)
        {
            if (!HasAmmo)
            {
                // Reset _fireSingle để click khi hết đạn không bị bắn bù khi vừa nhặt được đạn
                _fireSingle = false;
                return;
            }

            float timeSinceLastFire = Time.time - _lastFireTime;

            if (timeSinceLastFire >= _timeBetweenShots)
            {
                _currentAmmo = Mathf.Max(0, _currentAmmo - _ammoPerShot);
                OnAmmoChanged?.Invoke(_currentAmmo, _maxAmmo);

                FireBullet();

                _lastFireTime = Time.time;
                _fireSingle = false;
            }
        }
    }

    public int AddAmmo(int amount)
    {
        if (amount <= 0) return 0;

        int previousAmmo = _currentAmmo;
        _currentAmmo = Mathf.Clamp(_currentAmmo + amount, 0, _maxAmmo);
        int added = _currentAmmo - previousAmmo;

        if (added > 0)
        {
            OnAmmoChanged?.Invoke(_currentAmmo, _maxAmmo);
        }

        return added;
    }

    public void PlayReloadSound()
    {
        if (!reloadEvent.IsNull)
            RuntimeManager.PlayOneShot(reloadEvent, transform.position);
    }

    public void AddBullets(int amount)
    {
        _bulletCount = Mathf.Min(_bulletCount + amount, _maxBulletCount);
    }


    public void IncreaseMaxBullets(int amount)
    {
        _maxBulletCount += amount;
    }


   
    private void FireBullet()
    {
        // Tiếng súng (FMOD) - pitch ngẫu nhiên đã đặt trong event
        if (!shootEvent.IsNull)
            RuntimeManager.PlayOneShot(shootEvent, transform.position);

        // Kích hoạt hiệu ứng tia lửa nòng súng
        if (_muzzleFlash != null)
        {
            _muzzleFlash.Play();
        }

        for (int i = 0; i < _bulletCount; i++)
        {
            float angleOffset =
                (i - (_bulletCount - 1) / 2f) * _spreadAngle;

            Quaternion rotation =
                transform.rotation *
                Quaternion.Euler(0f, 0f, angleOffset);

            GameObject bullet = Instantiate(
                _bulletPrefab,
                _gunOffset.position,
                rotation
            );

            Rigidbody2D rigidbody = bullet.GetComponent<Rigidbody2D>();

            rigidbody.linearVelocity =
                _bulletSpeed * (rotation * Vector3.up);
        }

        // Báo tutorial khi nhân vật đã thực hiện bắn.
        TutorialManager.Instance?.NotifyShot();
    }


    private void OnAttack(InputValue inputValue)
    {
        if (inputValue.isPressed)
        {
            // Click trúng UI (nút Play/Restart/Home...) hoặc đang pause -> không bắn
            if (Time.timeScale == 0f || IsPointerOverUI()) return;

            _fireContinuously = true;
            _fireSingle = true;
        }
        else
        {
            // Nhả chuột thì luôn dừng bắn liên tục
            _fireContinuously = false;
        }
    }

    private static bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}