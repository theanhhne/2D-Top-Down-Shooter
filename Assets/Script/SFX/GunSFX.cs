using FMODUnity;
using UnityEngine;

public class GunSFX : MonoBehaviour
{
    [Header("FMOD")]
    [SerializeField] private EventReference shootEvent; // event:/SFX/GunShot

    public void PlayShootSound()
    {
        if (shootEvent.IsNull)
            return;

        RuntimeManager.PlayOneShot(shootEvent, transform.position);
    }
}