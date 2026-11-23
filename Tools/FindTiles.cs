using System;
using System.Text;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class FindTiles
{
    public static string FindMore()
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

        sb.AppendLine("=== GREEN (BUSHES / TREES) ===");
        foreach (var a in assets)
        {
            if (a is Sprite s)
            {
                Color avg = GetAvg(tex, s.rect);
                if (avg.a > 0.3f && avg.g > avg.r * 1.15f && avg.g > 0.2f)
                {
                    sb.AppendLine($"Sprite '{s.name}': rect=({s.rect.x},{s.rect.y},{s.rect.width},{s.rect.height}), avg=({avg.r:F2},{avg.g:F2},{avg.b:F2})");
                }
            }
        }

        sb.AppendLine("=== WALL / ROOF / FENCE CANDIDATES ===");
        // Look in sprites that are 18x18 and not ground (e.g. brick, wooden fence, metal)
        foreach (var a in assets)
        {
            if (a is Sprite s)
            {
                if (s.rect.width >= 16 && s.rect.height >= 16 && s.rect.width <= 24 && s.rect.height <= 24)
                {
                    Color avg = GetAvg(tex, s.rect);
                    // Brick wall (reddish brown, not blood)
                    if (avg.r > 0.45f && avg.g > 0.25f && avg.g < 0.45f && avg.b < 0.35f && avg.a > 0.7f)
                    {
                        sb.AppendLine($"Brick/Wall '{s.name}': rect=({s.rect.x},{s.rect.y},{s.rect.width},{s.rect.height}), avg=({avg.r:F2},{avg.g:F2},{avg.b:F2})");
                    }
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
