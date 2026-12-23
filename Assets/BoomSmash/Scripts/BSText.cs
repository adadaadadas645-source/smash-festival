using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// A label that shows its words in the language in use (<see cref="BSLoc"/>). Made only while a language other than English
    /// is in use; with the switch off every label is the plain Text it always was.
    ///
    /// A translation that comes out wider than the English (or, for words that wrap, taller) is drawn smaller round its own
    /// alignment point until it takes no more room than the English did, but never below <see cref="MinScale"/>.
    public class BSText : Text
    {
        const float MinScale = 0.55f;

        /// Words typed by the player (names, the account's fields): shown as they are.
        public bool Raw;

        string _english; // the English words when they were translated, else null

        public override string text
        {
            get => base.text;
            set
            {
                string shown = Raw ? value : BSLoc.T(value);
                _english = shown == value ? null : value;
                base.text = shown;
            }
        }

        /// The player's own words on this label, if it is one.
        public static void Keep(Text t)
        {
            if (t is BSText b) b.Raw = true;
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            base.OnPopulateMesh(toFill);
            if (_english == null || font == null || resizeTextForBestFit || toFill.currentVertCount == 0) return;
            float scale = Fit();
            if (scale >= 0.999f) return;

            var r = GetPixelAdjustedRect();
            var a = Point(alignment);
            var at = new Vector3(r.xMin + r.width * a.x, r.yMin + r.height * a.y, 0f);
            var v = new UIVertex();
            for (int i = 0; i < toFill.currentVertCount; i++)
            {
                toFill.PopulateUIVertex(ref v, i);
                v.position = at + (v.position - at) * scale;
                toFill.SetUIVertex(v, i);
            }
        }

        float Fit()
        {
            var gen = cachedTextGeneratorForLayout;
            var r = GetPixelAdjustedRect();
            float ppu = pixelsPerUnit;
            if (ppu <= 0f) ppu = 1f;
            float now, english, room;
            if (horizontalOverflow == HorizontalWrapMode.Wrap && r.width > 1f)
            {
                var s = GetGenerationSettings(new Vector2(r.width, 0f));
                now = gen.GetPreferredHeight(text, s) / ppu;
                english = gen.GetPreferredHeight(_english, s) / ppu;
                room = Mathf.Max(r.height, english);
            }
            else
            {
                var s = GetGenerationSettings(Vector2.zero);
                now = gen.GetPreferredWidth(text, s) / ppu;
                english = gen.GetPreferredWidth(_english, s) / ppu;
                room = Mathf.Max(r.width, english);
            }
            if (now <= room || now <= 0f) return 1f;
            return Mathf.Max(MinScale, room / now);
        }

        static Vector2 Point(TextAnchor a)
        {
            int i = (int)a;
            return new Vector2((i % 3) * 0.5f, 1f - (i / 3) * 0.5f);
        }
    }
}
