using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Tự cài đặt import cho sprite UI trong Assets/Sprites/UI:
// Sprite (2D and UI), Bilinear, không nén, không mipmap, FullRect, kèm viền 9-slice cho các file *_9s.
// Chỉ áp dụng cho asset mới import. Muốn áp dụng lại cho cả thư mục: Tools > Apply UI Sprite Import Settings.
public class UIAssetImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Sprites/UI/";
    private static bool _force;

    // Viền 9-slice theo thứ tự (left, bottom, right, top), đơn vị pixel của ảnh
    private static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
    {
        { "button_gray_9s", new Vector4(28, 36, 28, 28) },
        { "button_gray_pressed_9s", new Vector4(28, 36, 28, 28) },
        { "button_green_9s", new Vector4(28, 36, 28, 28) },
        { "button_green_pressed_9s", new Vector4(28, 36, 28, 28) },
        { "button_orange_9s", new Vector4(28, 36, 28, 28) },
        { "button_orange_pressed_9s", new Vector4(28, 36, 28, 28) },
        { "button_red_9s", new Vector4(28, 36, 28, 28) },
        { "button_red_pressed_9s", new Vector4(28, 36, 28, 28) },
        { "panel_dark_9s", new Vector4(40, 40, 40, 40) },
        { "panel_light_9s", new Vector4(28, 28, 28, 28) },
        { "slider_bg_9s", new Vector4(16, 16, 16, 16) },
        { "slider_fill_9s", new Vector4(16, 16, 16, 16) }
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder)) return;

        TextureImporter importer = (TextureImporter)assetImporter;
        // Không ghi đè chỉnh sửa tay của bạn về sau, trừ khi chạy menu Apply
        if (!_force && !importer.importSettingsMissing) return;

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 100;
        importer.filterMode = FilterMode.Bilinear;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);

        string key = Path.GetFileNameWithoutExtension(assetPath);
        if (Borders.TryGetValue(key, out Vector4 border))
        {
            importer.spriteBorder = border;
        }
    }

    [MenuItem("Tools/Apply UI Sprite Import Settings")]
    private static void ApplyToAll()
    {
        _force = true;
        try
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/UI" });
            foreach (string guid in guids)
            {
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            }
            Debug.Log("[UIAssetImporter] Đã áp dụng import settings cho " + guids.Length + " sprite UI.");
        }
        finally
        {
            _force = false;
        }
        AssetDatabase.Refresh();
    }
}
