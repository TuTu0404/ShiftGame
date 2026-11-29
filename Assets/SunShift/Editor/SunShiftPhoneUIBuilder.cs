using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TMP_Text;
using Font = TMPro.TMP_FontAsset;

namespace SunShift.Editor
{
    // Materialises the phone UI into the open scene: a real Canvas, a real phone body and 4x5 real
    // button objects, all wired into SunShiftPhoneUI. The controller never creates objects at runtime,
    // so everything can be inspected, tweaked and saved like any other scene content.
    public static class SunShiftPhoneUIBuilder
    {
        const string SpriteFolder = "Assets/SunShift/UI";
        const string SpritePath = SpriteFolder + "/UI_Rounded.png";
        const int SpriteRadius = 32;

        static readonly string[] AppNames =
        {
            "Sun", "Shift", "Map", "Chat", "Mail", "Clock", "Music", "Photos", "Files", "Notes",
            "Bank", "Shop", "Transit", "News", "Weather", "Health", "Camera", "Calls", "Tasks", "Settings"
        };

        static readonly Color BodyColor = new Color(.07f, .08f, .10f, .96f);
        static readonly Color ScreenColor = new Color(.13f, .14f, .17f, 1f);
        static readonly Color NotchColor = new Color(.03f, .03f, .04f, 1f);
        static readonly Color GlyphColor = new Color(1f, 1f, 1f, .95f);
        static readonly Color LabelColor = new Color(1f, 1f, 1f, .72f);

        [MenuItem("Sun Shift/Build Phone UI")]
        public static void BuildPhoneUi()
        {
            var sprite = EnsureRoundedSprite();
            var font = UiFont();
            if (sprite == null || font == null)
            {
                Debug.LogError("Sun Shift: could not create the phone UI assets.");
                return;
            }

            var ui = Object.FindObjectOfType<SunShiftPhoneUI>();
            if (ui == null)
            {
                var host = new GameObject("PhoneUI", typeof(RectTransform), typeof(Canvas));
                Undo.RegisterCreatedObjectUndo(host, "Build Phone UI");
                ui = Undo.AddComponent<SunShiftPhoneUI>(host);
            }

            var canvas = ui.GetComponent<Canvas>();
            if (canvas == null) canvas = Undo.AddComponent<Canvas>(ui.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            var scaler = ui.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(ui.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = .5f;

            if (ui.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(ui.gameObject);
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                Undo.RegisterCreatedObjectUndo(events, "Build Phone UI");
            }

            // Rebuild from scratch so the grid always matches the component's column and row counts.
            for (int i = ui.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(ui.transform.GetChild(i).gameObject);

            Undo.RecordObject(ui, "Build Phone UI");

            var device = NewRect(ui.transform, "Device");
            ui.device = device;

            var body = NewImage(device, "Body", BodyColor, sprite, false);
            Stretch(body.rectTransform);
            ui.body = body;

            ui.screen = NewImage(device, "Screen", ScreenColor, sprite, false);
            ui.notch = NewImage(device, "Notch", NotchColor, sprite, false);
            ui.statusTime = NewText(device, "StatusTime", "9:41", 15, TextAnchor.MiddleLeft, GlyphColor, font);
            ui.launcherTime = NewText(device, "LauncherTime", "00:00", 58, TextAnchor.MiddleCenter, GlyphColor, font);
            ui.statusBattery = NewText(device, "StatusBattery", "100%", 12, TextAnchor.MiddleRight,
                new Color(1f, 1f, 1f, .75f), font);
            ui.dock = NewImage(device, "Dock", new Color(1f, 1f, 1f, .08f), sprite, false);
            ui.homeBar = NewImage(device, "HomeBar", new Color(1f, 1f, 1f, .45f), sprite, false);
            ui.dots = new[]
            {
                NewImage(device, "Dot_0", new Color(1f, 1f, 1f, .8f), sprite, false),
                NewImage(device, "Dot_1", new Color(1f, 1f, 1f, .3f), sprite, false)
            };
            ui.readout = NewText(device, "Readout", "", 11, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, .55f), font);

            int count = Mathf.Clamp(ui.columns, 2, 6) * Mathf.Clamp(ui.rows, 2, 7);
            count = Mathf.Min(count, AppNames.Length);
            ui.tiles = new Image[count];
            ui.glyphs = new Text[count];
            ui.labels = new Text[count];

            for (int i = 0; i < count; i++)
            {
                string app = AppNames[i];
                var tile = NewImage(device, "App_" + i + "_" + app, AppColor(i), sprite, true);
                var button = Undo.AddComponent<Button>(tile.gameObject);
                button.targetGraphic = tile;

                var glyph = NewText(tile.transform, "Glyph", app.Substring(0, 1), 20, TextAnchor.MiddleCenter, GlyphColor, font);
                Stretch(glyph.rectTransform);

                // Labels are siblings of the tile: they sit in phone space and must not be clipped by
                // the tile rect once the icons shrink.
                var label = NewText(device, "Label_" + i + "_" + app, app, 10, TextAnchor.UpperCenter, LabelColor, font);

                ui.tiles[i] = tile;
                ui.glyphs[i] = glyph;
                ui.labels[i] = label;
            }

            ui.useScriptLayout = true;
            ui.ApplyLayout();
            InstallApps(ui);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            Selection.activeGameObject = ui.gameObject;
            Debug.Log("Sun Shift: phone UI built in the scene (" + count + " tiles). Press B in play mode to toggle the size.", ui);
        }

        [MenuItem("Sun Shift/Install Phone Apps", true)]
        static bool CanInstallApps() => SelectedPhone() != null && !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("Sun Shift/Install Phone Apps")]
        static void InstallSelectedApps() => InstallApps(SelectedPhone());

        static SunShiftPhoneUI SelectedPhone()
        {
            return Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponentInParent<SunShiftPhoneUI>()
                : null;
        }

        static void InstallApps(SunShiftPhoneUI ui)
        {
            if (ui == null || ui.device == null || ui.tiles == null) return;
            const string action = "Install Phone Apps";
            Undo.SetCurrentGroupName(action);
            Undo.RegisterFullObjectHierarchyUndo(ui.gameObject, action);
            var apps = ui.GetComponent<SunShiftPhoneApps>();
            if (apps == null) apps = Undo.AddComponent<SunShiftPhoneApps>(ui.gameObject);
            if (apps.HasAuthoredTicketHome)
            {
                SunShiftPhonePagesBuilder.EnsurePages(apps);
                return;
            }

            int count = Mathf.Min(ui.tiles.Length, SunShiftPhoneApps.LauncherLabels.Length);
            ui.launcherAppCount = count;
            ui.appDisplayOrder = new[] { 0, 1, 3, 4, 5, 6, 7, 10, 8, 2, 9 };
            ui.rows = Mathf.Max(2, Mathf.CeilToInt(count / (float)ui.columns));
            if (ui.launcherTime == null)
                ui.launcherTime = NewText(ui.device, "LauncherTime", "00:00", 58,
                    TextAnchor.MiddleCenter, GlyphColor, UiFont());
            if (ui.clockSunlight == null)
            {
                var game = Object.FindObjectOfType<SunShiftPrototype>();
                ui.clockSunlight = game != null ? game.sunlight : RenderSettings.sun;
            }
            ui.showPageDots = false;
            ui.showDebugReadout = false;
            if (ui.screen != null) ui.screen.color = new Color32(23, 32, 50, 255);

            for (int i = 0; i < count; i++)
            {
                var tile = ui.tiles[i];
                if (tile == null) continue;
                string name = SunShiftPhoneApps.LauncherLabels[i];
                tile.gameObject.name = "App_" + i + "_" + name;
                tile.color = SunShiftPhoneApps.LauncherColor(i);
                tile.raycastTarget = true;
                var button = tile.GetComponent<Button>();
                if (button == null) button = Undo.AddComponent<Button>(tile.gameObject);
                button.targetGraphic = tile;
                if (i < ui.labels.Length && ui.labels[i] != null)
                {
                    ui.labels[i].color = GlyphColor;
                    ui.labels[i].gameObject.name = "Label_" + i + "_" + name;
                }
                if (i < ui.glyphs.Length && ui.glyphs[i] != null) ui.glyphs[i].text = "";

                var icon = tile.GetComponentInChildren<SunShiftPhoneIcon>(true);
                if (icon == null)
                {
                    var iconRect = NewRect(tile.transform, "Icon");
                    Stretch(iconRect);
                    icon = Undo.AddComponent<SunShiftPhoneIcon>(iconRect.gameObject);
                }
                if (icon.GetComponent<CanvasRenderer>() == null)
                    Undo.AddComponent<CanvasRenderer>(icon.gameObject);
                icon.rectTransform.anchorMin = Vector2.one * .17f;
                icon.rectTransform.anchorMax = Vector2.one * .83f;
                icon.color = i == (int)SunShiftPhoneApp.Food ? new Color32(45, 36, 23, 255) : Color.white;
                icon.raycastTarget = false;
                icon.SetApp((SunShiftPhoneApp)i);
            }

            ui.ApplyLayout();
            MaterializeTickets(apps);
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        }

        // Upgrade an existing phone in place, keeping its scene references and delivery data.
        public static void MaterializeTickets(SunShiftPhoneApps apps)
        {
            if (apps == null || EditorApplication.isPlayingOrWillChangePlaymode) return;
            apps.BakeTicketHome();
            SunShiftPhonePagesBuilder.EnsurePages(apps);
            EditorUtility.SetDirty(apps);
            EditorSceneManager.MarkSceneDirty(apps.gameObject.scene);
        }

        // ---------- helpers ----------

        static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Build Phone UI");
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            return rt;
        }

