using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

/// Hàm dùng chung cho các công cụ dựng UI pixel (Daily Login, ...).
public static class UIBuildKit
{
    public const string X4 = "Assets/Sprites/ui_sprites_pixel/4x/";
    public const string FontPath = "Assets/Fonts/PressStart2P-Regular SDF.asset";

    public static readonly Color Cream = new Color32(0xFF, 0xF4, 0xE6, 255);
    public static readonly Color Muted = new Color32(0xB9, 0xA5, 0x8F, 255);
    public static readonly Color Yellow = new Color32(0xF5, 0xD9, 0x0A, 255);
    public static readonly Color DarkText = new Color32(0x2A, 0x1D, 0x18, 255);

    public static TMP_FontAsset Font;

    public static bool LoadFont()
    {
        Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        return Font != null;
    }

    public static void FixImport(string path)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        bool changed = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
        if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
        if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
        if (changed) imp.SaveAndReimport();
    }

    public static void EnsureBorder(string path, float border)
    {
        TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
        factory.Init();
        ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(imp);
        if (provider == null) return;

        provider.InitSpriteEditorDataProvider();
        SpriteRect[] rects = provider.GetSpriteRects();
        Vector4 want = new Vector4(border, border, border, border);
        bool changed = false;
        foreach (SpriteRect r in rects)
            if (r.border != want) { r.border = want; changed = true; }
        if (!changed) return;

        provider.SetSpriteRects(rects);
        provider.Apply();
        imp.SaveAndReimport();
    }

    public static Sprite Load(string path, List<string> missing)
    {
        Sprite s = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (s == null) missing.Add(path);
        return s;
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Stretch(RectTransform r, float left, float bottom, float right, float top)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
    }

    /// Đặt theo tâm parent: (x, y) với y hướng LÊN.
    public static void PlaceC(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
    }

    public static Image AddImage(RectTransform r, Sprite sprite, Color color, bool sliced)
    {
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        img.type = (sliced && sprite != null) ? Image.Type.Sliced : Image.Type.Simple;
        return img;
    }

    public static TextMeshProUGUI AddText(RectTransform r, string text, float size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    /// Nút dùng 3 sprite (thường / hover / nhấn). Trả về Button; label nằm ở object con "Label".
    public static Button MakeButton(RectTransform rt, Sprite normal, Sprite hover, Sprite pressed,
                                    string label, float fontSize, Color labelColor,
                                    out Image image, out TMP_Text labelText)
    {
        image = AddImage(rt, normal, Color.white, true);
        image.raycastTarget = true;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = image;
        b.transition = Selectable.Transition.SpriteSwap;
        b.spriteState = new SpriteState
        {
            highlightedSprite = hover,
            selectedSprite = hover,
            pressedSprite = pressed,
            disabledSprite = normal
        };

        RectTransform l = NewRect("Label", rt);
        Stretch(l, 0, 0, 0, 0);
        labelText = AddText(l, label, fontSize, labelColor, TextAlignmentOptions.Center);
        return b;
    }

    public static void SetRef(SerializedObject so, string field, Object value)
    {
        SerializedProperty p = so.FindProperty(field);
        if (p == null)
        {
            Debug.LogWarning("[UIBuildKit] Không thấy field '" + field + "' trong " + so.targetObject.GetType().Name);
            return;
        }
        p.objectReferenceValue = value;
    }
}
