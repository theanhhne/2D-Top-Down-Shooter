using System;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class InspectGameScene
{
    public static string InspectMapDetails()
    {
        var sb = new StringBuilder();
        var grid = GameObject.Find("Grid");
        if (grid != null)
        {
            var g = grid.GetComponent<Grid>();
            sb.AppendLine($"Grid: cellSize={g.cellSize}");
            for (int i = 0; i < grid.transform.childCount; i++)
            {
                var ch = grid.transform.GetChild(i);
                var tm = ch.GetComponent<Tilemap>();
                var tr = ch.GetComponent<TilemapRenderer>();
                var cols = ch.GetComponents<Collider2D>();
                var rb = ch.GetComponent<Rigidbody2D>();
                sb.AppendLine($"Child '{ch.name}':");
                if (tm != null)
                {
                    sb.AppendLine($"  cellBounds={tm.cellBounds}, size={tm.size}, distinctTiles={tm.GetUsedTilesCount()}");
                    int nonNullCount = 0;
                    foreach (var pos in tm.cellBounds.allPositionsWithin)
                    {
                        if (tm.HasTile(pos)) nonNullCount++;
                    }
                    sb.AppendLine($"  totalPlacedTiles={nonNullCount}");
                }
                if (tr != null)
                {
                    sb.AppendLine($"  Renderer: layer='{tr.sortingLayerName}', order={tr.sortingOrder}");
                }
                if (cols.Length > 0)
                {
                    foreach (var c in cols)
                    {
                        sb.AppendLine($"  Collider: {c.GetType().Name}, composite={c.composite?.name}, compositeOp={(c is TilemapCollider2D tc ? tc.compositeOperation.ToString() : "N/A")}");
                    }
                }
                if (rb != null)
                {
                    sb.AppendLine($"  Rigidbody2D: bodyType={rb.bodyType}");
                }
            }
        }

        // Check Background
        var bg = GameObject.Find("Background");
        sb.AppendLine($"Background: activeSelf={bg?.activeSelf}");

        // Check ArenaBounds
        var ab = GameObject.Find("ArenaBounds")?.GetComponent("ArenaBounds");
        if (ab != null)
        {
            var so = new UnityEditor.SerializedObject(ab);
            sb.AppendLine($"ArenaBounds: min={so.FindProperty("_min").vector2Value}, max={so.FindProperty("_max").vector2Value}");
        }

        return sb.ToString();
    }
}
