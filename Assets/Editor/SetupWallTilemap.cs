using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Editor utility to create the 1x1 solid wall tile, clean New Tile Palette,
/// and configure Grid > Walls colliders & sorting in Game.unity without modifying painted tiles.
/// </summary>
public static class SetupWallTilemap
{
    // ============================================================
    // BẢNG HẰNG SỐ CẤU HÌNH WALL TILEMAP & TILE PALETTE
    // Chỉnh thông số tại đây rồi chạy:
    // Tools > Setup Wall Tilemap (hoặc Tools > Revert Wall Tilemap)
    // ============================================================
    public const string ScenePath = "Assets/Scenes/Game.unity";
    public const string GridObjectName = "Grid";
    public const string WallsObjectName = "Walls";
    public const string WallLayerName = "Wall";

    public const string TilesParentFolder = "Assets";
    public const string TilesFolderName = "Tiles";
    public const string TilesFolderPath = "Assets/Tiles";
    public const string WallSpritePath = "Assets/Tiles/WallSquare.png";
    public const string WallTilePath = "Assets/Tiles/WallTile.asset";

    public const string PalettePrefabPath = "Assets/Sprites/New Tile Palette.prefab";
    public const string PaletteLayerName = "Layer1";

    public const int WallTextureSize = 32;
    public const float WallSpritePixelsPerUnit = 32f; // 32px / 32 PPU = đúng 1.0 x 1.0 đơn vị lưới
    public static readonly Color WallTileColor = new Color(0.28f, 0.32f, 0.38f, 1f);
    public static readonly Vector3 ExpectedGridCellSize = new Vector3(1f, 1f, 0f);

    public const string WallSortingLayerName = "Background";
    public const int WallSortingOrder_New = 0;
    public const int WallSortingOrder_Revert = 100;

    public const Collider2D.CompositeOperation WallCompositeOperation = Collider2D.CompositeOperation.Merge;
    public const CompositeCollider2D.GeometryType WallGeometryType = CompositeCollider2D.GeometryType.Polygons;

    [MenuItem("Tools/Setup Wall Tilemap")]
    public static void Apply()
    {
        ExecuteApply();
    }

    [MenuItem("Tools/Revert Wall Tilemap")]
    public static void Revert()
    {
        ExecuteRevert();
    }

