using System;
using System.Text;
using UnityEngine;
using UnityEditor;

public static class InspectSpriteSheetGrid
{
    public static string InspectFences()
    {
        var sb = new StringBuilder();
        var path = "Assets/Sprites/Zombie Apocalypse Tileset Reference.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        bool wasReadable = importer.isReadable;
        if (!wasReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
        }

        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        int[] fenceIdx = new int[] { 0, 1, 2, 3, 4, 5, 21, 22, 23, 147, 148, 149, 150, 151, 152, 203, 204, 205, 206, 207 };
        foreach (var idx in fenceIdx)
        {
            foreach (var a in assets)
            {
                if (a.name == $"Zombie Apocalypse Tileset Reference_{idx}" && a is Sprite s)
                {
                    Color avg = GetAvg(tex, s.rect);
                    sb.AppendLine($"Sprite {idx}: rect=({s.rect.x},{s.rect.y},{s.rect.width},{s.rect.height}), avg=({avg.r:F2},{avg.g:F2},{avg.b:F2}) a={avg.a:F2}");
                }
            }
        }

        if (!wasReadable)
        {
            importer.isReadable = false;
            importer.SaveAndReimport();
        }
        return sb.ToString();
    }

    private static Color GetAvg(Texture2D tex, Rect r)
    {
        int x0 = Mathf.Clamp((int)r.x, 0, tex.width - 1);
        int y0 = Mathf.Clamp((int)r.y, 0, tex.height - 1);
        int w = Mathf.Clamp((int)r.width, 1, tex.width - x0);
        int h = Mathf.Clamp((int)r.height, 1, tex.height - y0);

        Color[] pixels = tex.GetPixels(x0, y0, w, h);
        float rSum = 0, gSum = 0, bSum = 0, aSum = 0;
        int count = 0;
        foreach (var p in pixels)
        {
            if (p.a > 0.05f)
            {
                rSum += p.r;
                gSum += p.g;
                bSum += p.b;
                count++;
            }
            aSum += p.a;
        }
        if (count == 0) return Color.clear;
        return new Color(rSum / count, gSum / count, bSum / count, aSum / pixels.Length);
    }
}
