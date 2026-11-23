using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class InspectTileTextures
{
    public static string FindLowestVarianceTiles()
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
        var list = new List<(string name, Rect rect, float v, Color avg)>();

        foreach (var a in assets)
        {
            if (a is Sprite s)
            {
                if (Mathf.RoundToInt(s.rect.width) == 18 && Mathf.RoundToInt(s.rect.height) == 18)
                {
                    Color[] px = tex.GetPixels((int)s.rect.x, (int)s.rect.y, 18, 18);
                    // Filter to non-transparent pixels
                    var opaque = px.Where(p => p.a > 0.5f).ToArray();
                    if (opaque.Length >= 200)
                    {
                        float rVar = GetVariance(opaque, c => c.r);
                        float gVar = GetVariance(opaque, c => c.g);
                        float bVar = GetVariance(opaque, c => c.b);
                        float totalVar = rVar + gVar + bVar;

                        Color avg = GetAvg(opaque);
                        list.Add((s.name, s.rect, totalVar, avg));
                    }
                }
            }
        }

        var sorted = list.OrderBy(x => x.v).Take(30);
        foreach (var item in sorted)
        {
            sb.AppendLine($"Tile '{item.name}': rect=({item.rect.x},{item.rect.y}), var={item.v:F4}, avg=({item.avg.r:F2},{item.avg.g:F2},{item.avg.b:F2})");
        }

        if (!wasReadable)
        {
            importer.isReadable = false;
            importer.SaveAndReimport();
        }

        return sb.ToString();
    }

    private static float GetVariance(Color[] px, Func<Color, float> chan)
    {
        float sum = 0;
        foreach (var p in px) sum += chan(p);
        float mean = sum / px.Length;
        float varSum = 0;
        foreach (var p in px)
        {
            float d = chan(p) - mean;
            varSum += d * d;
        }
        return varSum / px.Length;
    }

    private static Color GetAvg(Color[] px)
    {
        float r = 0, g = 0, b = 0, a = 0;
        foreach (var p in px) { r += p.r; g += p.g; b += p.b; a += p.a; }
        return new Color(r / px.Length, g / px.Length, b / px.Length, a / px.Length);
    }
}