    private static void ExecuteApply()
    {
        const string modeLabel = "SETUP WALL TILEMAP";

        if (!ValidateCommonPreconditions(modeLabel))
        {
            return;
        }

        if (!TryOpenCleanTargetScene(modeLabel, out Scene scene))
        {
            return;
        }

        var report = new StringBuilder();
        report.AppendLine($"[SetupWallTilemap] Kết quả {modeLabel}:");

        // 1. Kiểm tra trước mọi điều kiện trên Grid > Walls và Layer "Wall" trước khi tạo/sửa bất kỳ asset nào.
        if (!TryLocateGridAndWalls(scene, out Grid grid, out GameObject wallsObj, out Tilemap wallsTilemap, out TilemapRenderer wallsRenderer, report))
        {
            Debug.LogError($"[SetupWallTilemap] ĐÃ DỪNG {modeLabel}: Chưa thay đổi scene hay asset nào.\n{report}");
            return;
        }

        if (!ApproximatelyEqual(grid.cellSize, ExpectedGridCellSize))
        {
            Debug.LogError(
                $"[SetupWallTilemap] ĐÃ DỪNG {modeLabel}: Grid.cellSize thực tế là {grid.cellSize}, khác kỳ vọng {ExpectedGridCellSize}. " +
                "Không tự đổi theo yêu cầu — hãy xác nhận xem bạn muốn giữ hay chỉnh lại Grid.cellSize.");
            return;
        }

        int wallLayer = LayerMask.NameToLayer(WallLayerName);
        if (wallLayer < 0)
        {
            Debug.LogError(
                $"[SetupWallTilemap] ĐÃ DỪNG {modeLabel}: Không tìm thấy Layer '{WallLayerName}' trong ProjectSettings/TagManager.asset. " +
                "Nếu bạn vừa tạo layer trong Unity Editor, hãy bấm File > Save Project rồi chạy lại.");
            return;
        }

        if (wallsObj.layer != wallLayer)
        {
            string actualLayer = LayerMask.LayerToName(wallsObj.layer);
            Debug.LogError(
                $"[SetupWallTilemap] ĐÃ DỪNG {modeLabel}: GameObject '{WallsObjectName}' đang ở Layer '{actualLayer}' (index {wallsObj.layer}) " +
                $"thay vì '{WallLayerName}'. Script không tự đổi layer để đảm bảo an toàn.");
            return;
        }

        if (!HasSortingLayer(WallSortingLayerName))
        {
            Debug.LogError($"[SetupWallTilemap] ĐÃ DỪNG {modeLabel}: Không tìm thấy Sorting Layer '{WallSortingLayerName}'.");
            return;
        }

        // Chụp trạng thái chỉ-đọc các ô đang có trên Walls để đảm bảo 100% không chạm tới nội dung tile.
        List<(Vector3Int pos, TileBase tile)> wallsTilesBefore = CaptureTilemapSnapshot(wallsTilemap);
        report.AppendLine($"[i] Grid.cellSize = {grid.cellSize}, Walls.layer = '{WallLayerName}', số ô đã vẽ sẵn trên Walls = {wallsTilesBefore.Count}.");

        // 2. Tạo/đồng bộ Sprite 1x1 và WallTile trong Assets/Tiles.
        if (!EnsureWallTileAsset(out Sprite wallSprite, out Tile wallTile, out bool assetsModified, report))
        {
            Debug.LogError($"[SetupWallTilemap] THẤT BẠI {modeLabel} ở bước tạo tile.\n{report}");
            return;
        }

        // 3. Dọn New Tile Palette.prefab và chỉ đặt WallTile tại (0, 0, 0).
        if (!ApplyPaletteCleanup(wallTile, out bool paletteModified, report))
        {
            Debug.LogError($"[SetupWallTilemap] THẤT BẠI {modeLabel} ở bước cập nhật Palette.\n{report}");
            return;
        }

        // 4. Cấu hình component và sorting cho Walls (idempotent, không đụng vào ô tile).
        bool sceneModified = ApplyWallsComponentsAndSorting(wallsObj, wallsRenderer, report);

        if (sceneModified)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene) || scene.isDirty)
            {
                Debug.LogError($"[SetupWallTilemap] THẤT BẠI {modeLabel}: SaveScene không hoàn tất (isDirty={scene.isDirty}).\n{report}");
                return;
            }
        }
        else
        {
            report.AppendLine("[=] Các component và sorting trên Walls đã đúng sẵn (idempotent).");
        }

        if (assetsModified || paletteModified)
        {
            AssetDatabase.SaveAssets();
        }
        AssetDatabase.Refresh();

        // 5. Đọc lại từ đĩa để xác thực toàn bộ giá trị đã lưu thật.
        Scene reloadedScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!reloadedScene.IsValid() || !reloadedScene.isLoaded)
        {
            Debug.LogError($"[SetupWallTilemap] XÁC THỰC THẤT BẠI: Không mở lại được '{ScenePath}'.\n{report}");
            return;
        }

        bool verified = VerifyAppliedState(reloadedScene, wallLayer, wallsTilesBefore, report);
        if (verified)
        {
            Debug.Log($"<color=green><b>[SetupWallTilemap] THÀNH CÔNG ({modeLabel}): Đã lưu và đọc lại xác thực hợp lệ!</b></color>\n{report}");
        }
        else
        {
            Debug.LogError($"[SetupWallTilemap] XÁC THỰC THẤT BẠI ({modeLabel}):\n{report}");
        }
    }

    private static void ExecuteRevert()
    {
        const string modeLabel = "REVERT WALL TILEMAP";

        if (!ValidateCommonPreconditions(modeLabel))
        {
            return;
        }

        if (!TryOpenCleanTargetScene(modeLabel, out Scene scene))
        {
            return;
        }

        var report = new StringBuilder();
        report.AppendLine($"[SetupWallTilemap] Kết quả {modeLabel}:");

        List<(Vector3Int pos, TileBase tile)> wallsTilesBefore = null;
        bool hasWalls = TryLocateGridAndWalls(scene, out _, out GameObject wallsObj, out Tilemap wallsTilemap, out TilemapRenderer wallsRenderer, report);
        bool sceneModified = false;

        if (hasWalls)
        {
            wallsTilesBefore = CaptureTilemapSnapshot(wallsTilemap);
            sceneModified = RevertWallsComponentsAndSorting(wallsObj, wallsRenderer, report);
        }
        else
        {
            report.AppendLine("[~] Không tìm thấy Grid > Walls trong Game.unity, bỏ qua bước gỡ component trên scene.");
        }

        if (sceneModified)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene) || scene.isDirty)
            {
                Debug.LogError($"[SetupWallTilemap] THẤT BẠI {modeLabel}: SaveScene không hoàn tất (isDirty={scene.isDirty}).\n{report}");
                return;
            }
        }

        Tile wallTile = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath);
        bool paletteOk = RevertPaletteWallTile(wallTile, out bool paletteModified, report);
        if (!paletteOk)
        {
            Debug.LogError($"[SetupWallTilemap] THẤT BẠI {modeLabel} ở bước gỡ WallTile khỏi Palette.\n{report}");
            return;
        }

        bool assetsModified = TryDeleteUnusedWallTileAssets(scene, wallTile, report);

        if (paletteModified || assetsModified)
        {
            AssetDatabase.SaveAssets();
        }
        AssetDatabase.Refresh();

        Scene reloadedScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!reloadedScene.IsValid() || !reloadedScene.isLoaded)
        {
            Debug.LogError($"[SetupWallTilemap] XÁC THỰC THẤT BẠI: Không mở lại được '{ScenePath}'.\n{report}");
            return;
        }

        bool verified = VerifyRevertedState(reloadedScene, hasWalls, wallsTilesBefore, report);
        if (verified)
        {
            Debug.Log($"<color=green><b>[SetupWallTilemap] THÀNH CÔNG ({modeLabel}): Đã hoàn tác và giữ nguyên toàn bộ ô đã vẽ!</b></color>\n{report}");
        }
        else
        {
            Debug.LogError($"[SetupWallTilemap] XÁC THỰC THẤT BẠI ({modeLabel}):\n{report}");
        }
    }

    private static bool ValidateCommonPreconditions(string modeLabel)
    {
        if (Application.isPlaying)
        {
            Debug.LogError($"[SetupWallTilemap] BỎ QUA {modeLabel}: Không thể chạy khi đang ở Play Mode.");
            return false;
        }

        if (!File.Exists(ScenePath) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            Debug.LogError($"[SetupWallTilemap] BỎ QUA {modeLabel}: Không tìm thấy scene tại '{ScenePath}'.");
            return false;
        }

        if (!File.Exists(PalettePrefabPath) || AssetDatabase.LoadAssetAtPath<GameObject>(PalettePrefabPath) == null)
        {
            Debug.LogError($"[SetupWallTilemap] BỎ QUA {modeLabel}: Không tìm thấy Tile Palette prefab tại '{PalettePrefabPath}'.");
            return false;
        }

        return true;
    }

    private static bool TryOpenCleanTargetScene(string modeLabel, out Scene targetScene)
    {
        targetScene = SceneManager.GetSceneByPath(ScenePath);
        bool targetWasLoaded = targetScene.IsValid() && targetScene.isLoaded;

        // Không bao giờ ghi đè hoặc bỏ qua thay đổi chưa lưu trong scene đang mở.
        if (HasAnyDirtyLoadedScene(out string dirtySceneList))
        {
            Debug.LogError(
                $"[SetupWallTilemap] ĐÃ HỦY {modeLabel}: Scene đang mở có thay đổi chưa lưu ({dirtySceneList}). " +
                "Hãy bấm File > Save (Ctrl+S) và File > Save Project trước khi chạy để không mất dữ liệu bạn đã tạo.");
            return false;
        }

        if (!targetWasLoaded)
        {
            targetScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        if (!targetScene.IsValid() || !targetScene.isLoaded)
        {
            Debug.LogError($"[SetupWallTilemap] ĐÃ HỦY {modeLabel}: Không thể mở scene '{ScenePath}'.");
            return false;
        }

        if (SceneManager.GetActiveScene() != targetScene)
        {
            SceneManager.SetActiveScene(targetScene);
        }

        return true;
    }

    private static bool HasAnyDirtyLoadedScene(out string dirtySceneNames)
    {
        var sb = new StringBuilder();
        bool anyDirty = false;

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.IsValid() && scene.isLoaded && scene.isDirty)
            {
                if (anyDirty) sb.Append(", ");
                sb.Append(string.IsNullOrEmpty(scene.path) ? scene.name : scene.path);
                anyDirty = true;
            }
        }

        dirtySceneNames = sb.ToString();
        return anyDirty;
    }

    private static bool TryLocateGridAndWalls(
        Scene scene,
        out Grid grid,
        out GameObject wallsObj,
        out Tilemap wallsTilemap,
        out TilemapRenderer wallsRenderer,
        StringBuilder report)
    {
        grid = null;
        wallsObj = null;
        wallsTilemap = null;
        wallsRenderer = null;

        Transform wallsTransform = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Grid candidateGrid in root.GetComponentsInChildren<Grid>(includeInactive: true))
            {
                if (candidateGrid.gameObject.name != GridObjectName)
                {
                    continue;
                }

                Transform childWalls = candidateGrid.transform.Find(WallsObjectName);
                if (childWalls != null)
                {
                    grid = candidateGrid;
                    wallsTransform = childWalls;
                    break;
                }
            }

            if (grid != null)
            {
                break;
            }
        }

        if (grid == null || wallsTransform == null)
        {
            report.AppendLine(
                $"[-] Không tìm thấy '{GridObjectName} > {WallsObjectName}' trong '{ScenePath}' trên đĩa. " +
                "Nếu bạn mới tạo trong Hierarchy, hãy bấm Ctrl+S (và File > Save Project nếu mới tạo Layer) rồi chạy lại.");
            return false;
        }

        wallsObj = wallsTransform.gameObject;
        wallsTilemap = wallsObj.GetComponent<Tilemap>();
        wallsRenderer = wallsObj.GetComponent<TilemapRenderer>();

        if (wallsTilemap == null || wallsRenderer == null)
        {
            report.AppendLine($"[-] '{GridObjectName} > {WallsObjectName}' thiếu Tilemap hoặc TilemapRenderer.");
            return false;
        }

        return true;
    }

    private static bool EnsureWallTileAsset(out Sprite wallSprite, out Tile wallTile, out bool modified, StringBuilder report)
    {
        wallSprite = null;
        wallTile = null;
        modified = false;

        if (!AssetDatabase.IsValidFolder(TilesFolderPath))
        {
            string createdGuid = AssetDatabase.CreateFolder(TilesParentFolder, TilesFolderName);
            if (string.IsNullOrEmpty(createdGuid))
            {
                report.AppendLine($"[-] Không thể tạo thư mục '{TilesFolderPath}'.");
                return false;
            }
            modified = true;
            report.AppendLine($"[+] Đã tạo thư mục '{TilesFolderPath}'.");
        }

        if (!IsValidSolidWhitePng(WallSpritePath))
        {
            WriteSolidWhitePng(WallSpritePath, WallTextureSize);
            AssetDatabase.ImportAsset(WallSpritePath, ImportAssetOptions.ForceUpdate);
            modified = true;
            report.AppendLine($"[+] Đã tạo texture vuông đặc {WallTextureSize}x{WallTextureSize} tại '{WallSpritePath}'.");
        }

        TextureImporter importer = AssetImporter.GetAtPath(WallSpritePath) as TextureImporter;
        if (importer == null)
        {
            report.AppendLine($"[-] Không lấy được TextureImporter tại '{WallSpritePath}'.");
            return false;
        }

        if (SyncWallTextureImporter(importer))
        {
            importer.SaveAndReimport();
            modified = true;
            report.AppendLine($"[+] Đã cấu hình Sprite importer cho '{WallSpritePath}' (PPU={WallSpritePixelsPerUnit}, FullRect).");
        }

        wallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WallSpritePath);
        if (wallSprite == null)
        {
            report.AppendLine($"[-] Không tải được Sprite sau khi import tại '{WallSpritePath}'.");
            return false;
        }

        wallTile = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath);
        if (wallTile == null)
        {
            wallTile = ScriptableObject.CreateInstance<Tile>();
            wallTile.sprite = wallSprite;
            wallTile.color = WallTileColor;
            wallTile.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(wallTile, WallTilePath);
            modified = true;
            report.AppendLine($"[+] Đã tạo Tile '{WallTilePath}' (ColliderType=Grid).");
        }
        else
        {
            bool tileChanged = false;
            if (wallTile.sprite != wallSprite)
            {
                wallTile.sprite = wallSprite;
                tileChanged = true;
            }

            if (!ColorsApproximatelyEqual(wallTile.color, WallTileColor))
            {
                wallTile.color = WallTileColor;
                tileChanged = true;
            }

            if (wallTile.colliderType != Tile.ColliderType.Grid)
            {
                wallTile.colliderType = Tile.ColliderType.Grid;
                tileChanged = true;
            }

            if (tileChanged)
            {
                EditorUtility.SetDirty(wallTile);
                modified = true;
                report.AppendLine($"[+] Đã đồng bộ thuộc tính '{WallTilePath}'.");
            }
            else
            {
                report.AppendLine($"[=] '{WallTilePath}' đã đúng sẵn (idempotent).");
            }
        }

        return true;
    }

    private static bool IsValidSolidWhitePng(string assetPath)
    {
        if (!File.Exists(assetPath))
        {
            return false;
        }

        byte[] bytes = File.ReadAllBytes(assetPath);
        var probe = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
        try
        {
            if (!ImageConversion.LoadImage(probe, bytes))
            {
                return false;
            }

            if (probe.width != WallTextureSize || probe.height != WallTextureSize)
            {
                return false;
            }

            Color32[] pixels = probe.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                if (p.r != 255 || p.g != 255 || p.b != 255 || p.a != 255)
                {
                    return false;
                }
            }

            return true;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(probe);
        }
    }

    private static void WriteSolidWhitePng(string assetPath, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false);
        try
        {
            var pixels = new Color32[size * size];
            var white = new Color32(255, 255, 255, 255);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = white;
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            byte[] pngBytes = ImageConversion.EncodeToPNG(tex);
            File.WriteAllBytes(assetPath, pngBytes);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    private static bool SyncWallTextureImporter(TextureImporter importer)
    {
        bool changed = false;

        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }

        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            changed = true;
        }

        if (!Mathf.Approximately(importer.spritePixelsPerUnit, WallSpritePixelsPerUnit))
        {
            importer.spritePixelsPerUnit = WallSpritePixelsPerUnit;
            changed = true;
        }

        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            changed = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            changed = true;
        }

        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            changed = true;
        }

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        bool settingsChanged = false;

        if (settings.spriteMeshType != SpriteMeshType.FullRect)
        {
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settingsChanged = true;
        }

        if (settings.spriteAlignment != (int)SpriteAlignment.Center)
        {
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settingsChanged = true;
        }

        if (settings.spritePivot != new Vector2(0.5f, 0.5f))
        {
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            settingsChanged = true;
        }

        if (settingsChanged)
        {
            importer.SetTextureSettings(settings);
            changed = true;
        }

        return changed;
    }

    private static bool ApplyPaletteCleanup(Tile wallTile, out bool modified, StringBuilder report)
    {
        modified = false;

        GameObject paletteRoot = PrefabUtility.LoadPrefabContents(PalettePrefabPath);
        if (paletteRoot == null)
        {
            report.AppendLine($"[-] Không mở được prefab Palette '{PalettePrefabPath}'.");
            return false;
        }

        try
        {
            Tilemap paletteTilemap = FindPaletteTilemap(paletteRoot);
            if (paletteTilemap == null)
            {
                report.AppendLine($"[-] Không tìm thấy Tilemap trong '{PalettePrefabPath}'.");
                return false;
            }

            List<(Vector3Int pos, TileBase tile)> occupied = CaptureTilemapSnapshot(paletteTilemap);
            bool alreadyClean = occupied.Count == 1 &&
                                occupied[0].pos == Vector3Int.zero &&
                                occupied[0].tile == wallTile;

            if (!alreadyClean)
            {
                paletteTilemap.ClearAllTiles();
                paletteTilemap.CompressBounds();
                paletteTilemap.SetTile(Vector3Int.zero, wallTile);
                paletteTilemap.CompressBounds();
                EditorUtility.SetDirty(paletteTilemap);
                PrefabUtility.SaveAsPrefabAsset(paletteRoot, PalettePrefabPath);
                modified = true;
                report.AppendLine($"[+] Đã dọn {occupied.Count} tile cũ khỏi '{PalettePrefabPath}' và đặt duy nhất '{wallTile.name}' tại (0, 0, 0).");
            }
            else
            {
                report.AppendLine($"[=] '{PalettePrefabPath}' đã chỉ chứa '{wallTile.name}' (idempotent).");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(paletteRoot);
        }

        if (EnsureGridPaletteSubAsset(PalettePrefabPath, report))
        {
            modified = true;
        }

        return true;
    }

    private static bool RevertPaletteWallTile(Tile wallTile, out bool modified, StringBuilder report)
    {
        modified = false;
        if (wallTile == null)
        {
            report.AppendLine("[=] Không có WallTile.asset để gỡ khỏi Palette.");
            return true;
        }

        GameObject paletteRoot = PrefabUtility.LoadPrefabContents(PalettePrefabPath);
        if (paletteRoot == null)
        {
            report.AppendLine($"[-] Không mở được prefab Palette '{PalettePrefabPath}'.");
            return false;
        }

        try
        {
            Tilemap paletteTilemap = FindPaletteTilemap(paletteRoot);
            if (paletteTilemap == null)
            {
                report.AppendLine($"[-] Không tìm thấy Tilemap trong '{PalettePrefabPath}'.");
                return false;
            }

            int removedCount = 0;
            foreach (Vector3Int pos in paletteTilemap.cellBounds.allPositionsWithin)
            {
                if (paletteTilemap.GetTile(pos) == wallTile)
                {
                    paletteTilemap.SetTile(pos, null);
                    removedCount++;
                }
            }

            if (removedCount > 0)
            {
                paletteTilemap.CompressBounds();
                EditorUtility.SetDirty(paletteTilemap);
                PrefabUtility.SaveAsPrefabAsset(paletteRoot, PalettePrefabPath);
                modified = true;
                report.AppendLine($"[+] Đã gỡ {removedCount} ô '{wallTile.name}' khỏi '{PalettePrefabPath}'.");
            }
            else
            {
                report.AppendLine($"[=] '{PalettePrefabPath}' không chứa '{wallTile.name}' (idempotent).");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(paletteRoot);
        }

        if (EnsureGridPaletteSubAsset(PalettePrefabPath, report))
        {
            modified = true;
        }

        return true;
    }

    private static bool EnsureGridPaletteSubAsset(string palettePath, StringBuilder report)
    {
        if (HasGridPaletteSubAsset(palettePath))
        {
            return false;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(palettePath);
        if (prefab == null)
        {
            return false;
        }

        GridPalette gridPalette = ScriptableObject.CreateInstance<GridPalette>();
        gridPalette.name = "Palette Settings";
        gridPalette.cellSizing = GridPalette.CellSizing.Automatic;
        gridPalette.transparencySortMode = TransparencySortMode.Default;
        gridPalette.transparencySortAxis = new Vector3(0f, 0f, 1f);
        AssetDatabase.AddObjectToAsset(gridPalette, prefab);
        EditorUtility.SetDirty(prefab);
        report.AppendLine($"[+] Đã khôi phục sub-asset GridPalette cho '{palettePath}'.");
        return true;
    }

    private static bool HasGridPaletteSubAsset(string palettePath)
    {
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(palettePath))
        {
            if (asset is GridPalette)
            {
                return true;
            }
        }
        return false;
    }

    private static Tilemap FindPaletteTilemap(GameObject paletteRoot)
    {
        Transform layerTransform = paletteRoot.transform.Find(PaletteLayerName);
        if (layerTransform != null)
        {
            Tilemap layerTilemap = layerTransform.GetComponent<Tilemap>();
            if (layerTilemap != null)
            {
                return layerTilemap;
            }
        }

        return paletteRoot.GetComponentInChildren<Tilemap>(includeInactive: true);
    }

    private static bool ApplyWallsComponentsAndSorting(GameObject wallsObj, TilemapRenderer wallsRenderer, StringBuilder report)
    {
        bool modified = false;

        // Thêm Rigidbody2D Static trước CompositeCollider2D để tránh trạng thái Dynamic tạm thời.
        Rigidbody2D rb = wallsObj.GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            rb = wallsObj.AddComponent<Rigidbody2D>();
            modified = true;
            report.AppendLine($"[+] Đã thêm Rigidbody2D lên '{WallsObjectName}'.");
        }

        if (rb.bodyType != RigidbodyType2D.Static)
        {
            rb.bodyType = RigidbodyType2D.Static;
            EditorUtility.SetDirty(rb);
            modified = true;
            report.AppendLine($"[+] Đã đặt Rigidbody2D.bodyType = {RigidbodyType2D.Static}.");
        }

        TilemapCollider2D tilemapCollider = wallsObj.GetComponent<TilemapCollider2D>();
        if (tilemapCollider == null)
        {
            tilemapCollider = wallsObj.AddComponent<TilemapCollider2D>();
            modified = true;
            report.AppendLine($"[+] Đã thêm TilemapCollider2D lên '{WallsObjectName}'.");
        }

        if (tilemapCollider.compositeOperation != WallCompositeOperation)
        {
            tilemapCollider.compositeOperation = WallCompositeOperation;
            EditorUtility.SetDirty(tilemapCollider);
            modified = true;
            report.AppendLine($"[+] Đã đặt TilemapCollider2D.compositeOperation = {WallCompositeOperation}.");
        }

        CompositeCollider2D compositeCollider = wallsObj.GetComponent<CompositeCollider2D>();
        if (compositeCollider == null)
        {
            compositeCollider = wallsObj.AddComponent<CompositeCollider2D>();
            modified = true;
            report.AppendLine($"[+] Đã thêm CompositeCollider2D lên '{WallsObjectName}'.");
        }

        if (compositeCollider.geometryType != WallGeometryType)
        {
            compositeCollider.geometryType = WallGeometryType;
            EditorUtility.SetDirty(compositeCollider);
            modified = true;
            report.AppendLine($"[+] Đã đặt CompositeCollider2D.geometryType = {WallGeometryType}.");
        }

        if (compositeCollider.isTrigger)
        {
            compositeCollider.isTrigger = false;
            EditorUtility.SetDirty(compositeCollider);
            modified = true;
            report.AppendLine("[+] Đã đặt CompositeCollider2D.isTrigger = false.");
        }

        if (wallsRenderer.sortingLayerName != WallSortingLayerName)
        {
            wallsRenderer.sortingLayerName = WallSortingLayerName;
            EditorUtility.SetDirty(wallsRenderer);
            modified = true;
            report.AppendLine($"[+] Đã đặt TilemapRenderer.sortingLayerName = '{WallSortingLayerName}'.");
        }

        if (wallsRenderer.sortingOrder != WallSortingOrder_New)
        {
            wallsRenderer.sortingOrder = WallSortingOrder_New;
            EditorUtility.SetDirty(wallsRenderer);
            modified = true;
            report.AppendLine($"[+] Đã đặt TilemapRenderer.sortingOrder = {WallSortingOrder_New}.");
        }

        if (modified)
        {
            EditorUtility.SetDirty(wallsObj);
        }

        return modified;
    }

    private static bool RevertWallsComponentsAndSorting(GameObject wallsObj, TilemapRenderer wallsRenderer, StringBuilder report)
    {
        bool modified = false;

        // Phải gỡ CompositeCollider2D trước vì CompositeCollider2D có RequireComponent(Rigidbody2D).
        CompositeCollider2D compositeCollider = wallsObj.GetComponent<CompositeCollider2D>();
        if (compositeCollider != null)
        {
            UnityEngine.Object.DestroyImmediate(compositeCollider);
            modified = true;
            report.AppendLine($"[+] Đã gỡ CompositeCollider2D khỏi '{WallsObjectName}'.");
        }

        TilemapCollider2D tilemapCollider = wallsObj.GetComponent<TilemapCollider2D>();
        if (tilemapCollider != null)
        {
            UnityEngine.Object.DestroyImmediate(tilemapCollider);
            modified = true;
            report.AppendLine($"[+] Đã gỡ TilemapCollider2D khỏi '{WallsObjectName}'.");
        }

        Rigidbody2D rb = wallsObj.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            UnityEngine.Object.DestroyImmediate(rb);
            modified = true;
            report.AppendLine($"[+] Đã gỡ Rigidbody2D khỏi '{WallsObjectName}'.");
        }

        if (wallsRenderer.sortingLayerName != WallSortingLayerName)
        {
            wallsRenderer.sortingLayerName = WallSortingLayerName;
            EditorUtility.SetDirty(wallsRenderer);
            modified = true;
        }

        if (wallsRenderer.sortingOrder != WallSortingOrder_Revert)
        {
            wallsRenderer.sortingOrder = WallSortingOrder_Revert;
            EditorUtility.SetDirty(wallsRenderer);
            modified = true;
            report.AppendLine($"[+] Đã hoàn tác TilemapRenderer.sortingOrder = {WallSortingOrder_Revert}.");
        }

        if (modified)
        {
            EditorUtility.SetDirty(wallsObj);
        }

        return modified;
    }

    private static bool TryDeleteUnusedWallTileAssets(Scene scene, Tile wallTile, StringBuilder report)
    {
        if (wallTile != null && IsTileUsedInScene(scene, wallTile))
        {
            report.AppendLine(
                $"[~] Giữ lại '{WallTilePath}' và '{WallSpritePath}' vì Tilemap trong '{ScenePath}' đã có ô vẽ sử dụng WallTile (không làm hỏng tường đã vẽ).");
            return false;
        }

        bool modified = false;
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(WallTilePath) != null)
        {
            if (AssetDatabase.DeleteAsset(WallTilePath))
            {
                modified = true;
                report.AppendLine($"[+] Đã xoá '{WallTilePath}'.");
            }
        }

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(WallSpritePath) != null)
        {
            if (AssetDatabase.DeleteAsset(WallSpritePath))
            {
                modified = true;
                report.AppendLine($"[+] Đã xoá '{WallSpritePath}'.");
            }
        }

        if (AssetDatabase.IsValidFolder(TilesFolderPath) &&
            AssetDatabase.FindAssets(string.Empty, new[] { TilesFolderPath }).Length == 0)
        {
            if (AssetDatabase.DeleteAsset(TilesFolderPath))
            {
                modified = true;
                report.AppendLine($"[+] Đã xoá thư mục rỗng '{TilesFolderPath}'.");
            }
        }

        return modified;
    }

    private static bool IsTileUsedInScene(Scene scene, TileBase tile)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Tilemap tm in root.GetComponentsInChildren<Tilemap>(includeInactive: true))
            {
                if (tm.ContainsTile(tile))
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool VerifyAppliedState(
        Scene reloadedScene,
        int expectedWallLayer,
        List<(Vector3Int pos, TileBase tile)> expectedWallsTiles,
        StringBuilder report)
    {
        bool ok = true;

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(WallSpritePath);
        if (sprite == null)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: Thiếu Sprite '{WallSpritePath}'.");
            ok = false;
        }
        else
        {
            float unitW = sprite.rect.width / sprite.pixelsPerUnit;
            float unitH = sprite.rect.height / sprite.pixelsPerUnit;
            if (!Mathf.Approximately(unitW, 1f) || !Mathf.Approximately(unitH, 1f))
            {
                report.AppendLine($"[-] XÁC THỰC THẤT BẠI: Kích thước Sprite theo unit là {unitW}x{unitH}, kỳ vọng 1x1.");
                ok = false;
            }
            else
            {
                report.AppendLine($"[✓] Sprite '{WallSpritePath}': {sprite.rect.width}x{sprite.rect.height}px, PPU={sprite.pixelsPerUnit} -> {unitW}x{unitH} unit.");
            }
        }

        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath);
        if (tile == null || tile.sprite != sprite || tile.colliderType != Tile.ColliderType.Grid || !ColorsApproximatelyEqual(tile.color, WallTileColor))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: '{WallTilePath}' không khớp sprite / ColliderType.Grid / color.");
            ok = false;
        }
        else
        {
            report.AppendLine($"[✓] Tile '{WallTilePath}': sprite={tile.sprite.name}, colliderType={tile.colliderType}.");
        }

        if (!HasGridPaletteSubAsset(PalettePrefabPath))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: '{PalettePrefabPath}' thiếu sub-asset GridPalette.");
            ok = false;
        }

        GameObject paletteRoot = PrefabUtility.LoadPrefabContents(PalettePrefabPath);
        try
        {
            Tilemap paletteTilemap = paletteRoot != null ? FindPaletteTilemap(paletteRoot) : null;
            List<(Vector3Int pos, TileBase tile)> paletteTiles = paletteTilemap != null ? CaptureTilemapSnapshot(paletteTilemap) : new List<(Vector3Int, TileBase)>();
            if (paletteTiles.Count != 1 || paletteTiles[0].pos != Vector3Int.zero || paletteTiles[0].tile != tile)
            {
                report.AppendLine($"[-] XÁC THỰC THẤT BẠI: '{PalettePrefabPath}' hiện có {paletteTiles.Count} tile, kỳ vọng chỉ có 1 WallTile tại (0,0,0).");
                ok = false;
            }
            else
            {
                report.AppendLine($"[✓] Palette '{PalettePrefabPath}': chỉ có 1 tile '{tile.name}' tại (0, 0, 0), còn GridPalette sub-asset.");
            }
        }
        finally
        {
            if (paletteRoot != null) PrefabUtility.UnloadPrefabContents(paletteRoot);
        }

        if (!TryLocateGridAndWalls(reloadedScene, out Grid grid, out GameObject wallsObj, out Tilemap wallsTilemap, out TilemapRenderer wallsRenderer, report))
        {
            return false;
        }

        if (!ApproximatelyEqual(grid.cellSize, ExpectedGridCellSize))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: Grid.cellSize = {grid.cellSize}.");
            ok = false;
        }

        if (wallsObj.layer != expectedWallLayer)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: Walls.layer = '{LayerMask.LayerToName(wallsObj.layer)}', kỳ vọng '{WallLayerName}'.");
            ok = false;
        }

        TilemapCollider2D tc = wallsObj.GetComponent<TilemapCollider2D>();
        Rigidbody2D rb = wallsObj.GetComponent<Rigidbody2D>();
        CompositeCollider2D cc = wallsObj.GetComponent<CompositeCollider2D>();

        if (tc == null || tc.compositeOperation != WallCompositeOperation)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: TilemapCollider2D hoặc compositeOperation != {WallCompositeOperation}.");
            ok = false;
        }

        if (rb == null || rb.bodyType != RigidbodyType2D.Static)
        {
            report.AppendLine("[-] XÁC THỰC THẤT BẠI: Rigidbody2D hoặc bodyType != Static.");
            ok = false;
        }

        if (cc == null || cc.geometryType != WallGeometryType || cc.isTrigger)
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: CompositeCollider2D hoặc geometryType != {WallGeometryType} hoặc isTrigger=true.");
            ok = false;
        }

        if (wallsRenderer.sortingLayerName != WallSortingLayerName || wallsRenderer.sortingOrder != WallSortingOrder_New)
        {
            report.AppendLine(
                $"[-] XÁC THỰC THẤT BẠI: Sorting = ({wallsRenderer.sortingLayerName}, {wallsRenderer.sortingOrder}), " +
                $"kỳ vọng ({WallSortingLayerName}, {WallSortingOrder_New}).");
            ok = false;
        }

        List<(Vector3Int pos, TileBase tile)> wallsTilesAfter = CaptureTilemapSnapshot(wallsTilemap);
        if (!SnapshotsEqual(expectedWallsTiles, wallsTilesAfter))
        {
            report.AppendLine($"[-] XÁC THỰC THẤT BẠI: Nội dung ô của Walls bị thay đổi ({expectedWallsTiles.Count} -> {wallsTilesAfter.Count}).");
            ok = false;
        }
        else
        {
            report.AppendLine(
                $"[✓] Walls '{WallsObjectName}': Layer='{WallLayerName}', TilemapCollider2D({tc?.compositeOperation}), " +
                $"Rigidbody2D({rb?.bodyType}), CompositeCollider2D({cc?.geometryType}), Sorting=({wallsRenderer.sortingLayerName}, {wallsRenderer.sortingOrder}), " +
                $"số ô giữ nguyên={wallsTilesAfter.Count}.");
        }

        return ok;
    }

    private static bool VerifyRevertedState(
        Scene reloadedScene,
        bool hadWalls,
        List<(Vector3Int pos, TileBase tile)> expectedWallsTiles,
        StringBuilder report)
    {
        bool ok = true;

        if (hadWalls)
        {
            if (!TryLocateGridAndWalls(reloadedScene, out _, out GameObject wallsObj, out Tilemap wallsTilemap, out TilemapRenderer wallsRenderer, report))
            {
                return false;
            }

            if (wallsObj.GetComponent<TilemapCollider2D>() != null ||
                wallsObj.GetComponent<Rigidbody2D>() != null ||
                wallsObj.GetComponent<CompositeCollider2D>() != null)
            {
                report.AppendLine("[-] XÁC THỰC REVERT THẤT BẠI: Walls vẫn còn collider hoặc Rigidbody2D.");
                ok = false;
            }

            if (wallsRenderer.sortingLayerName != WallSortingLayerName || wallsRenderer.sortingOrder != WallSortingOrder_Revert)
            {
                report.AppendLine($"[-] XÁC THỰC REVERT THẤT BẠI: Sorting = ({wallsRenderer.sortingLayerName}, {wallsRenderer.sortingOrder}), kỳ vọng ({WallSortingLayerName}, {WallSortingOrder_Revert}).");
                ok = false;
            }

            List<(Vector3Int pos, TileBase tile)> wallsTilesAfter = CaptureTilemapSnapshot(wallsTilemap);
            if (!SnapshotsEqual(expectedWallsTiles, wallsTilesAfter))
            {
                report.AppendLine("[-] XÁC THỰC REVERT THẤT BẠI: Nội dung ô đã vẽ trên Walls bị thay đổi.");
                ok = false;
            }
            else
            {
                report.AppendLine($"[✓] Walls đã hoàn tác component & sorting ({WallSortingLayerName}, {WallSortingOrder_Revert}), giữ nguyên {wallsTilesAfter.Count} ô đã vẽ.");
            }
        }

        Tile wallTile = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath);
        if (wallTile != null)
        {
            GameObject paletteRoot = PrefabUtility.LoadPrefabContents(PalettePrefabPath);
            try
            {
                Tilemap paletteTilemap = paletteRoot != null ? FindPaletteTilemap(paletteRoot) : null;
                if (paletteTilemap != null && paletteTilemap.ContainsTile(wallTile))
                {
                    report.AppendLine($"[-] XÁC THỰC REVERT THẤT BẠI: '{PalettePrefabPath}' vẫn còn chứa WallTile.");
                    ok = false;
                }
                else
                {
                    report.AppendLine($"[✓] '{PalettePrefabPath}' không còn chứa WallTile.");
                }
            }
            finally
            {
                if (paletteRoot != null) PrefabUtility.UnloadPrefabContents(paletteRoot);
            }
        }

        if (!HasGridPaletteSubAsset(PalettePrefabPath))
        {
            report.AppendLine($"[-] XÁC THỰC REVERT THẤT BẠI: '{PalettePrefabPath}' thiếu sub-asset GridPalette.");
            ok = false;
        }

        return ok;
    }

    private static List<(Vector3Int pos, TileBase tile)> CaptureTilemapSnapshot(Tilemap tilemap)
    {
        var cells = new List<(Vector3Int pos, TileBase tile)>();
        foreach (Vector3Int pos in tilemap.cellBounds.allPositionsWithin)
        {
            TileBase t = tilemap.GetTile(pos);
            if (t != null)
            {
                cells.Add((pos, t));
            }
        }
        return cells;
    }

    private static bool SnapshotsEqual(List<(Vector3Int pos, TileBase tile)> a, List<(Vector3Int pos, TileBase tile)> b)
    {
        if (a == null || b == null || a.Count != b.Count)
        {
            return false;
        }

        for (int i = 0; i < a.Count; i++)
        {
            if (a[i].pos != b[i].pos || a[i].tile != b[i].tile)
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasSortingLayer(string layerName)
    {
        foreach (SortingLayer layer in SortingLayer.layers)
        {
            if (layer.name == layerName)
            {
                return true;
            }
        }
        return false;
    }

    private static bool ApproximatelyEqual(Vector3 a, Vector3 b)
    {
        return Mathf.Approximately(a.x, b.x) &&
               Mathf.Approximately(a.y, b.y) &&
               Mathf.Approximately(a.z, b.z);
    }

    private static bool ColorsApproximatelyEqual(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.002f &&
               Mathf.Abs(a.g - b.g) < 0.002f &&
               Mathf.Abs(a.b - b.b) < 0.002f &&
               Mathf.Abs(a.a - b.a) < 0.002f;
    }
}
