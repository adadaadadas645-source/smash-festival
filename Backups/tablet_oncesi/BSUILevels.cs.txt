using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// FOR TESTING: a page with every level open. Turn ShowAllLevels off before the game is released.
    public partial class BSUIController
    {
#if SF_STORE
        static readonly bool ShowAllLevels = false;
#else
        static readonly bool ShowAllLevels = true;
#endif
        const int LevelCount = 1000, LevelColumns = 5;
        const float LevelCell = 168f, LevelStep = 186f;

        class LevelCellUi
        {
            public RectTransform Rt;
            public Image Face;
            public Text Number;
            public int Level;
        }

        GameObject _levelsPage;
        RectTransform _levelsContent;
        ScrollRect _levelsScroll;
        readonly List<LevelCellUi> _levelCells = new List<LevelCellUi>();
        readonly int[] _levelHard = new int[LevelCount + 1];
        int _levelsTopRow = -1;

        void BuildLevelsButton()
        {
            if (!ShowAllLevels) return;
            MakeEventMedallion(_menuRoot.transform, "AllLevels", "btn_booster", "All Levels", new Vector2(1f, 1f), new Vector2(-22f, -550f), () => OpenLevels(BSGameManager.Instance.CurrentLevel));
            var star = MakeArt(_menuRoot.transform.Find("AllLevels/Art"), "Star", "Festival/icon_score_star", Color.white);
            star.raycastTarget = false;
            Center(star.rectTransform, new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(92f, 92f));
        }

        void BuildLevelsPage(Transform root)
        {
            _levelsPage = MakePage(root, "LevelsPage");
            var page = _levelsPage.transform;
            var view = new GameObject("Scroll", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            view.transform.SetParent(page, false);
            view.GetComponent<Image>().color = Color.clear;
            Stretch((RectTransform)view.transform, 0, 0, 0, 296);
            _levelsContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            _levelsContent.SetParent(view.transform, false);
            _levelsContent.anchorMin = new Vector2(0f, 1f);
            _levelsContent.anchorMax = Vector2.one;
            _levelsContent.pivot = new Vector2(0.5f, 1f);
            _levelsContent.sizeDelta = new Vector2(0f, LevelCount / LevelColumns * LevelStep + 110f);
            _levelsScroll = view.GetComponent<ScrollRect>();
            _levelsScroll.content = _levelsContent;
            _levelsScroll.viewport = (RectTransform)view.transform;
            _levelsScroll.horizontal = false;
            _levelsScroll.onValueChanged.AddListener(_ => LayLevels(false));

            // Only the rows in sight exist; they move along as the page scrolls.
            for (int i = 0; i < 16 * LevelColumns; i++)
            {
                var cell = new LevelCellUi();
                cell.Face = MakePanel(_levelsContent, "Cell", Fest("btn_toggle_on"), Color.white, false);
                cell.Rt = cell.Face.rectTransform;
                var btn = cell.Face.gameObject.AddComponent<Button>();
                btn.onClick.AddListener(() =>
                {
                    BSAudioManager.Instance?.PlayUi("tap");
                    BSGameManager.Instance.ReviewLevel(cell.Level);
                });
                cell.Number = MakeTxt(cell.Face.transform, "Number", "", 52, Color.white);
                Stretch(cell.Number.rectTransform, 10, 8, 10, 0);
                _levelCells.Add(cell);
            }
            MakeHeader(page, "All Levels", () => ClosePage(_levelsPage));
            _levelsPage.SetActive(false);
        }

        public void OpenLevels(int level)
        {
            if (!ShowAllLevels) return;
            _levelsScroll.velocity = Vector2.zero;
            float row = (Mathf.Clamp(level, 1, LevelCount) - 1) / LevelColumns;
            _levelsContent.anchoredPosition = new Vector2(0f, Mathf.Clamp((row - 2f) * LevelStep, 0f, _levelsContent.sizeDelta.y - 1600f));
            OpenPage(_levelsPage);
            LayLevels(true);
        }

        void LayLevels(bool all)
        {
            int rows = _levelCells.Count / LevelColumns;
            int top = Mathf.Clamp(Mathf.FloorToInt((_levelsContent.anchoredPosition.y - 40f) / LevelStep), 0, LevelCount / LevelColumns - rows);
            if (top == _levelsTopRow && !all) return;
            _levelsTopRow = top;
            int own = BSGameManager.Instance.CurrentLevel;
            for (int i = 0; i < _levelCells.Count; i++)
            {
                // Each row keeps its cells while it is in sight.
                int slot = i / LevelColumns, row = top + ((slot - top) % rows + rows) % rows, col = i % LevelColumns;
                var c = _levelCells[i];
                int level = row * LevelColumns + col + 1;
                Center(c.Rt, new Vector2(0.5f, 1f), new Vector2((col - 2) * LevelStep, -50f - LevelCell * 0.5f - row * LevelStep), new Vector2(LevelCell, LevelCell));
                if (c.Level == level && !all) continue;
                c.Level = level;
                c.Number.text = level.ToString();
                c.Number.color = level == own ? new Color(1f, 0.88f, 0.30f) : Color.white;
                int hard = LevelHardness(level);
                c.Face.sprite = Fest(hard >= 2 ? "btn_level_super" : hard == 1 ? "btn_level_hard" : "btn_toggle_on");
            }
        }

        int LevelHardness(int level)
        {
            if (_levelHard[level] == 0)
            {
                var data = BSLevelLoader.Load(level);
                _levelHard[level] = 1 + (data != null ? data.difficulty : 0);
            }
            return _levelHard[level] - 1;
        }
    }
}
