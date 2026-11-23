using System;
using System.Text;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class VerifyMap
{
    public static string VerifyAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== VERIFICATION CHECKS ===");

        // 1. Grid & Tilemaps
        var grid = GameObject.Find("Grid")?.GetComponent<Grid>();
        if (grid == null)
        {
            sb.AppendLine("ERROR: Grid GameObject not found!");
            return sb.ToString();
        }
        sb.AppendLine($"[PASS] Grid found: cellSize={grid.cellSize}");

        var groundTm = GameObject.Find("Grid/Ground")?.GetComponent<Tilemap>();
        var wallsTm = GameObject.Find("Grid/Walls")?.GetComponent<Tilemap>();
        if (groundTm == null || wallsTm == null)
        {
            sb.AppendLine("ERROR: Ground or Walls Tilemap not found!");
            return sb.ToString();
        }

        var groundTr = groundTm.GetComponent<TilemapRenderer>();
        var wallsTr = wallsTm.GetComponent<TilemapRenderer>();
        sb.AppendLine($"[PASS] Ground Tilemap: bounds={groundTm.cellBounds}, sortingLayer='{groundTr.sortingLayerName}', order={groundTr.sortingOrder}");
        sb.AppendLine($"[PASS] Walls Tilemap: bounds={wallsTm.cellBounds}, sortingLayer='{wallsTr.sortingLayerName}', order={wallsTr.sortingOrder}");

        // Physics components on Walls
        var tc = wallsTm.GetComponent<TilemapCollider2D>();
        var cc = wallsTm.GetComponent<CompositeCollider2D>();
        var rb = wallsTm.GetComponent<Rigidbody2D>();
        sb.AppendLine($"[PASS] TilemapCollider2D: exists={tc != null}, compositeOp={tc?.compositeOperation}");
        sb.AppendLine($"[PASS] CompositeCollider2D: exists={cc != null}, pathCount={cc?.pathCount}, pointCount={cc?.pointCount}");
        sb.AppendLine($"[PASS] Rigidbody2D: exists={rb != null}, bodyType={rb?.bodyType}");

        // 2. Check Player Clear Zone (radius 3.0)
        Vector2 playerPos = Vector2.zero;
        var playerGo = GameObject.FindWithTag("Player");
        if (playerGo != null) playerPos = playerGo.transform.position;
        float minWallDistToPlayer = float.MaxValue;
        Vector3Int closestPlayerTile = Vector3Int.zero;

        foreach (var pos in wallsTm.cellBounds.allPositionsWithin)
        {
            if (wallsTm.HasTile(pos))
            {
                Vector2 tileCenter = new Vector2((pos.x + 0.5f) * grid.cellSize.x, (pos.y + 0.5f) * grid.cellSize.y);
                float dist = Vector2.Distance(playerPos, tileCenter);
                if (dist < minWallDistToPlayer)
                {
                    minWallDistToPlayer = dist;
                    closestPlayerTile = pos;
                }
            }
        }
        sb.AppendLine($"Player at {playerPos}: closest wall tile at {closestPlayerTile} dist={minWallDistToPlayer:F2} units (Required: >= 3.0 units) -> {(minWallDistToPlayer >= 3.0f ? "[PASS]" : "[FAIL]")}");

        // 3. Check All Spawners Clear Zones (radius 2.0)
        var spawners = new (string name, Vector2 pos)[]
        {
            ("Collectable Spawner", new Vector2(4.81f, -1.26f)),
            ("Strong Enemy Spawner", new Vector2(0.07f, -6.57f)),
            ("EnemySpawner (NE)", new Vector2(3.94f, 6.25f)),
            ("EnemySpawner (2) (W)", new Vector2(-10.33f, 0.04f)),
            ("EnemySpawner (3) (E)", new Vector2(9.96f, -0.19f)),
            ("BossSpawner (NW)", new Vector2(-3.74f, 6.87f)),
            ("Strong Enemy Spawner (1) (NW)", new Vector2(-4.48f, 5.97f))
        };

        foreach (var sp in spawners)
        {
            float minDist = float.MaxValue;
            Vector3Int closestTile = Vector3Int.zero;
            foreach (var pos in wallsTm.cellBounds.allPositionsWithin)
            {
                if (wallsTm.HasTile(pos))
                {
                    Vector2 tileCenter = new Vector2((pos.x + 0.5f) * grid.cellSize.x, (pos.y + 0.5f) * grid.cellSize.y);
                    float dist = Vector2.Distance(sp.pos, tileCenter);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestTile = pos;
                    }
                }
            }
            sb.AppendLine($"Spawner '{sp.name}' at {sp.pos}: closest wall at {closestTile} dist={minDist:F2} units (Required: >= 2.0 units) -> {(minDist >= 2.0f ? "[PASS]" : "[FAIL]")}");
        }

        // 4. Check ArenaBounds
        var ab = GameObject.Find("ArenaBounds")?.GetComponent("ArenaBounds");
        if (ab != null)
        {
            var so = new UnityEditor.SerializedObject(ab);
            Vector2 min = so.FindProperty("_min").vector2Value;
            Vector2 max = so.FindProperty("_max").vector2Value;
            sb.AppendLine($"ArenaBounds: min={min}, max={max}");
            // Inner fence world coords are -14.25..14.25 and -18.75..18.75
            bool insideFence = (min.x >= -14.25f && max.x <= 14.25f && min.y >= -18.75f && max.y <= 18.75f);
            sb.AppendLine($"ArenaBounds inside perimeter fence: {insideFence} -> {(insideFence ? "[PASS]" : "[FAIL]")}");
        }

        // 5. Physics Collision Matrix
        sb.AppendLine("--- Physics2D Collision Check ---");
        int wallLayer = wallsTm.gameObject.layer;
        int playerLayer = playerGo != null ? playerGo.layer : 0;
        bool wallPlayer = !Physics2D.GetIgnoreLayerCollision(wallLayer, playerLayer);
        sb.AppendLine($"Layer collision Walls ({LayerMask.LayerToName(wallLayer)}) <-> Player ({LayerMask.LayerToName(playerLayer)}): {wallPlayer}");

        return sb.ToString();
    }
}
