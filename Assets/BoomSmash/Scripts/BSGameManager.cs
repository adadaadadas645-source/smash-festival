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

    public partial class BSGameManager : MonoBehaviour
    {
        public static BSGameManager Instance { get; private set; }

        // Hooks for features that live in their own folder (Assets/BoomSmash/JumpRace); without it they drop out.
        partial void OnFeatureLevelLost();
        partial void OnFeatureLevelWon(bool firstTry);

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
        /// Every change after the game has opened is written down with what it was for (BSCoinLog, our server's /admin/coins).
        public int Coins
        {
            get => _coinsHeld;
            private set
            {
                int delta = value - _coinsHeld;
                _coinsHeld = value;
                if (_coinsReady && delta != 0) BSCoinLog.Note(delta, value, CurrentLevel);
            }
        }
        int _coinsHeld = 500;
        bool _coinsReady;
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

        public bool Spend(int cost, string why = "spend")
        {
            if (Coins < cost) return false;
            BSCoinLog.Because(why);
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
            Coins = PlayerPrefs.GetInt("bs_coins", 100);
            _coinsReady = true;
            Lives = Mathf.Clamp(PlayerPrefs.GetInt("bs_lives", MaxLives), 0, MaxLives);
            long.TryParse(PlayerPrefs.GetString("bs_life_timer", "0"), out _lifeTimerStart);
            WinStreak = Mathf.Max(0, PlayerPrefs.GetInt("bs_streak", 0));
            RocketCount = Mathf.Max(0, PlayerPrefs.GetInt("bs_rockets", 0)); // the first comes with its showing at level 5
            // The app was closed (or the phone let it go) in the middle of a level: before the first ball, while playing,
            // out of balls on the "Continue?" card or while turning it down. That one is lost just as leaving it is:
            // a life (not in unlimited lives) and the win streak go, and the home page shows the Duck Race's multiplier
            // and the balloon come down. A level won or already counted lost has no open try left, so nothing goes twice.
            if (PlayerPrefs.GetInt(OpenTryKey, 0) == CurrentLevel)
            {
                BSPerf.Log($"level {CurrentLevel} was left by closing the app: counted lost");
                WinStreak = 0;
                if (EndlessLivesSeconds == 0) Lives = Mathf.Max(0, Lives - 1);
                BSDuckRace.Lost();
                BSBalloon.Lost();
                OnFeatureLevelLost();
                PlayerPrefs.DeleteKey(OpenTryKey);
                SaveState();
            }
            else PlayerPrefs.DeleteKey(OpenTryKey);
        }

        void Start()
        {
            _art = BSGameplayArt.Create(MainCamera, Cannon);
            if (UI != null) UI.BuildUi();
            // The game's very first start goes straight to the first level; after that it opens on the home page.
            if (FirstGame) StartCoroutine(FirstGameRoutine());
            else OpenMenu();
            // Nothing goes to the server before the player has accepted the terms (BSUILegal.cs).
            if (BSUIController.TermsAccepted) BSBackend.Begin();
            BSPurchases.Begin();
        }

        /// Nothing was ever fired yet: the first level opens by itself and shows how to shoot (BSUIFirstShot.cs).
        public bool FirstGame => CurrentLevel == 1 && !Reviewing && Tries == 0;

        /// Made behind the opening picture, once the screen's own measures are known.
        IEnumerator FirstGameRoutine()
        {
            yield return null;
            yield return null;
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
            StartLevel(1);
            BSAudioManager.Instance?.SetTrack("music_game");
            if (_art != null && Cannon != null) StartCoroutine(_art.Warm(Cannon.BallPrefab, _liveObjects.Count > 0 ? _liveObjects[0] : null));
        }

        /// The piece the first shot is shown on: in the middle of the stack, the nearest to the cannon.
        public bool FirstPiece(out Bounds at)
        {
            at = default;
            var stack = StackBounds();
            var want = new Vector3(stack.center.x, stack.center.y, stack.min.z);
            BSSmashObject best = null;
            float least = float.MaxValue;
            foreach (var o in _liveObjects)
            {
                if (o == null || o.IsCleared) continue;
                float far = (o.transform.position - want).sqrMagnitude;
                if (far < least) { least = far; best = o; }
            }
            if (best == null) return false;
            bool any = false;
            foreach (var c in best.GetComponentsInChildren<Collider>())
            {
                if (any) at.Encapsulate(c.bounds);
                else at = c.bounds;
                any = true;
            }
            return any;
        }

        /// From our server (BSEconomy), 5 lives and 30 minutes a life till it has answered.
        public static int MaxLives => BSEconomy.MaxLives;
        static int LifeRefillSeconds => BSEconomy.LifeSeconds;

        /// The server's economy has just come: lives above a lowered top are kept down to it, the counters shown again.
        public void EconomyChanged()
        {
            if (Lives > MaxLives) { Lives = MaxLives; SaveState(); }
            BSAudioManager.Instance?.PlayMusic(); // another music chosen: it changes at once
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }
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

        /// Sent to the background (home button, another app, the phone locked): what is open is written down now,
        /// because the phone may close the app from there without another word.
        void OnApplicationPause(bool away)
        {
            if (away && MidLevel) { BSBackend.NoteLeft(Result(false)); _noted = true; }
            else if (!away && _noted) { BSBackend.NoteLeft(null); _noted = false; } // back in it: not left after all
            if (away) PlayerPrefs.Save();
        }

        bool _noted;

        void OnApplicationQuit()
        {
            if (MidLevel) BSBackend.NoteLeft(Result(false));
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
            BSNotifications.AskIfDue(CurrentLevel);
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
            // From here the level is open: closing the app before it is won or lost costs a life too (see Awake).
            // Not in the very first game before its first shot (CountTry): a new player who only looked in loses nothing.
            if (!Reviewing && !FirstGame)
            {
                PlayerPrefs.SetInt(OpenTryKey, CurrentLevel);
                PlayerPrefs.Save();
            }

            Difficulty = data.difficulty;
            BallsLeft = BallsFor(data.moveCount);
            BallsGiven = BallsLeft;
            _shots = _hits = _extraBalls = _videoContinues = _coinContinues = 0;
            _powersUsed = new int[4];
            _levelBegan = Time.realtimeSinceStartup;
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
            // Super hard levels keep their obstacles well clear of the table; a second one stands nearer the camera.
            bool superHard = Difficulty >= 2;
            BSObstacles.Build(_stageContainer.transform, MainCamera, spread.Obstacle, data.stages[0].blockers, _tables, _liveObjects, map, clear: superHard);
            if (spread.Obstacle2 != BSObstacleKind.None)
                BSObstacles.Build(_stageContainer.transform, MainCamera, spread.Obstacle2, null, _tables, _liveObjects, map, clear: superHard, second: true);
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
        /// Where the view starts, as a share of ViewReach: it steps back from there (2% a step) till everything fits. It starts
        /// near, so that every level comes as close as its stack allows: a low stack is seen big, not small and far off.
        const float NearStart = 0.5f;
        // How much of the screen the level may take: the stack up to 84% of the width, the table 94%, and up to just under the
        // shot counter (StackTop at the least: the counter's own lower edge is used when the HUD is known, BSUIController.HudFloor).
        const float StackTop = 0.16f;
        const float StackSide = 0.42f;
        const float TableSide = 0.47f;
        const float FarSide = 0.48f; // a moving table at the end of its way
        const int FrameSteps = 80;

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
            // As in Royal Smash, the table comes to the screen whatever the level does: a table the level sets far back is
            // not looked at from farther away (that left it small, far off), and the view starts a little nearer and steps back
            // only as far as this screen needs for the stack and the tables to fit. A wide tablet sees it near, a narrow phone a
            // little farther, as before.
            float reach = (ViewReach + Mathf.Min(0f, edge.z)) * NearStart;
            float stackTop = Mathf.Max(StackTop, UI != null ? UI.HudFloor() + 0.01f : StackTop);
            for (int i = 0; i < FrameSteps; i++, reach *= 1.02f)
            {
                cam.position = edge + new Vector3(0f, Mathf.Sin(rise), -Mathf.Cos(rise)) * reach;
                bool fits = true;
                foreach (var p in points)
                {
                    Vector3 v = cam.InverseTransformPoint(p);
                    float x = v.x / (2f * v.z * tan * MainCamera.aspect);
                    float fromTop = 0.5f - v.y / (2f * v.z * tan);
                    if (Mathf.Abs(x) > StackSide || fromTop < stackTop) { fits = false; break; }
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
                    if (0.5f - v.y / (2f * v.z * tan) < stackTop - 0.03f) { fits = false; break; }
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

        // ------------------------------------------------------------------ The player's measure (our server's skill.ts)

        /// The balls dealt at the start of this level, after the player's factor.
        public int BallsGiven { get; private set; }
        int _shots, _extraBalls, _videoContinues, _coinContinues;
        int[] _powersUsed = new int[4]; // BSPower order: rocket, wand, giant, unlimited
        float _levelBegan, _dealtFactor = 1f;

        /// The level's own balls, times what was learnt of this player after every level (BSBackend.Learn). The first ten levels have
        /// their own set numbers (FirstBalls), learnt on too but taken down by 15% at most; a level lost twice or more gives at
        /// least its own balls back, a little more after that.
        int BallsFor(int own)
        {
            float began = BSPerf.Now;
            int dealt = DealBalls(own);
            BSPerf.Took("deal balls", began);
            BSPerf.Log($"BALLS level {CurrentLevel}: own {own} -> {dealt} ({(_fixedDeal ? "written, " : "")}retry +{_bonus}, {(Buyer ? "buyer, " : "")}x{_dealtFactor:0.00}, learnt x{BSBackend.BallFactor:0.00}, powers {_lastStock}, coins {Coins}, cut {_lastCut:0%}{(Reviewing ? ", review" : "")})");
            return dealt;
        }

        int _lastStock;
        float _lastCut;

        /// The balls of levels 1 to 10: tall towers in layers (Dec 22 2026). First dealt for about a quarter to spare, then a
        /// quarter fewer on the owner's word after playing them (level 10: 22 -> 15). Their files hold three more, room for the
        /// three balls a level lost twice gives.
        public static int[] FirstBalls => BSEconomy.B.firstBalls; // our server may set every number below (BSEconomy.Balls)
        /// In the first ten levels the player's measure takes away at most this much of their set balls (it may add up to 15%).
        static float FirstFloor => BSEconomy.B.firstFloor;
        /// On the owner's word (Dec 24 2026, two more on Dec 26): the first six levels give five balls more, whatever the measure
        /// says. They do not count as the player's skill (LevelEnd.gift), or the levels after them would be dealt fewer for it.
        static int GiftLevels => BSEconomy.B.giftLevels;
        static int GiftBalls => BSEconomy.B.giftBalls;
        int _gift, _bonus;
        bool _fixedDeal; // dealt from our server's written table (BSLevelBalls), not by the measure

        /// A few balls more for everyone at a level found too hard (on the owner's word): level 15, Dec 26 2026, where many
        /// players stopped (94 pieces, while the levels before it are dealt fewer for being easy).
        static int ExtraBalls(int level) => BSEconomy.ExtraBalls(level);

        /// On the owner's word (Dec 26 2026): however often a level is lost, the measure and the retry's balls never deal more
        /// than the level's own number in its file (level 15: 20). Only the gifts the owner chose come on top (GiftBalls,
        /// ExtraBalls). A level dealt fewer than five has five.
        static int Cap(int own) => BSEconomy.B.capToFile ? Mathf.Max(MinBalls, own) : 999;
        static int MinBalls => BSEconomy.B.minBalls;

        /// Up to this level the level's own balls count as at most EarlyBalls before the player's measure.
        static int EarlyLevels => BSEconomy.B.earlyLevels;
        static int EarlyBalls => BSEconomy.B.earlyBalls;

        int DealBalls(int own)
        {
            int balls = Mathf.Max(MinBalls, own);
            _dealtFactor = 1f;
            _gift = 0;
            _fixedDeal = false;
            _lastStock = 0; _lastCut = 0f;
            if (Reviewing) return balls;
            // A level just lost with many pieces standing: a few balls more this try (BSLevelBalls.Bonus). They are not the
            // player's skill (LevelEnd.gift), so the measure does not learn from them.
            int bonus = _bonus = BSLevelBalls.Bonus(CurrentLevel);
            // Our server's switch off (BSLevelBalls): the balls written for this level, the same for everyone; the measure
            // neither changes them nor learns from them (LevelEnd.fixed).
            int written = BSLevelBalls.Written(CurrentLevel);
            if (written > 0)
            {
                // The retry's balls never take it past the level's own (or the written number, when that is more).
                int total = Mathf.Min(written + bonus, Mathf.Max(written, own));
                _fixedDeal = true;
                _gift = total - written;
                return total;
            }
            int lost = PlayerPrefs.GetInt(TryLevelKey, 0) == CurrentLevel ? PlayerPrefs.GetInt(TriesKey, 0) : 0;
            // The first ten levels: their set number of balls, times what is learnt of the player from the very first level
            // (BSBackend.Learn), as on every later level; but never fewer than FirstFloor of them, so a new player is not cut
            // short while learning the game, and no cut for powers or coins here. Lost twice: three more, and never under the
            // set number.
            if (CurrentLevel <= FirstBalls.Length && CurrentLevel >= 1)
            {
                int set = FirstBalls[CurrentLevel - 1] + (lost >= 2 ? BSEconomy.B.firstLostBalls : 0);
                float first = Mathf.Max(FirstFloor, BSBackend.BallFactor);
                if (lost >= 2) first = Mathf.Max(first, 1f);
                _dealtFactor = first; // against the set number, as BSBackend.Learn measures
                int baseFirst = Mathf.Max(MinBalls, Mathf.RoundToInt(set * first));
                int dealtFirst = Mathf.Min(Cap(own), baseFirst + bonus);
                if (dealtFirst < baseFirst) _dealtFactor = first * dealtFirst / baseFirst; // cut down to the level's own
                int gift = CurrentLevel <= GiftLevels ? GiftBalls : 0;
                _gift = gift + Mathf.Max(0, dealtFirst - baseFirst);
                return dealtFirst + gift;
            }
            // Levels 11 to 15 were made with 20 balls, while a good hand needs 5 to 8: they count from 16 instead, and the
            // player's own measure (below) goes on from there as on every later level.
            float scale = 1f;
            if (CurrentLevel <= EarlyLevels && balls > EarlyBalls)
            {
                scale = EarlyBalls / (float)balls;
                balls = EarlyBalls;
            }
            float factor = BSBackend.BallFactor;
            // Much in hand: balls fewer, so that it gets used (a power fired, coins spent on "Continue?"). 3% a power past two
            // (10% at most); once the coins pay for a "Continue?" (900), 3% and 2% more a thousand past it (10% at most); 14% in
            // all (on the owner's word, Dec 26 2026; it was 18%). A player who has bought anything is cut half as much (7% at
            // most): what was paid for is not punished much. Never below the lowest factor, and not on a level that is being
            // lost again and again.
            if (lost < 2)
            {
                int stock = _lastStock = PowersInHand;
                var bb = BSEconomy.B;
                float coinCut = Coins < ContinueCost ? 0f : Mathf.Min(MaxCoinCut, bb.coinCutBase + bb.coinCutPer1000 * ((Coins - ContinueCost) / 1000));
                float cut = Mathf.Min(MaxCut, Mathf.Min(MaxPowerCut, bb.powerCutPer * Mathf.Max(0, stock - bb.powerCutFree)) + coinCut);
                if (Buyer) cut *= BuyerCut;
                _lastCut = cut;
                if (cut > 0f) factor = Mathf.Max(BSBackend.MinFactor, factor * (1f - cut));
            }
            if (lost >= 3) factor = Mathf.Max(factor, BSEconomy.B.lost3Factor);
            else if (lost >= 2) factor = Mathf.Max(factor, BSEconomy.B.lost2Factor);
            _dealtFactor = factor * scale; // against the level's own balls, as BSBackend.Learn measures
            // Levels given a few balls more for everyone (ExtraBalls): on top, not the player's skill (LevelEnd.gift).
            int extra = ExtraBalls(CurrentLevel);
            int measured = Mathf.Max(MinBalls, Mathf.RoundToInt(balls * factor));
            int dealt = Mathf.Min(Cap(own), measured + bonus);
            if (dealt < measured) _dealtFactor *= dealt / (float)measured; // cut down to the level's own
            _gift = extra + Mathf.Max(0, dealt - measured);
            return dealt + extra;
        }

        // From our server (BSEconomy); 10%, 10%, 14% and a half for buyers till it has answered.
        static float MaxPowerCut => BSEconomy.MaxPowerCut;
        static float MaxCoinCut => BSEconomy.MaxCoinCut;
        static float MaxCut => BSEconomy.MaxCut;
        static float BuyerCut => BSEconomy.BuyerCut;

        /// Has bought something in the store (kept with the account): cut only half as much for what they have.
        public static bool Buyer => PlayerPrefs.GetInt(BSPurchases.BuyerKey, 0) == 1 || BSStore.NoAds
            || PlayerPrefs.GetString("bs_iap_given", "").Trim().Length > 0;

        /// The powers the player has and can use at this level.
        int PowersInHand
        {
            get
            {
                int n = 0;
                foreach (BSPower p in System.Enum.GetValues(typeof(BSPower)))
                    if (BSPowers.Open(p)) n += BSPowers.Count(p);
                return n;
            }
        }

        /// Blocks one shot of this player clears: this level's so far once there are a few, else what our server measured.
        public float ShotRate
        {
            get
            {
                float own = _shots >= 3 ? ClearedObjects / (float)_shots : 0f, known = BSBackend.ShotRate;
                if (own > 0f && known > 0f) return (own + known) * 0.5f;
                return own > 0f ? own : known > 0f ? known : 4f;
            }
        }

        /// About how many more shots the table left needs.
        public int ShotsNeeded => Mathf.Max(1, Mathf.CeilToInt((TotalObjects - ClearedObjects) / Mathf.Max(0.5f, ShotRate)));

        public void CountPower(BSPower p)
        {
            if (!Reviewing) _powersUsed[(int)p]++;
        }

        void SendResult(bool won)
        {
            if (Reviewing) return;
            BSBackend.LevelResult(Result(won));
        }

        /// How the level stands now, for our server.
        BSBackend.LevelEnd Result(bool won)
        {
            return new BSBackend.LevelEnd
            {
                level = CurrentLevel,
                won = won,
                ballsGiven = BallsGiven,
                gift = _gift,
                ballsLeft = BallsLeft,
                extraBalls = _extraBalls,
                shots = _shots,
                hits = Mathf.Min(_hits, _shots),
                blocksTotal = Mathf.Max(1, TotalObjects),
                blocksLeft = Mathf.Max(0, TotalObjects - ClearedObjects),
                powers = new BSBackend.PowersUsed { rocket = _powersUsed[0], wand = _powersUsed[1], giant = _powersUsed[2], unlimited = _powersUsed[3] },
                videoContinues = _videoContinues,
                coinContinues = _coinContinues,
                seconds = Mathf.Round(Time.realtimeSinceStartup - _levelBegan),
                tryNo = Mathf.Max(1, Tries),
                difficulty = Mathf.Clamp(Difficulty, 0, 2),
                coins = Mathf.Max(0, Coins),
                factor = _dealtFactor,
                @fixed = _fixedDeal,
            };
        }

        /// A ball was thrown at the player's own level and it is neither won nor lost yet.
        bool MidLevel => (State == BSGameState.Playing || State == BSGameState.FailOffer) && !_lost && !Reviewing && _tryCounted;

        int _hits; // balls of this try that met a piece or an obstacle (BSBall.CountHit)

        /// A ball met the table: an aimed shot, not one fired away on purpose.
        public void CountHit()
        {
            if (State == BSGameState.Playing || State == BSGameState.FailOffer) _hits++;
        }

        public bool ConsumeBall()
        {
            if (!CanFire) return false;
            CountTry();
            _shots++;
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
        /// The level open now (from its start until it is won or lost); still there when the app starts again,
        /// it was closed in the middle of one.
        const string OpenTryKey = "bs_try_open";
        bool _tryCounted;

        /// A try begins with its first ball, however it ends; leaving the level and coming back is another one.
        void CountTry()
        {
            if (_tryCounted || Reviewing) return;
            _tryCounted = true;
            PlayerPrefs.SetInt(OpenTryKey, CurrentLevel);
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
            PlayerPrefs.DeleteKey(OpenTryKey);
            bool first = FirstTry;
            BSLevelBalls.Won();
            BSReview.Won(CurrentLevel, first, WinStreak, Difficulty);
            SendResult(true);
            int ducks = BSDuckRace.Won(Difficulty, first, out int step), stars = Difficulty + 1;
            BSBalloon.Won();
            OnFeatureLevelWon(first);
            int reward = Difficulty >= 2 ? 100 : Difficulty == 1 ? 50 : 25; // very hard, hard, plain
            BSCoinLog.Because("level_win");
            Coins += reward;
            CurrentLevel++;
            SaveState();
            BSBackend.LevelWon(CurrentLevel - 1, first);
            BSMeta.LevelWon(CurrentLevel - 1);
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
                // The champions' hint (once) at a quiet moment, never on the same win as the rating prompt.
                if (!BSReview.Pending && UI != null) StartCoroutine(UI.ChampionsHintWhenCalm(this));
                StartCoroutine(BSReview.AskWhenCalm(this, UI, seen - 1));
            }
        }

        void TriggerFailOffer()
        {
            State = BSGameState.FailOffer;
            BSPerf.Log($"level {CurrentLevel} out of balls, balls left {BallsLeft}");
            BSAudioManager.Instance?.Play("fail", 0.9f);
            // The first time stuck from level 10 on (and later losses, after a rest): a campaign waits on the home page.
            if (!Reviewing) BSCampaign.Lost();
            UI?.ShowFailOffer(Coins);
        }

        /// "Continue?" in coins: the first balls of a try 900, the next (and any after) 1900; balls and prices from our server (BSEconomy).
        public static int ContinueCost => BSEconomy.CoinCost;
        public static int ContinueCostAgain => BSEconomy.CoinCostAgain;

        public int NextContinueCost => _coinContinues == 0 ? ContinueCost : ContinueCostAgain;

        public void ContinueWithCoins()
        {
            if (State != BSGameState.FailOffer || _lost) return;
            if (!Reviewing)
            {
                int cost = NextContinueCost;
                if (Coins < cost) return;
                BSCoinLog.Because(_coinContinues == 0 ? "continue" : "continue_again");
                Coins -= cost;
                SaveState();
            }
            _coinContinues++;
            Continue(BSEconomy.CoinBalls);
        }

        /// A video's balls: once in a try.
        public bool VideoBallsUsed { get; private set; }

        /// What a video gives on the table left: three balls when about three shots would do, five for four or five;
        /// with more than that left, 0 (no video: the coins and the shop are offered).
        public int VideoBalls
        {
            get
            {
                // A number from our server: always that many (BSEconomy.VideoBalls).
                if (BSEconomy.VideoBalls > 0) return BSEconomy.VideoBalls;
                int need = ShotsNeeded, few = BSAds.ContinueBalls;
                return need <= few ? few : need <= 5 ? 5 : 0;
            }
        }

        public void ContinueForVideo()
        {
            if (State != BSGameState.FailOffer || _lost) return;
            int balls = VideoBalls;
            VideoBallsUsed = true;
            _videoContinues++;
            Continue(balls > 0 ? balls : BSAds.ContinueBalls);
        }

        /// Five more balls, paid for already.
        public void Continue() => Continue(5);

        public void Continue(int balls)
        {
            if (State != BSGameState.FailOffer || _lost) return;
            BallsLeft += balls;
            _extraBalls += balls;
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
            SendResult(false);
            BSLevelBalls.Lost(CurrentLevel, TotalObjects - ClearedObjects, _shots, _hits);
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
            if (MidLevel) BSBackend.LeftLevel(Result(false));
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
            // Left, given up or closed: the balloon and the Duck Race's multiplier come down alike, a ball thrown or not.
            BSBalloon.Lost();
            BSDuckRace.Lost();
            OnFeatureLevelLost();
            PlayerPrefs.DeleteKey(OpenTryKey);
            SaveState();
        }

        public void UseRocketBooster()
        {
            if (State != BSGameState.Playing || (RocketCount <= 0 && !Reviewing) || _rockets != null) return;
            if (!Reviewing) RocketCount--;
            CountPower(BSPower.Rocket);
            StackDisturbed = true;
            SaveState();
            UI?.UpdateHud(BallsLeft, ClearedObjects, TotalObjects, RocketCount);
            _rockets = BSOpeningRocket.Launch();
        }

        public void BuyRockets(int amount, int cost)
        {
            if (Coins < cost) return;
            BSCoinLog.Because("buy_rockets");
            Coins -= cost;
            RocketCount += amount;
            SaveState();
            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        public void BuyLivesRefill(int cost)
        {
            if (Coins < cost || Lives >= 5) return;
            BSCoinLog.Because("lives_refill");
            Coins -= cost;
            Lives = 5;
            SaveState();
            BSAudioManager.Instance?.Play("coinPile", 0.9f);
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        /// A balloon chest's prizes. Lives never go over the five: full is full.
        public void ClaimChest(int coins, int lives, int rockets, string why = "chest")
        {
            BSCoinLog.Because(why);
            Coins += coins;
            Lives = Mathf.Min(MaxLives, Lives + lives);
            RocketCount += rockets;
            SaveState();
            UI?.RefreshMenuStats(CurrentLevel, Difficulty, Coins, Lives, WinStreak, RocketCount);
        }

        /// A race's or a leaderboard's prize; its coins fly up on the home page.
        public void ClaimPrize(BSBackend.Prize p, string why = "prize")
        {
            BSCoinLog.Because(why);
            RocketCount += p.rockets;
            if (p.lifeMinutes > 0) AddEndlessLives(p.lifeMinutes);
            ClaimBonusCoins(p.coins, why);
        }

        public void ClaimBonusCoins(int amount, string why = "bonus")
        {
            BSCoinLog.Because(why);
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
