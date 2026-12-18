using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    public enum BSGameState
    {
        Menu,
        Warmup,
        Playing,
        Win,
        FailOffer
    }

    public class BSGameManager : MonoBehaviour
    {
        public static BSGameManager Instance { get; private set; }

        public BSObjectRegistry Registry;
        public BSCannon Cannon;
        public BSUIController UI;
        public Camera MainCamera;
        public Transform StagesRoot;

        public BSGameState State { get; private set; } = BSGameState.Menu;
        public int CurrentLevel { get; private set; } = 1;
        public int Difficulty { get; private set; }
        public int BallsLeft { get; private set; }
        public int TotalObjects { get; private set; }
        public int ClearedObjects { get; private set; }
        public int Coins { get; private set; } = 500;
        public int Lives { get; private set; } = 5;
        public int WinStreak { get; private set; }
        public int RocketCount { get; private set; } = 2;
        public float ActiveTableZ { get; private set; }
        /// Behind this nothing stands any more, and below this nothing is in play: a ball past either is only falling.
        public float BehindTablesZ { get; private set; }
        public float TableTopY { get; private set; }
        /// True once something has been fired at the current level.
        public bool StackDisturbed { get; private set; }

        public bool CanFire => State == BSGameState.Playing && BallsLeft > 0 && !HoldFire;

        // ---- What the powers (BSUIPowers.cs) ask of the game.
        public bool HoldFire { get; set; }   // nothing is fired while one is being shown or the wand is out
        public bool FreeShots { get; set; }  // Unlimited Balls: shots cost nothing
        public bool GiantNext { get; set; }  // the next shot is the giant ball

        public void ShowCannon(int which) => _art?.ShowCannon(which);

        public void GiantLanded(Vector3 at)
        {
            BSGameplayArt.GiantCloud(at);
            BSAudioManager.Instance?.Play("smash", 1f);
            UI?.PowerLanded();
            Jolt(3.5f);
        }

        Vector3 _shift;
        Coroutine _jolt;

        /// The view knocked aside by a blow and back, in points of the screen: Royal Smash's strength and times.
        void Jolt(float points)
        {
            if (_jolt != null) StopCoroutine(_jolt);
            _jolt = StartCoroutine(JoltRun(points));
        }

        IEnumerator JoltRun(float points)
        {
            float perPoint = 2f * Vector3.Distance(MainCamera.transform.position, new Vector3(0f, 0f, ActiveTableZ)) * Mathf.Tan(MainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) / 874f;
            float from = 0f;
            foreach (var (to, seconds) in new[] { (1f, 0.03f), (-0.6f, 0.045f), (0.3f, 0.045f), (0f, 0.06f) })
            {
                for (float t = 0f; t < seconds; t += Time.deltaTime)
                {
                    ShiftView(Mathf.Lerp(from, to, t / seconds) * points * perPoint);
                    yield return null;
                }
                from = to;
            }
            ShiftView(0f);
            _jolt = null;
        }

        void ShiftView(float by)
        {
            var cam = MainCamera.transform;
            Vector3 to = cam.right * -by + cam.up * (by * 0.5f);
            cam.position += to - _shift;
            _shift = to;
        }

        /// The middle of the top of the stack.
        public Vector3 StackTopPoint()
        {
            var top = Topmost(1);
            return top.Count > 0 ? top[0].transform.position + Vector3.up * 0.5f : new Vector3(0f, TableTopY + 1f, ActiveTableZ);
        }

        List<BSSmashObject> Topmost(int n)
        {
            var standing = _liveObjects.FindAll(o => o != null && !o.IsCleared);
            standing.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            if (standing.Count > n) standing.RemoveRange(n, standing.Count - n);
            return standing;
        }

        public void ClearTopmost(int n)
        {
            StackDisturbed = true;
            _outOfBallsTimer = 0f;
            foreach (var o in Topmost(n))
            {
                BSGameplayArt.Hit(o.transform.position);
                o.Enchant();
            }
        }

        // ---- Unlimited lives for a while: giving a level up costs none.
        public int EndlessLivesSeconds => (int)System.Math.Max(0L, EndlessUntil - NowSeconds);
        static long EndlessUntil => long.TryParse(PlayerPrefs.GetString("bs_endless_lives", "0"), out var t) ? t : 0L;

        public void AddEndlessLives(int minutes)
        {
            PlayerPrefs.SetString("bs_endless_lives", (System.Math.Max(NowSeconds, EndlessUntil) + minutes * 60L).ToString());
            PlayerPrefs.Save();
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        public bool HasLife => Lives > 0 || EndlessLivesSeconds > 0;

        public bool Spend(int cost)
        {
            if (Coins < cost) return false;
            Coins -= cost;
            SaveState();
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
            return true;
        }

        readonly List<BSSmashObject> _liveObjects = new List<BSSmashObject>();
        GameObject _stageContainer;
        float _outOfBallsTimer;
        BSGameplayArt _art;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            Application.targetFrameRate = 60; // a phone gives 30 unless asked

            // Boom Smash PhysX tuning: 100 Hz, Gravity -25, 50/12 solver iterations.
            Physics.gravity = new Vector3(0f, -25f, 0f);
            Time.fixedDeltaTime = 0.01f;
            Physics.defaultSolverIterations = 50;
            Physics.defaultSolverVelocityIterations = 12;

            if (Registry == null) Registry = Resources.Load<BSObjectRegistry>("BSObjectRegistry");
            if (MainCamera == null) MainCamera = Camera.main;

            CurrentLevel = Mathf.Max(1, PlayerPrefs.GetInt("bs_level", 1));
            Difficulty = DifficultyOf(CurrentLevel);
            Coins = PlayerPrefs.GetInt("bs_coins", 500);
            Lives = Mathf.Clamp(PlayerPrefs.GetInt("bs_lives", MaxLives), 0, MaxLives);
            long.TryParse(PlayerPrefs.GetString("bs_life_timer", "0"), out _lifeTimerStart);
            WinStreak = Mathf.Max(0, PlayerPrefs.GetInt("bs_streak", 0));
            RocketCount = Mathf.Max(0, PlayerPrefs.GetInt("bs_rockets", 2));
            // The app was closed in the middle of a try: that one is lost too.
            if (TryBegun)
            {
                BSDuckRace.Lost();
                BSBalloon.Lost();
                PlayerPrefs.Save();
            }
        }

        void Start()
        {
            _art = BSGameplayArt.Create(MainCamera, Cannon);
            if (UI != null) UI.BuildUi();
            // Open directly on the Boom Smash Home Screen.
            OpenMenu();
            // Nothing goes to the server before the player has accepted the terms (BSUILegal.cs).
            if (BSUIController.TermsAccepted) BSBackend.Begin();
            BSPurchases.Begin();
        }

        public const int MaxLives = 5;
        const int LifeRefillSeconds = 30 * 60;
        long _lifeTimerStart;

        static long NowSeconds => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public int SecondsToNextLife => Lives >= MaxLives || _lifeTimerStart == 0
            ? 0
            : Mathf.Clamp((int)(_lifeTimerStart + LifeRefillSeconds - NowSeconds), 0, LifeRefillSeconds);

        /// Gives one life back every 30 minutes, including time spent with the app closed.
        void TickLives()
        {
            if (Lives >= MaxLives)
            {
                if (_lifeTimerStart != 0) { _lifeTimerStart = 0; SaveState(); }
                return;
            }
            long now = NowSeconds;
            if (_lifeTimerStart == 0 || now < _lifeTimerStart) { _lifeTimerStart = now; SaveState(); return; }
            long gained = (now - _lifeTimerStart) / LifeRefillSeconds;
            if (gained <= 0) return;
            Lives = (int)System.Math.Min(MaxLives, Lives + gained);
            _lifeTimerStart = Lives >= MaxLives ? 0 : _lifeTimerStart + gained * LifeRefillSeconds;
            SaveState();
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        void SaveState()
        {
            PlayerPrefs.SetInt("bs_level", Reviewing ? _ownLevel : CurrentLevel);
            PlayerPrefs.SetInt("bs_coins", Coins);
            PlayerPrefs.SetInt("bs_lives", Lives);
            PlayerPrefs.SetString("bs_life_timer", _lifeTimerStart.ToString());
            PlayerPrefs.SetInt("bs_streak", WinStreak);
            PlayerPrefs.SetInt("bs_rockets", RocketCount);
            PlayerPrefs.Save();
        }

        void Update()
        {
            TickLives();

            if (State == BSGameState.Playing && TotalObjects > 0)
            {
                int remaining = 0;
                for (int i = 0; i < _liveObjects.Count; i++)
                    if (_liveObjects[i] != null && !_liveObjects[i].IsCleared) remaining++;
                int actualCleared = TotalObjects - remaining;
                if (actualCleared != ClearedObjects)
                {
                    ClearedObjects = actualCleared;
                    UI?.UpdateHud(BallsLeft, ClearedObjects, TotalObjects, RocketCount);
                }
                if (remaining == 0)
                {
                    // The table has to stay empty for a moment before the win, as in Royal Smash.
                    _clearTimer += Time.deltaTime;
                    if (_clearTimer >= ClearWait) TriggerWin();
                    return;
                }
                _clearTimer = 0f;
            }

            if (State == BSGameState.Playing && BallsLeft <= 0 && ClearedObjects < TotalObjects)
            {
                _outOfBallsTimer = _rockets != null || (UI != null && UI.Shopping) ? 0f : _outOfBallsTimer + Time.deltaTime;
                // Not while pieces are still on the move: the last shot may yet clear the table.
                if ((_outOfBallsTimer > CalmWait && IsCalm()) || _outOfBallsTimer > LongestWait)
                {
                    TriggerFailOffer();
                }
            }
        }

        public void OpenMenu()
        {
            // Left in the middle of a level: the table stays until the home page has faded in over it.
            bool fromLevel = State == BSGameState.Playing || State == BSGameState.Warmup || State == BSGameState.FailOffer;
            State = BSGameState.Menu;
            if (Reviewing)
            {
                CurrentLevel = _ownLevel;
                WinStreak = _ownStreak;
                _ownLevel = 0;
            }
            Difficulty = DifficultyOf(CurrentLevel);
            BSAudioManager.Instance?.PlayMusic();
            UI?.ShowMenu(CurrentLevel, Difficulty, Coins, Lives, WinStreak, fromLevel);
            if (fromLevel) StartCoroutine(ClearBehindMenu());
            else ClearStage();
        }

        IEnumerator ClearBehindMenu()
        {
            yield return new WaitForSeconds(BSUIController.PageFade + 0.05f);
            if (State == BSGameState.Menu) ClearStage();
        }

        // ---- Looking through all the levels: the player's own level, coins, lives and streak are left as they were.

        int _ownLevel, _ownStreak;
        public bool Reviewing => _ownLevel > 0;

        public void ReviewLevel(int level)
        {
            if (!Reviewing)
            {
                _ownLevel = CurrentLevel;
                _ownStreak = WinStreak;
            }
            StartLevelWithTransition(level);
        }

        static int DifficultyOf(int level)
        {
            var data = BSLevelLoader.Load(level);
            return data != null ? data.difficulty : 0;
        }

        public void StartLevelWithTransition(int levelNumber)
        {
            StartCoroutine(TransitionToLevelRoutine(levelNumber));
        }

        IEnumerator TransitionToLevelRoutine(int levelNumber)
        {
            UI?.ShowLoading(levelNumber);
            yield return new WaitForSeconds(BSUIController.LoadingFade + 0.04f);

            _behindScreen = true;
            StartLevel(levelNumber);
            BSDevicePerf.Sweep();
            if (_art != null && Cannon != null) StartCoroutine(_art.Warm(Cannon.BallPrefab, _liveObjects.Count > 0 ? _liveObjects[0] : null));

            yield return new WaitForSeconds(BSUIController.LevelScreenSeconds);
            UI?.HideLoading();
            _behindScreen = false;
            BSAudioManager.Instance?.Play("levelStart", 0.7f);
        }

        public void StartLevel(int levelNumber)
        {
            CurrentLevel = Mathf.Max(1, levelNumber);
            SaveState();
            ClearStage();
            BSPerf.Mark("level " + CurrentLevel);
            float began = BSPerf.Now;

            var data = BSLevelLoader.Load(CurrentLevel);
            if (data == null || data.stages == null || data.stages.Count == 0)
            {
                Debug.LogError("[BoomSmash] Failed to load level " + CurrentLevel);
                return;
            }

            Difficulty = data.difficulty;
            BallsLeft = Mathf.Max(5, data.moveCount);
            _outOfBallsTimer = 0f;
            _clearTimer = 0f;
            StackDisturbed = false;
            _tryCounted = false;
            VideoBallsUsed = false;
            _lost = false;

            int map = BSLevelLoader.MapLevelNumber(CurrentLevel); // past 1000 the old levels come round again
            _art?.SetLevel(Difficulty, CurrentLevel);
            var spread = BSLevelSpread.Of(map);
            BuildStage(data.stages[0], spread);
            FrameStage();
            BSObstacles.Build(_stageContainer.transform, MainCamera, spread.Obstacle, data.stages[0].blockers, _tables, _liveObjects, map);
            foreach (var t in _tables) t.Begin(_liveObjects);
            BSPerf.Took("level build", began);
            State = BSGameState.Warmup;

            BSAudioManager.Instance?.PlayMusic();
            UI?.ShowGameplay(CurrentLevel, Difficulty, BallsLeft, ClearedObjects, TotalObjects, RocketCount, WinStreak);

            StartCoroutine(WarmupRoutine());
        }

        bool _behindScreen; // the level screen still covers the stage

        IEnumerator WarmupRoutine()
        {
            var stage = _stageContainer;
            // The level stands exactly as laid out: everything sleeps until a shot reaches it.
            for (int i = 0; i < 12; i++)
            {
                for (int k = 0; k < _liveObjects.Count; k++)
                    if (_liveObjects[k] != null && _liveObjects[k].Body != null && !_liveObjects[k].Body.isKinematic) _liveObjects[k].Body.Sleep();
                yield return new WaitForFixedUpdate();
            }

            // A wagon rolls in once the player can see it, and stops before the first shot.
            var wagon = _tables.Find(t => t != null && t.Wagon);
            if (wagon != null)
            {
                while (_behindScreen && _stageContainer == stage) yield return null;
                if (_stageContainer != stage || stage == null || State != BSGameState.Warmup) yield break;
                BSAudioManager.Instance?.Play("wagonIn", 0.8f);
                wagon.Roll();
                while (wagon != null && !wagon.Arrived) yield return null;
                if (_stageContainer != stage || stage == null || State != BSGameState.Warmup) yield break;
            }

            // Settled: from here on the pieces are reckoned as finely as the phone can afford.
            var (fine, push) = BSDevicePerf.Solver;
            foreach (var o in _liveObjects)
                if (o != null && o.Body != null) { o.Body.solverIterations = fine; o.Body.solverVelocityIterations = push; }
            State = BSGameState.Playing;
        }

        readonly List<GameObject> _bits = new List<GameObject>(); // of broken jars: they are solid, and lie where they fell

        void ClearStage()
        {
            if (_rockets != null) Destroy(_rockets.gameObject);
            _rockets = null;
            _liveObjects.Clear();
            TotalObjects = 0;
            ClearedObjects = 0;
            // Out of the physics at once, not at the frame's end: the next stack is built in the same place and must not meet it.
            if (_stageContainer != null)
            {
                _stageContainer.SetActive(false);
                Destroy(_stageContainer);
            }
            foreach (var bit in _bits)
            {
                if (bit == null) continue;
                bit.SetActive(false);
                Destroy(bit);
            }
            _bits.Clear();
            foreach (var ball in FindObjectsByType<BSBall>(FindObjectsInactive.Exclude))
            {
                ball.gameObject.SetActive(false);
                Destroy(ball.gameObject);
            }
            _stageContainer = null;
        }

        readonly List<BSTable> _tables = new List<BSTable>();

        /// Whatever rides on a moving table is let go: a blow that reaches wide is about to land.
        public void FreeTables()
        {
            foreach (var t in _tables) if (t != null) t.Free();
        }

        public BSTable TableUnder(Vector3 p)
        {
            foreach (var t in _tables) if (t != null && p.y > t.transform.position.y && t.Over(p)) return t;
            return null;
        }

        void BuildStage(BSLevelStageData stage, BSLevelSpread spread)
        {
            _stageContainer = new GameObject($"Stage_Level{CurrentLevel}");
            if (StagesRoot != null)
            {
                _stageContainer.transform.SetParent(StagesRoot, false);
            }

            var tableById = new Dictionary<int, BSLevelTableData>();
            var standing = new Dictionary<int, BSTable>();
            _tables.Clear();
            ActiveTableZ = 0f;

            if (stage.tables != null)
            {
                for (int i = 0; i < stage.tables.Count; i++)
                {
                    var td = stage.tables[i];
                    tableById[td.id] = td;
                    if (i == 0) ActiveTableZ = td.pos.z;

                    GameObject tgo = Registry != null && Registry.TablePrefab != null
                        ? Instantiate(Registry.TablePrefab, _stageContainer.transform)
                        : GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tgo.name = $"Table_{td.id}";
                    var table = tgo.GetComponent<BSTable>() ?? tgo.AddComponent<BSTable>();
                    table.Initialize(td, Registry != null ? Registry.DefaultPhysicsMat : null);
                    table.Plan(spread);
                    standing[td.id] = table;
                    _tables.Add(table);
                    tgo.AddComponent<BSTableSkin>().Build(Mathf.Max(1.5f, td.dim.x), td.dim.y, table);
                }
            }

            if (stage.objects != null && Registry != null)
            {
                var byTable = new Dictionary<int, List<BSSmashObject>>();
                for (int i = 0; i < stage.objects.Count; i++)
                {
                    var od = stage.objects[i];
                    Vector3Int sz = od.size.ToVector3Int();
                    var prefab = Registry.GetObjectPrefab(od.type, sz, out bool needsScale);
                    if (prefab == null) continue;

                    bool hasTable = tableById.TryGetValue(od.tableId, out var td);
                    Vector3 tablePos = hasTable ? td.pos.ToVector3() : new Vector3(0f, 2.9f, 0f);
                    Quaternion tableRot = hasTable ? td.rot.ToQuaternion() : Quaternion.identity; // positions are relative to the table
                    GameObject go = Instantiate(prefab, _stageContainer.transform);
                    go.name = $"Obj_{i}_T{od.type}";
                    go.transform.localPosition = tablePos + tableRot * od.pos.ToVector3();
                    go.transform.localRotation = tableRot * od.rot.ToQuaternion();
                    if (needsScale)
                        go.transform.localScale = new Vector3(Mathf.Max(1, sz.x), Mathf.Max(1, sz.y), Mathf.Max(1, sz.z));

                    var smash = go.GetComponent<BSSmashObject>() ?? go.AddComponent<BSSmashObject>();
                    smash.Initialize(od.type, sz, tablePos.y + (StagesRoot != null ? StagesRoot.position.y : 0f), Registry.DefaultPhysicsMat, Registry.IcePhysicsMat);
                    if (hasTable) smash.Table = standing[od.tableId];
                    BSItemSkin.Dress(go, od.type, sz);
                    _liveObjects.Add(smash);
                    if (!byTable.TryGetValue(od.tableId, out var group)) byTable[od.tableId] = group = new List<BSSmashObject>();
                    group.Add(smash);
                }
                RestOnTables(byTable.Values);
            }

            TotalObjects = _liveObjects.Count;
            ClearedObjects = 0;
        }

        // The eye is a little above the table: its top lies level before the player, and the pieces show their tops.
        // the front edge 60% of the way down.
        public static float ViewRise = 13f;
        const float EdgeFromTop = 0.60f;
        const float ViewReach = 43.5f;
        // Its measures too: a little further off still: the stack takes up to 74% of the width, the table 82%, with air above up to the shot counter.
        const float StackTop = 0.25f;
        const float StackSide = 0.37f;
        const float TableSide = 0.41f;
        const float FarSide = 0.45f; // a moving table at the end of its way

        /// Places the camera for this level; it only steps back when a tall or wide stack would not fit.
        void FrameStage()
        {
            if (MainCamera == null || _stageContainer == null) return;
            var tables = _stageContainer.GetComponentsInChildren<BSTable>();
            if (tables.Length == 0) return;

            Vector3 edge = new Vector3(0f, 0f, float.MaxValue);
            var points = new List<Vector3>();
            var rims = new List<Vector3>();
            var far = new List<Vector3>();
            BehindTablesZ = float.MinValue;
            TableTopY = float.MaxValue;
            foreach (var t in tables)
            {
                Vector3 p = t.transform.position;
                Vector3 side = t.transform.right * (Mathf.Max(1.5f, t.Data.dim.x) * 0.5f), back = t.transform.forward * (Mathf.Max(1.5f, t.Data.dim.y) * 0.5f);
                BehindTablesZ = Mathf.Max(BehindTablesZ, p.z + Mathf.Abs(side.z) + Mathf.Abs(back.z) + 1f);
                TableTopY = Mathf.Min(TableTopY, p.y);
                float z = p.z - BSTableSkin.DepthOf(t.Data.dim.y) * 0.5f;
                if (z < edge.z) edge = new Vector3(0f, p.y, z);
                float half = t.Data.dim.x * 0.5f + BSTableSkin.Rim + 0.14f;
                rims.Add(new Vector3(p.x - half, p.y, z));
                rims.Add(new Vector3(p.x + half, p.y, z));
                if (!t.Moves) continue;
                // Wherever it goes it stays on the screen.
                if (t.Spin != 0f)
                {
                    half = new Vector2(t.Data.dim.x * 0.5f, t.Data.dim.y * 0.5f).magnitude + 0.2f;
                    BehindTablesZ = Mathf.Max(BehindTablesZ, p.z + half + 1f);
                }
                far.Add(new Vector3(p.x - half + t.SideTravel.x, p.y, t.Spin != 0f ? p.z : z));
                far.Add(new Vector3(p.x + half + t.SideTravel.y, p.y, t.Spin != 0f ? p.z : z));
            }
            BSFloor.Place(tables[0].transform.position.z);
            Physics.SyncTransforms();
            var high = new List<Vector3>();
            foreach (var o in _liveObjects)
                foreach (var c in o.GetComponentsInChildren<Collider>())
                {
                    Bounds b = c.bounds;
                    points.Add(new Vector3(b.min.x, b.max.y, b.center.z));
                    points.Add(new Vector3(b.max.x, b.max.y, b.center.z));
                    if (o.Table != null && o.Table.Rise > 0f) high.Add(new Vector3(b.center.x, b.max.y + o.Table.Rise, b.center.z));
                }

            if (_jolt != null) StopCoroutine(_jolt);
            _jolt = null;
            _shift = Vector3.zero;
            var cam = MainCamera.transform;
            float tan = Mathf.Tan(MainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float rise = ViewRise * Mathf.Deg2Rad;
            cam.rotation = Quaternion.Euler(ViewRise - Mathf.Atan((EdgeFromTop - 0.5f) * 2f * tan) * Mathf.Rad2Deg, 0f, 0f);
            float reach = ViewReach + edge.z;
            for (int i = 0; i < 40; i++, reach *= 1.02f)
            {
                cam.position = edge + new Vector3(0f, Mathf.Sin(rise), -Mathf.Cos(rise)) * reach;
                bool fits = true;
                foreach (var p in points)
                {
                    Vector3 v = cam.InverseTransformPoint(p);
                    float x = v.x / (2f * v.z * tan * MainCamera.aspect);
                    float fromTop = 0.5f - v.y / (2f * v.z * tan);
                    if (Mathf.Abs(x) > StackSide || fromTop < StackTop) { fits = false; break; }
                }
                foreach (var p in rims)
                {
                    Vector3 v = cam.InverseTransformPoint(p);
                    if (Mathf.Abs(v.x / (2f * v.z * tan * MainCamera.aspect)) > TableSide) { fits = false; break; }
                }
                foreach (var p in far)
                {
                    Vector3 v = cam.InverseTransformPoint(p);
                    if (Mathf.Abs(v.x / (2f * v.z * tan * MainCamera.aspect)) > FarSide) { fits = false; break; }
                }
                foreach (var p in high)
                {
                    Vector3 v = cam.InverseTransformPoint(p);
                    if (0.5f - v.y / (2f * v.z * tan) < StackTop - 0.03f) { fits = false; break; }
                }
                if (fits) break;
            }
        }

        /// Closes the hair of space some levels leave between the bottom row and the table, then puts the stack to sleep.
        static void RestOnTables(IEnumerable<List<BSSmashObject>> groups)
        {
            Physics.SyncTransforms();
            foreach (var group in groups)
            {
                float lowest = float.MaxValue;
                foreach (var o in group)
                    foreach (var c in o.GetComponentsInChildren<Collider>())
                        lowest = Mathf.Min(lowest, c.bounds.min.y);
                float gap = lowest - group[0].TableTopY;
                if (Mathf.Abs(gap) > 0.25f) gap = 0f;
                foreach (var o in group)
                {
                    o.transform.position += Vector3.down * gap;
                    o.Body.position = o.transform.position;
                    o.Body.Sleep();
                }
            }
            Physics.SyncTransforms();
        }

        public bool ConsumeBall()
        {
            if (!CanFire) return false;
            CountTry();
            if (!FreeShots) BallsLeft--;
            UI?.PowerShot();
            StackDisturbed = true;
            _outOfBallsTimer = 0f;
            UI?.UpdateHud(BallsLeft, ClearedObjects, TotalObjects, RocketCount);
            return true;
        }

        public void NotifyObjectCleared(BSSmashObject obj)
        {
            if (State != BSGameState.Playing && State != BSGameState.FailOffer) return;
            ClearedObjects++;
            UI?.UpdateHud(BallsLeft, ClearedObjects, TotalObjects, RocketCount);
        }

        const string TryLevelKey = "bs_try_level", TriesKey = "bs_tries";
        bool _tryCounted;

        /// A try begins with its first ball, however it ends; leaving the level and coming back is another one.
        void CountTry()
        {
            if (_tryCounted || Reviewing) return;
            _tryCounted = true;
            PlayerPrefs.SetInt(TriesKey, Tries + 1);
            PlayerPrefs.SetInt(TryLevelKey, CurrentLevel);
            PlayerPrefs.Save();
        }

        int Tries => PlayerPrefs.GetInt(TryLevelKey, 0) == CurrentLevel ? PlayerPrefs.GetInt(TriesKey, 0) : 0;
        public bool FirstTry => Tries <= 1;
        /// A ball was thrown at the player's level: leaving it now is a try lost.
        public bool TryBegun => Tries > 0;

        const float ClearWait = 0.45f;
        const float CalmWait = 1.4f;
        const float LongestWait = 5f;
        const float WinFilmSeconds = 4f;
        float _clearTimer;

        bool IsCalm()
        {
            foreach (var o in _liveObjects)
            {
                if (o == null || o.IsCleared || o.Body == null || o.Body.IsSleeping()) continue;
                if (o.Table != null && o.Table.Moves)
                {
                    if (!o.Table.Still(o)) return false;
                    continue;
                }
                if (o.Body.linearVelocity.sqrMagnitude > 0.25f || o.Body.angularVelocity.sqrMagnitude > 1f) return false;
            }
            return true;
        }

        void TriggerWin()
        {
            State = BSGameState.Win;
            BSPerf.Log($"level {CurrentLevel} won, balls left {BallsLeft}");
            if (Reviewing)
            {
                StartCoroutine(WinRoutine(0));
                return;
            }
            WinStreak = Mathf.Min(3, WinStreak + 1);
            bool first = FirstTry;
            int ducks = BSDuckRace.Won(Difficulty, first, out int step), stars = Difficulty + 1;
            BSBalloon.Won();
            int reward = Difficulty >= 2 ? 100 : Difficulty == 1 ? 50 : 25; // very hard, hard, plain
            Coins += reward;
            CurrentLevel++;
            SaveState();
            BSBackend.LevelWon(CurrentLevel - 1, first);
            StartCoroutine(WinRoutine(reward, ducks, stars, step));
        }

        /// The film over the darkened table, then the home page, where the coins fly up.
        IEnumerator WinRoutine(int reward, int ducks = 0, int stars = 0, int step = 0)
        {
            UI?.PlayWinFilm();
            yield return new WaitForSecondsRealtime(WinFilmSeconds);
            bool review = Reviewing;
            int seen = CurrentLevel;
            if (!review)
            {
                bool over = false;
                BSAds.Between("win", CurrentLevel - 1, () => over = true);
                while (!over) yield return null;
            }
            OpenMenu();
            UI?.HideWinFilm();
            if (review) UI?.OpenLevels(seen);
            else
            {
                UI?.FlyCoins(reward, Coins);
                UI?.ShowDucksWon(ducks, stars, step);
                UI?.ShowBalloonWon();
            }
        }

        void TriggerFailOffer()
        {
            State = BSGameState.FailOffer;
            BSPerf.Log($"level {CurrentLevel} out of balls, balls left {BallsLeft}");
            BSAudioManager.Instance?.Play("fail", 0.9f);
            UI?.ShowFailOffer(Coins);
        }

        public const int ContinueCost = 800;

        public void ContinueWithCoins()
        {
            if (State != BSGameState.FailOffer || _lost) return;
            if (!Reviewing)
            {
                if (Coins < ContinueCost) return;
                Coins -= ContinueCost;
                SaveState();
            }
            Continue();
        }

        /// A video's balls: once in a try.
        public bool VideoBallsUsed { get; private set; }

        public void ContinueForVideo()
        {
            if (State != BSGameState.FailOffer || _lost) return;
            VideoBallsUsed = true;
            Continue(BSAds.ContinueBalls);
        }

        /// Five more balls, paid for already.
        public void Continue() => Continue(5);

        void Continue(int balls)
        {
            if (State != BSGameState.FailOffer || _lost) return;
            BallsLeft += balls;
            _outOfBallsTimer = 0f;
            State = BSGameState.Playing;
            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            UI?.HidePopups(true);
            UI?.UpdateHud(BallsLeft, ClearedObjects, TotalObjects, RocketCount);
        }

        /// The level is given up, out of balls.
        public void GiveUp()
        {
            if (State != BSGameState.FailOffer || _lost) return;
            if (Reviewing) { LoseLevel(); return; }
            bool life = EndlessLivesSeconds == 0 && Lives > 0;
            CountLoss();
            _lost = true;
            BSAds.Between("lose", CurrentLevel, () => UI?.ShowLevelLost(CurrentLevel, life));
        }

        bool _lost; // counted already; its card is open

        /// From the lost level's card: the same level again, while there is a life for it.
        public void TryAgain()
        {
            if (!_lost) return;
            if (HasLife) { _lost = false; StartLevelWithTransition(CurrentLevel); return; }
            LeaveLost();
            UI?.OpenLives();
        }

        public void LeaveLost()
        {
            if (!_lost) return;
            _lost = false;
            OpenMenu();
        }

        /// Left in the middle of it: that counts as lost, as in Royal Smash. Not once it is won.
        public void LeaveLevel()
        {
            if (State != BSGameState.Playing && State != BSGameState.Warmup && State != BSGameState.FailOffer || _lost) return;
            bool played = TryBegun && !Reviewing;
            LoseLevel();
            if (played) BSAds.Between("quit", CurrentLevel, null);
        }

        /// A life and the win streak go, the balloon drops to its last chest, and the home page comes back.
        void LoseLevel()
        {
            bool review = Reviewing;
            int seen = CurrentLevel;
            if (!review) CountLoss();
            OpenMenu();
            if (review) UI?.OpenLevels(seen);
        }

        void CountLoss()
        {
            WinStreak = 0;
            if (EndlessLivesSeconds == 0) Lives = Mathf.Max(0, Lives - 1);
            BSBalloon.Lost();
            if (TryBegun) BSDuckRace.Lost();
            SaveState();
        }

        public void UseRocketBooster()
        {
            if (State != BSGameState.Playing || (RocketCount <= 0 && !Reviewing) || _rockets != null) return;
            if (!Reviewing) RocketCount--;
            StackDisturbed = true;
            SaveState();
            UI?.UpdateHud(BallsLeft, ClearedObjects, TotalObjects, RocketCount);
            _rockets = BSOpeningRocket.Launch();
        }

        public void BuyRockets(int amount, int cost)
        {
            if (Coins < cost) return;
            Coins -= cost;
            RocketCount += amount;
            SaveState();
            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        public void BuyLivesRefill(int cost)
        {
            if (Coins < cost || Lives >= 5) return;
            Coins -= cost;
            Lives = 5;
            SaveState();
            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        /// A balloon chest's prizes. Lives never go over the five: full is full.
        public void ClaimChest(int coins, int lives, int rockets)
        {
            Coins += coins;
            Lives = Mathf.Min(MaxLives, Lives + lives);
            RocketCount += rockets;
            SaveState();
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        /// A race's or a leaderboard's prize; its coins fly up on the home page.
        public void ClaimPrize(BSBackend.Prize p)
        {
            RocketCount += p.rockets;
            if (p.lifeMinutes > 0) AddEndlessLives(p.lifeMinutes);
            ClaimBonusCoins(p.coins);
        }

        public void ClaimBonusCoins(int amount)
        {
            Coins += amount;
            SaveState();
            BSAudioManager.Instance?.Play("coins", 0.9f);
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        BSOpeningRocket _rockets;
        public bool RocketsOut => _rockets != null;

        public Bounds StackBounds()
        {
            var b = new Bounds(new Vector3(0f, TableTopY + 1f, ActiveTableZ), Vector3.one * 2f);
            bool any = false;
            foreach (var o in _liveObjects)
            {
                if (o == null || o.IsCleared) continue;
                if (any) b.Encapsulate(o.transform.position);
                else b = new Bounds(o.transform.position, Vector3.zero);
                any = true;
            }
            b.Expand(1f);
            return b;
        }

        /// The piece a rocket goes for: the one standing nearest to a spot of the stack (across from its middle, up from its foot).
        public Vector3 RocketTarget(float across, float up, Bounds stack)
        {
            Vector3 want = new Vector3(stack.center.x + across * stack.size.x, Mathf.Lerp(stack.min.y, stack.max.y, up), stack.min.z), best = want;
            float least = float.MaxValue;
            foreach (var o in _liveObjects)
            {
                if (o == null || o.IsCleared) continue;
                Vector3 d = o.transform.position - want;
                float far = d.x * d.x + d.y * d.y + d.z * d.z * 0.1f;
                if (far < least) { least = far; best = o.transform.position; }
            }
            return best;
        }

        public void RocketLanded()
        {
            _outOfBallsTimer = 0f;
            Jolt(1.8f);
        }

        public void Aim(Vector2 screenPos) => _art?.Aim(screenPos);

        public void ShowShot(GameObject ball, float targetZ) => _art?.ShowShot(ball, targetZ);

        public void SpawnHitEffect(Vector3 at)
        {
            _outOfBallsTimer = 0f;
            BSGameplayArt.Impact(at);
            Jolt(1.5f);
        }

        public void SpawnGroundDust(Vector3 at) => BSGameplayArt.Dust(at);

        GameObject SpawnBits(GameObject prefab, Vector3 at, float seconds)
        {
            var bits = Instantiate(prefab, at, Quaternion.identity);
            _bits.RemoveAll(b => b == null);
            _bits.Add(bits);
            foreach (var t in bits.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BSBall.BitsLayer;
            // A bit of fifty grams is reckoned roughly.
            foreach (var b in bits.GetComponentsInChildren<Rigidbody>(true)) { b.solverIterations = 6; b.solverVelocityIterations = 1; }
            Destroy(bits, seconds);
            return bits;
        }

        public void SpawnBreakEffect(BSObjectCategory cat, Vector3 at, int objectType = 0)
        {
            if (Registry == null) return;
            if (cat == BSObjectCategory.JamJar)
            {
                int idx = Mathf.Clamp(objectType - 11, 0, 5);
                BSBurstLine.Jar(at, idx);
                return;
            }
            if (cat == BSObjectCategory.Ice)
            {
                if (Registry.IceBreakParticlePrefab != null)
                    SpawnBits(Registry.IceBreakParticlePrefab, at, 2.2f);
                if (Registry.Ice3DParticlePrefab != null)
                    SpawnBits(Registry.Ice3DParticlePrefab, at, 2.2f);
                return;
            }
            GameObject pf = cat switch
            {
                BSObjectCategory.Tnt => Registry.TntExplodeParticlePrefab,
                BSObjectCategory.Stone => Registry.StoneBreakParticlePrefab,
                _ => Registry.BoxBreakParticlePrefab
            };
            if (pf == null) return;
            SpawnBits(pf, at, 2.2f);
        }
    }
}
