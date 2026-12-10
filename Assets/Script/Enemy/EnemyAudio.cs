using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

/// Phát tiếng của zombie / mob và nhớ các tiếng đang chạy để cắt hết khi Game Over.
/// RuntimeManager.PlayOneShot là "bắn rồi quên" nên không dừng được giữa chừng;
/// ở đây mình tự tạo instance, start + release (FMOD tự dọn khi phát xong) và giữ handle lại.
public static class EnemyAudio
{
    private static readonly List<EventInstance> Live = new List<EventInstance>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Live.Clear();
    }

    /// cutOnGameOver = false cho tiếng có thể là cú giết người chơi (nổ, bắn tia)
    /// để nó không bị cắt cụt ngay khoảnh khắc chết.
    public static void PlayOneShot(EventReference reference, Vector3 position, bool cutOnGameOver = true)
    {
        if (reference.IsNull || GameManager.IsGameOver)
            return;

        EventInstance instance = RuntimeManager.CreateInstance(reference);
        instance.set3DAttributes(RuntimeUtils.To3DAttributes(position));
        instance.start();
        instance.release();

        if (cutOnGameOver)
        {
            Live.RemoveAll(i => !i.isValid());   // dọn những tiếng đã phát xong
            Live.Add(instance);
        }
    }

    /// Dừng NGAY mọi tiếng enemy đang phát (gọi lúc người chơi chết).
    public static void StopAll()
    {
        foreach (EventInstance instance in Live)
        {
            if (instance.isValid())
                instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
        }
        Live.Clear();
    }
}