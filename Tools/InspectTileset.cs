using System;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class InspectTileset
{
    public static string AnalyzeLayout()
    {
        var sb = new StringBuilder();
        var path = "Assets/Sprites/Zombie Apocalypse Tileset Reference.png";
        var assets = AssetDatabase.LoadAllAssetsAtPath(path);
        var sprites = assets.OfType<Sprite>().OrderByDescending(s => s.rect.y).ThenBy(s => s.rect.x).ToList();

        sb.AppendLine($"Total sprites: {sprites.Count}");

        // Group sprites by approximate Y band (say within 10 pixels)
        var bands = new List<List<Sprite>>();
        foreach (var s in sprites)
        {
            var band = bands.FirstOrDefault(b => Mathf.Abs(b[0].rect.y - s.rect.y) <= 8);
            if (band == null)
            {
                band = new List<Sprite>();
                bands.Add(band);
            }
            band.Add(s);
        }

        sb.AppendLine($"Found {bands.Count} Y-bands:");
        for (int i = 0; i < bands.Count; i++)
        {
            var b = bands[i];
            float y = b[0].rect.y;
            float h = b[0].rect.height;
            sb.AppendLine($"Band {i}: Y={y}, H={h}, count={b.Count}, X range=[{b.Min(s => s.rect.x)}..{b.Max(s => s.rect.x + s.rect.width)}]");
            // Show first 5 sprite names and rects
            for (int j = 0; j < Math.Min(5, b.Count); j++)
            {
                sb.AppendLine($"    '{b[j].name}' ({b[j].rect.x},{b[j].rect.y},{b[j].rect.width},{b[j].rect.height})");
            }
        }

        return sb.ToString();
    }
}
