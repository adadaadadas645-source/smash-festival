using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace BoomSmash.EditorTools
{
    /// Imports everything in Resources/UI/Festival and Resources/Gameplay as sprites and applies slice borders to resizable pieces.
    public class BSFestivalSpriteImporter : AssetPostprocessor
    {
        const string Dir = "Assets/BoomSmash/Resources/UI/Festival/";

        // left, bottom, right, top (pixels of the imported PNG)
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "ui_counter",        new Vector4(56, 0, 56, 0) },
            { "ui_badge_label",    new Vector4(40, 0, 40, 0) },
            { "ui_name_field",     new Vector4(60, 0, 60, 0) },
            { "btn_green_large",   new Vector4(175, 0, 175, 0) },
            { "btn_blue_large",    new Vector4(170, 0, 170, 0) },
            { "btn_purple_large",  new Vector4(170, 0, 170, 0) },
            { "btn_red_large",     new Vector4(175, 0, 175, 0) },
            { "btn_price",         new Vector4(125, 0, 125, 0) },
            { "ui_popup_panel",    new Vector4(170, 170, 170, 170) },
            { "ui_profile_card",   new Vector4(110, 110, 110, 110) },
            { "ui_avatar_tray",    new Vector4(100, 100, 100, 100) },
            { "ui_settings_panel", new Vector4(100, 100, 100, 100) },
            { "btn_dark_small",    new Vector4(100, 0, 100, 0) },
            { "ui_coin_row",       new Vector4(70, 0, 70, 0) },
            { "ui_reward_tile",    new Vector4(80, 80, 80, 80) },
            { "ui_offer_panel",    new Vector4(110, 110, 110, 110) },
            { "ui_timer",          new Vector4(90, 0, 90, 0) },
            { "ui_nav_tab_active", new Vector4(0, 0, 0, 200) },
            { "ui_level_tag",      new Vector4(95, 0, 95, 0) },
            { "rank_panel",        new Vector4(110, 110, 110, 110) },
            { "rank_row",          new Vector4(90, 0, 90, 0) },
            { "rank_row_me",       new Vector4(80, 0, 80, 0) },
            { "rank_tab_on",       new Vector4(95, 0, 95, 0) },
            { "rank_tab_off",      new Vector4(95, 0, 95, 0) },
            { "prop_table_edge",   new Vector4(170, 0, 170, 0) },
            { "prop_table_pole",   new Vector4(0, 96, 0, 84) },
        };

        const string GameplayDir = "Assets/BoomSmash/Resources/Gameplay/";

        void OnPreprocessTexture()
        {
            bool gameplay = assetPath.StartsWith(GameplayDir);
            if (!gameplay && !assetPath.StartsWith(Dir)) return;
            var imp = (TextureImporter)assetImporter;
            if (gameplay && Path.GetFileName(assetPath).StartsWith("tex_"))
            {
                // Surface textures for 3D meshes.
                imp.textureType = TextureImporterType.Default;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 8;
                imp.sRGBTexture = !assetPath.Contains("tex_water"); // numbers, not colours
                return;
            }
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = 2048;

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var b) ? b : Vector4.zero;
            imp.SetTextureSettings(s);
        }
    }
}