        static Image NewImage(Transform parent, string name, Color color, Sprite sprite, bool raycast)
        {
            var rt = NewRect(parent, name);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        static Text NewText(Transform parent, string name, string content, int size, TextAnchor anchor, Color color, Font font)
        {
            var rt = NewRect(parent, name);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = content;
            text.fontSize = size;
            text.alignment = SunShiftPhoneTypography.Alignment(anchor);
            text.color = color;
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static Font UiFont()
        {
            return SunShiftPhoneTypography.Font;
        }

        static Color AppColor(int index)
        {
            // Golden-angle hues keep neighbouring tiles distinct without a hand-picked palette.
            float hue = Mathf.Repeat(index * .381966f + .05f, 1f);
            return Color.HSVToRGB(hue, .52f, .88f);
        }

        // One white rounded square with a 32px slice border. Every corner radius on the phone comes
        // from Image.pixelsPerUnitMultiplier, so this single asset serves body, dock, tiles and dots.
        static Sprite EnsureRoundedSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(SpriteFolder))
                AssetDatabase.CreateFolder("Assets/SunShift", "UI");

            int r = SpriteRadius;
            int size = r * 2 + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + .5f;
                    float py = y + .5f;
                    float dx = Mathf.Max(r - px, px - (size - r), 0f);
                    float dy = Mathf.Max(r - py, py - (size - r), 0f);
                    float alpha = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            if (importer == null) return null;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteBorder = new Vector4(r, r, r, r);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }
    }
}
