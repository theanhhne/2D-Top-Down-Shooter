using System;
using System.IO;
using UnityEngine;
using UnityEditor;

public static class CaptureMap
{
    public static string CaptureDefault()
    {
        string p1 = "Tools/map_full.png";
        string p2 = "C:/Users/The Anh/.gemini/antigravity-cli/brain/0e556aa1-9342-4663-a469-12ae6bb5b3b1/map_full.png";
        Capture(p1);
        Capture(p2);
        return $"Captured to {p1} and {p2}";
    }

    public static string Capture(string savePath)
    {
        int width = 1024;
        int height = 1331;

        var camGo = new GameObject("TempMapCaptureCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 20.5f;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.backgroundColor = new Color(0.12f, 0.12f, 0.12f, 1f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.aspect = (float)width / height;

        var rt = new RenderTexture(width, height, 24);
        cam.targetTexture = rt;

        RenderTexture.active = rt;
        cam.Render();

        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();

        string dir = Path.GetDirectoryName(savePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllBytes(savePath, bytes);

        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        UnityEngine.Object.DestroyImmediate(camGo);

        return $"Successfully captured map to {savePath} ({bytes.Length} bytes, {width}x{height})";
    }
}
