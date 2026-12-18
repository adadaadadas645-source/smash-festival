using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public enum BSObstacleKind { None, Shield, Propeller, Hammer, Bridge, Gears, Mace }

    /// Which levels have a table that moves, a wagon or an obstacle (Resources/Levels/Spread.txt). What is not listed
    /// there stands still, whatever its level file says: the new things come slowly, with calm levels between them.
    public struct BSLevelSpread
    {
        public bool Slide, Spin, Lift, Wagon;
        /// The movement is ours: the level file has none for this table.
        public bool Added;
        public BSObstacleKind Obstacle;

        static Dictionary<int, BSLevelSpread> _all;

        public static BSLevelSpread Of(int level)
        {
            if (_all == null) Load();
            return _all.TryGetValue(level, out var s) ? s : default;
        }

        static void Load()
        {
            _all = new Dictionary<int, BSLevelSpread>();
            var file = Resources.Load<TextAsset>("Levels/Spread");
            if (file == null) return;
            foreach (var line in file.text.Split('\n'))
            {
                var f = line.Trim().Split(',');
                if (f.Length < 3 || !int.TryParse(f[0], out int level)) continue;
                _all[level] = new BSLevelSpread
                {
                    Slide = f[1].Contains("slide"),
                    Spin = f[1].Contains("spin"),
                    Lift = f[1].Contains("lift"),
                    Wagon = f[1].Contains("wagon"),
                    Added = f[1].EndsWith("!"),
                    Obstacle = System.Enum.TryParse(f[2], true, out BSObstacleKind k) ? k : BSObstacleKind.None,
                };
            }
        }
    }
}
