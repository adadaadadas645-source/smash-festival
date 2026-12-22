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
        const string JumpDir = "Assets/BoomSmash/JumpRace/Resources/UI/Festival/"; // the Jump Race's own folder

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
            // Jump Race (Design/ziplama_ekranlari_promptlari.md)
            { "jump_card_frame",     new Vector4(160, 160, 160, 160) },
            { "jump_cream_box",      new Vector4(90, 90, 90, 90) },
            { "jump_stat_pill",      new Vector4(80, 0, 80, 0) },
            { "jump_hud_bar",        new Vector4(130, 130, 130, 130) },
            { "jump_progress_track", new Vector4(60, 0, 60, 0) },
            { "jump_progress_fill",  new Vector4(60, 0, 60, 0) },
            // The Update card (Design/guncelleme_ekrani.md): the top with the picture window keeps its shape, the blue under it stretches
            { "update_panel_frame",  new Vector4(120, 130, 120, 720) },
        };

        const string GameplayDir = "Assets/BoomSmash/Resources/Gameplay/";

        const string ItemsDir = "Assets/BoomSmash/Resources/Items/";

        public override uint GetVersion() => 3;

        void OnPreprocessTexture()
        {
            // The pieces' pictures at 6x6 on Android, as the rest: at the finest setting one of them took over 5 MB.
            if (assetPath.StartsWith(ItemsDir))
            {
                var item = (TextureImporter)assetImporter;
                var android = item.GetPlatformTextureSettings("Android");
                android.overridden = true;
                // A piece is some 130 pixels wide on a phone: what was painted larger only fills the phone's memory.
                item.GetSourceTextureWidthAndHeight(out int w, out int h);
                android.maxTextureSize = w == h ? 512 : 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.compressionQuality = 100;
                item.SetPlatformTextureSettings(android);
                return;
            }
            bool gameplay = assetPath.StartsWith(GameplayDir);
            if (!gameplay && !assetPath.StartsWith(Dir) && !assetPath.StartsWith(JumpDir)) return;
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
            imp.maxTextureSize = assetPath.EndsWith("splash_bg.png") ? 4096 : 2048; // the splash fills the screen pixel for pixel

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = Borders.TryGetValue(Path.GetFileNameWithoutExtension(assetPath), out var b) ? b : Vector4.zero;
            imp.SetTextureSettings(s);
            if (gameplay && Path.GetFileName(assetPath).StartsWith("bg_"))
            {
                // Soft painted views behind the game.
                var far = imp.GetPlatformTextureSettings("Android");
                far.overridden = true;
                far.maxTextureSize = imp.maxTextureSize;
                far.format = TextureImporterFormat.ASTC_8x8;
                far.compressionQuality = 100;
                imp.SetPlatformTextureSettings(far);
            }
        }
    }
}
