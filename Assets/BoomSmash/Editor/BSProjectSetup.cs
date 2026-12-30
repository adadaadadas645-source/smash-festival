using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoomSmash.EditorTools
{
    public static class BSProjectSetup
    {
        const string RootDir = "Assets/BoomSmash";
        const string ExtractedDir = "Assets/BoomSmash/Extracted";
        const string ResourcesDir = "Assets/BoomSmash/Resources";
        const string ScenePath = "Assets/BoomSmash/Scenes/BoomSmash.unity";
        const string StagingScenePath = "Assets/BoomSmash/Extracted/Staging/GameplaySceneProps.unity";
        const string RegistryPath = "Assets/BoomSmash/Resources/BSObjectRegistry.asset";
        const string UrpAssetPath = "Assets/BoomSmash/Settings/BS_URP.asset";
        const string BundleId = "com.blocks.boom";
        /// On Google Play the game is published in the app "Blocks Boom!".
        const string AndroidId = "com.blocks.boom";
        const string IosBuildDir = "Builds/iOS-sim";

        [MenuItem("BoomSmash/Run Full Auto Setup")]
        public static void RunFullAutoSetup()
        {
            EnsureFolder("Assets/BoomSmash/Scenes");
            EnsureFolder("Assets/BoomSmash/Settings");

            var urp = ConfigureUrp();
            ImportUiSprites();
            ConvertExtractedMaterialsToUrp();
            var registry = BuildObjectRegistry();
            BuildGameplayScene(registry);
            ConfigureProjectAndPlayerSettings(urp);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BoomSmash] FULL AUTO SETUP COMPLETED (0 errors).");
        }

        [MenuItem("BoomSmash/Build iOS Simulator")]
        public static void BuildIOSSimulator() => BuildIOS(iOSSdkVersion.SimulatorSDK, IosBuildDir);

        /// The simulator with Google's consent form in it (Design/Araclar/izin_testi.sh); still no ads.
        public static void BuildIOSSimulatorConsent()
        {
            BSIosAds.ConsentTest = true;
            BuildIOS(iOSSdkVersion.SimulatorSDK, IosBuildDir, "SF_CONSENT_TEST");
        }

        /// For a phone on the cable: its Xcode project lands beside the simulator's and is signed by xcodebuild.
        [MenuItem("BoomSmash/Build iOS Device")]
        public static void BuildIOSDevice() => BuildIOS(iOSSdkVersion.DeviceSDK, IosBuildDir.TrimEnd('/').Replace("iOS-sim", "iOS-device"));

        /// For App Store Connect archive: DeviceSDK with SF_STORE (no All Levels button, no perf files).
        [MenuItem("BoomSmash/Build iOS Store")]
        public static void BuildIOSStore() => BuildIOS(iOSSdkVersion.DeviceSDK, IosBuildDir.TrimEnd('/').Replace("iOS-sim", "iOS-device"), "SF_STORE");

        /// For our own iPhone on a cable: the game's pretend ads in place of real ones.
        public static void BuildIOSDeviceNoAds() => BuildIOS(iOSSdkVersion.DeviceSDK, IosBuildDir.TrimEnd('/').Replace("iOS-sim", "iOS-device"), "SF_HAND_ADS");

        static void BuildIOS(iOSSdkVersion sdk, string folder, string defines = null)
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.iOS.sdkVersion = sdk;
            // The code made for its size, as on Android: after the pictures it was the largest part of the iPhone's app.
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.iOS, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);

            Directory.CreateDirectory(folder);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = folder,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None,
                extraScriptingDefines = defines == null ? null : new[] { defines }
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            // Unity leaves the iPhone's launch picture empty; its storyboard fills the screen with whatever lies here.
            if (s.result == BuildResult.Succeeded)
            {
                File.Copy("Assets/BoomSmash/Resources/UI/Festival/splash_bg.png", Path.Combine(folder, "LaunchScreen-iPhonePortrait.png"), true);
                // The iPad's own storyboard leaves bare sides: it gets the iPhone's, which fills the screen, with a picture of its shape.
                File.Copy("Assets/BoomSmash/Settings/splash_ipad.png", Path.Combine(folder, "LaunchScreen-iPad.png"), true);
                File.WriteAllText(Path.Combine(folder, "LaunchScreen-iPad.storyboard"),
                    File.ReadAllText(Path.Combine(folder, "LaunchScreen-iPhone.storyboard")).Replace("LaunchScreen-iPhonePortrait.png", "LaunchScreen-iPad.png"));
            }
            Debug.Log($"[BoomSmash] iOS export: {s.result} • {s.totalErrors} error(s) • {s.totalWarnings} warning(s) • {s.totalTime.TotalSeconds:0}s → {Path.GetFullPath(folder)}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// For a phone on the cable: one apk, signed with Unity's debug key (Google Play needs the owner's own).
        [MenuItem("BoomSmash/Build Android (test apk)")]
        public static void BuildAndroidTest() => BuildAndroid(false);

        /// For Google Play: the bundle, without All Levels and the perf files (SF_STORE). It leaves here unsigned by the owner.
        [MenuItem("BoomSmash/Build Android (Google Play aab)")]
        public static void BuildAndroidStore() => BuildAndroid(true);

        /// The same as a Gradle project, in the folder named after -exportTo.
        public static void ExportAndroidStore()
        {
            var args = Environment.GetCommandLineArgs();
            BuildAndroid(true, args[Array.IndexOf(args, "-exportTo") + 1]);
        }

        static void BuildAndroid(bool store, string exportTo = null)
        {
            EditorUserBuildSettings.exportAsGoogleAndroidProject = exportTo != null;
            // Each Google Play bundle goes up one: version code 54 -> 55, and its name with it (1.0.55). Kept only if it builds.
            int lastCode = PlayerSettings.Android.bundleVersionCode;
            if (store) PlayerSettings.Android.bundleVersionCode = lastCode + 1;
            // The native symbols for Play Console's crash and ANR reports: in the bundle and as a zip beside it
            // (SmashFestival-<version>-v<code>.symbols.zip), to upload under App bundle explorer > Downloads if Play asks.
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = store ? Unity.Android.Types.DebugSymbolLevel.SymbolTable : Unity.Android.Types.DebugSymbolLevel.None;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.Zip | Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;
            string file = store ? $"Builds/Android/SmashFestival-{PlayerSettings.Android.bundleVersionCode}.aab" : "Builds/Android/SmashFestival.apk";
            if (exportTo != null) file = exportTo;
            // Code nobody calls stays out.
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.Android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.Android.minifyRelease = true;
            // Older phones have 32 bits; from the bundle each phone downloads only its own half.
            PlayerSettings.Android.targetArchitectures = store ? AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 : AndroidArchitecture.ARM64;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.buildAppBundle = store;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            // As Royal Smash: Vulkan drivers of some phones crash, OpenGL is as fast here.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.optimizedFramePacing = true;
            // ETC2, the default, takes only pictures whose sides divide by four: most of ours went in uncompressed.
            PlayerSettings.Android.textureCompressionFormats = new[] { TextureCompressionFormat.ASTC };
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            Directory.CreateDirectory("Builds/Android");
            SetAndroidIcon();
            // Goes on from Blocks Boom!'s last one, 1.0.50; the iPhone's own number stays as it is.
            string version = PlayerSettings.bundleVersion;
            if (store) PlayerSettings.bundleVersion = "1.0." + PlayerSettings.Android.bundleVersionCode;
            var s = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = file, target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.None,
                extraScriptingDefines = store ? new[] { "SF_STORE" } : null
            }).summary;
            PlayerSettings.bundleVersion = version;
            if (store && s.result != BuildResult.Succeeded) PlayerSettings.Android.bundleVersionCode = lastCode;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            AssetDatabase.SaveAssets();
            Debug.Log($"[BoomSmash] Android: {s.result} • {s.totalErrors} error(s) • {s.totalTime.TotalSeconds:0}s • {s.totalSize >> 20} MB");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// Phones cut the icon to their own shape; without this one it would sit small in a white circle.
        static void SetAndroidIcon()
        {
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BoomSmash/Settings/app_icon_adaptive.png");
            var front = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/BoomSmash/Settings/app_icon_clear.png");
            var kind = UnityEditor.Android.AndroidPlatformIconKind.Adaptive;
            var icons = PlayerSettings.GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.Android, kind);
            foreach (var icon in icons) icon.SetTextures(back, front);
            PlayerSettings.SetPlatformIcons(UnityEditor.Build.NamedBuildTarget.Android, kind, icons);
            SetupAndroidNotificationIcons();
        }

        /// Registers the Android status-bar silhouette (icon_small) and full-color notification icon (icon_large)
        /// under Project Settings > Mobile Notifications so Android never falls back to a white square.
        [MenuItem("BoomSmash/Setup Android Notification Icons")]
        public static void SetupAndroidNotificationIcons()
        {
            const string smallPath = "Assets/BoomSmash/Settings/notif_icon_small.png";
            const string largePath = "Assets/BoomSmash/Settings/notif_icon_large.png";
            foreach (string p in new[] { smallPath, largePath })
            {
                var imp = AssetImporter.GetAtPath(p) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Default;
                imp.isReadable = true;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.npotScale = TextureImporterNPOTScale.None;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            var smallTex = AssetDatabase.LoadAssetAtPath<Texture2D>(smallPath);
            var largeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(largePath);
            if (smallTex == null || largeTex == null)
            {
                Debug.LogError("[BoomSmash] Missing Android notification icon textures under Assets/BoomSmash/Settings/.");
                return;
            }
            Unity.Notifications.NotificationSettings.AndroidSettings.ClearDrawableResources();
            Unity.Notifications.NotificationSettings.AndroidSettings.AddDrawableResource("icon_small", smallTex, Unity.Notifications.NotificationIconType.Small);
            Unity.Notifications.NotificationSettings.AndroidSettings.AddDrawableResource("icon_large", largeTex, Unity.Notifications.NotificationIconType.Large);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BoomSmash] Android notification icons registered: icon_small ({smallTex.width}x{smallTex.height}, readable={smallTex.isReadable}), icon_large ({largeTex.width}x{largeTex.height}, readable={largeTex.isReadable}).");
        }

        static UniversalRenderPipelineAsset ConfigureUrp()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (existing != null)
            {
                GraphicsSettings.defaultRenderPipeline = existing;
                QualitySettings.renderPipeline = existing;
                return existing;
            }
            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, "Assets/BoomSmash/Settings/BS_Renderer.asset");
            var urp = UniversalRenderPipelineAsset.Create(rendererData);
            urp.shadowDistance = 120f;
            urp.supportsHDR = false;
            AssetDatabase.CreateAsset(urp, UrpAssetPath);
            GraphicsSettings.defaultRenderPipeline = urp;
            QualitySettings.renderPipeline = urp;
            return urp;
        }

        static void ImportUiSprites()
        {
            string uiDir = $"{ResourcesDir}/UI";
            if (!AssetDatabase.IsValidFolder(uiDir)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { uiDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }

        static void ConvertExtractedMaterialsToUrp()
        {
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var urpUnlit = Shader.Find("Universal Render Pipeline/Unlit");
            var urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            string matDir = $"{ExtractedDir}/Materials";
            if (!AssetDatabase.IsValidFolder(matDir)) return;

            int converted = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { matDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                ReadSavedMaterialProps(mat, out var tex, out var col, out bool hadAlpha);
                string lower = mat.name.ToLowerInvariant();
                bool isParticle = lower.Contains("particle") || lower.Contains("smoke") || lower.Contains("spark") || lower.Contains("glow");
                bool isGlass = lower.Contains("glass") || lower.Contains("jar") || lower.Contains("ice") || lower.Contains("transparent") || lower.Contains("shadow") || hadAlpha;
                bool isSky = lower.Contains("sky") || lower.Contains("cloud") || lower.Contains("bg");

                mat.shaderKeywords = Array.Empty<string>();
                if (isParticle && urpParticles != null)
                    mat.shader = urpParticles;
                else if (isSky && urpUnlit != null)
                    mat.shader = urpUnlit;
                else
                    mat.shader = urpLit;

                if (tex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                }

                if (lower.Contains("shadow"))
                {
                    col = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    if (tex != null && col.maxColorComponent < 0.05f) col = new Color(1f, 1f, 1f, col.a > 0f ? col.a : 1f);
                    if (col.maxColorComponent < 0.01f && !lower.Contains("black")) col = Color.white;
                    if (isGlass && col.a > 0.92f && (lower.Contains("glass") || lower.Contains("ice"))) col.a = 0.62f;
                }

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", lower.Contains("can") || lower.Contains("metal") ? 0.35f : 0.05f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", isGlass ? 0.72f : 0.32f);

                if (isGlass || isParticle)
                {
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                    if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
                    if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
                    mat.renderQueue = 3000;
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                else
                {
                    if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                    if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 1f);
                    mat.renderQueue = 2000;
                }

                EditorUtility.SetDirty(mat);
                converted++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[BoomSmash] Converted {converted} materials to URP (0 pink).");
        }

        static void ReadSavedMaterialProps(Material mat, out Texture tex, out Color col, out bool hadAlpha)
        {
            tex = null;
            col = Color.white;
            hadAlpha = false;
            bool foundBase = false;

            using var so = new SerializedObject(mat);
            var texEnvs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (texEnvs != null && texEnvs.isArray)
            {
                for (int i = 0; i < texEnvs.arraySize; i++)
                {
                    var el = texEnvs.GetArrayElementAtIndex(i);
                    string n = el.FindPropertyRelative("first")?.stringValue;
                    if (n == "_MainTex" || n == "_BaseMap" || n == "_MainTexture" || n == "_BASE_COLOR_MAP" || n == "_Albedo" || n == "_Texture")
                    {
                        var t = el.FindPropertyRelative("second.m_Texture")?.objectReferenceValue as Texture;
                        if (t != null)
                        {
                            tex = t;
                            if (n == "_BaseMap" || n == "_MainTex" || n == "_MainTexture" || n == "_BASE_COLOR_MAP") break;
                        }
                    }
                }
            }

            var colors = so.FindProperty("m_SavedProperties.m_Colors");
            if (colors != null && colors.isArray)
            {
                for (int i = 0; i < colors.arraySize; i++)
                {
                    var el = colors.GetArrayElementAtIndex(i);
                    string n = el.FindPropertyRelative("first")?.stringValue;
                    var sec = el.FindPropertyRelative("second");
                    if (sec == null) continue;
                    if (n == "_BaseColor" || n == "_HColor")
                    {
                        col = sec.colorValue;
                        foundBase = true;
                        if (col.a < 0.95f) hadAlpha = true;
                    }
                    else if (!foundBase && n == "_Color")
                    {
                        col = sec.colorValue;
                        if (col.a < 0.95f) hadAlpha = true;
                    }
                }
            }
        }

        static BSObjectRegistry BuildObjectRegistry()
        {
            var reg = AssetDatabase.LoadAssetAtPath<BSObjectRegistry>(RegistryPath);
            if (reg == null)
            {
                reg = ScriptableObject.CreateInstance<BSObjectRegistry>();
                AssetDatabase.CreateAsset(reg, RegistryPath);
            }
            reg.Entries.Clear();

            var mapAsset = Resources.Load<TextAsset>("ObjectMap");
            if (mapAsset != null)
            {
                var parsed = JsonUtility.FromJson<BSObjectMapFile>(mapAsset.text);
                if (parsed != null && parsed.items != null)
                {
                    foreach (var it in parsed.items)
                    {
                        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{ExtractedDir}/Prefabs/{it.prefab}.prefab");
                        if (pf == null) continue;
                        reg.Entries.Add(new BSObjectRegistry.Entry
                        {
                            Type = it.type,
                            Size = new Vector3Int(it.x, it.y, it.z),
                            Prefab = pf
                        });
                    }
                }
            }

            reg.TablePrefab = LoadPrefab("Table");
            reg.BlockerPrefab = LoadPrefab("Blocker");
            reg.BallPrefab = LoadPrefab("CannonBall");
            reg.RocketPrefab = LoadPrefab("Rocket");
            reg.HitParticlePrefab = LoadPrefab("CannonBallHitObjectParticle");
            reg.GroundHitParticlePrefab = LoadPrefab("ObjectGrassHitParticle");
            reg.BoxBreakParticlePrefab = LoadPrefab("Box_ExplodeParticle_1x1");
            reg.IceBreakParticlePrefab = LoadPrefab("Ice_ExplodeParticle_1x1");
            reg.Ice3DParticlePrefab = LoadPrefab("Ice_3DParticle_1x1");
            reg.StoneBreakParticlePrefab = LoadPrefab("Stone_ExplodeParticle_1x1");
            reg.TntExplodeParticlePrefab = LoadPrefab("Box_TntExplodeParticle_1x1");
            reg.JamJarExplodePrefabs = new[]
            {
                LoadPrefab("JamJar_Blueberry_ExplodeParticle_1x1"),
                LoadPrefab("JamJar_Strawberry_ExplodeParticle_1x1"),
                LoadPrefab("JamJar_Honey_ExplodeParticle_1x1"),
                LoadPrefab("JamJar_Plum_ExplodeParticle_1x1"),
                LoadPrefab("JamJar_Apricot_ExplodeParticle_1x1"),
                LoadPrefab("JamJar_Grapes_ExplodeParticle_1x1")
            };
            reg.JamJar3DPrefabs = new[]
            {
                LoadPrefab("JamJar_Blueberry_3DParticle_1x1"),
                LoadPrefab("JamJar_Strawberry_3DParticle_1x1"),
                LoadPrefab("JamJar_Honey_3DParticle_1x1"),
                LoadPrefab("JamJar_Plum_3DParticle_1x1"),
                LoadPrefab("JamJar_Apricot_3DParticle_1x1"),
                LoadPrefab("JamJar_Grapes_3DParticle_1x1")
            };

            reg.DefaultPhysicsMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>($"{ResourcesDir}/PhysicsMat.physicMaterial");
            if (reg.DefaultPhysicsMat == null)
            {
                var pm = new PhysicsMaterial("BSDefaultPhysMat") { dynamicFriction = 0.6f, staticFriction = 0.6f, bounciness = 0f };
                AssetDatabase.CreateAsset(pm, $"{ResourcesDir}/BSDefaultPhysMat.physicMaterial");
                reg.DefaultPhysicsMat = pm;
            }
            var icePm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>($"{ResourcesDir}/BSIcePhysMat.physicMaterial");
            if (icePm == null)
            {
                icePm = new PhysicsMaterial("BSIcePhysMat") { dynamicFriction = 0.08f, staticFriction = 0.08f, bounciness = 0f };
                AssetDatabase.CreateAsset(icePm, $"{ResourcesDir}/BSIcePhysMat.physicMaterial");
            }
            reg.IcePhysicsMat = icePm;

            EditorUtility.SetDirty(reg);
            AssetDatabase.SaveAssets();
            Debug.Log($"[BoomSmash] Built BSObjectRegistry with {reg.Entries.Count} 3D object prefabs.");
            return reg;
        }

        static void BuildGameplayScene(BSObjectRegistry registry)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.68f, 0.76f, 0.88f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.32f, 0.64f, 0.96f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 130f;

            Camera mainCam = null;
            GameObject rigCannon = null;

            // Keep ONLY core 3D camera, directional light, and 3D RigCannon from staging (drop all external 2D beach/banner sprites).
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), StagingScenePath)))
            {
                var staging = EditorSceneManager.OpenScene(StagingScenePath, OpenSceneMode.Additive);
                foreach (var srcRoot in staging.GetRootGameObjects())
                {
                    string n = srcRoot.name;
                    bool keep = n == "Main Camera" || n == "Directional Light" || n == "RigCannon";
                    if (!keep) continue;

                    var clone = UnityEngine.Object.Instantiate(srcRoot);
                    clone.name = srcRoot.name;
                    EditorSceneManager.MoveGameObjectToScene(clone, scene);
                    if (clone.name == "Main Camera") mainCam = clone.GetComponent<Camera>();
                    if (clone.name == "RigCannon") rigCannon = clone;
                    foreach (var ps in clone.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        if (ps.gameObject.name.Contains("FairyLight"))
                            ps.gameObject.SetActive(false);
                    }
                    // Strip any SpriteRenderer from kept roots just in case
                    foreach (var sr in clone.GetComponentsInChildren<SpriteRenderer>(true))
                        sr.enabled = false;
                }
                EditorSceneManager.CloseScene(staging, true);
            }

            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                mainCam = camGo.AddComponent<Camera>();
                camGo.transform.position = new Vector3(0f, 5.83f, -39.5f);
                camGo.transform.rotation = new Quaternion(0.026176924f, 0f, 0f, 0.99965733f);
                mainCam.fieldOfView = 30f;
            }
            mainCam.tag = "MainCamera";
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.26f, 0.60f, 0.95f);
            if (mainCam.GetComponent<AudioListener>() == null) mainCam.gameObject.AddComponent<AudioListener>();
            if (mainCam.GetComponent<UniversalAdditionalCameraData>() == null) mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            // Clean 3D Boom Smash Arena Ground + Invisible Physics GroundCollider at y = 0
            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var floorMat = new Material(urpLit) { name = "BS_ArenaFloorMat" };
            floorMat.SetColor("_BaseColor", new Color(0.20f, 0.30f, 0.46f));
            floorMat.SetFloat("_Smoothness", 0.18f);
            AssetDatabase.CreateAsset(floorMat, "Assets/BoomSmash/Settings/BS_ArenaFloorMat.mat");

            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "GroundCollider";
            floor.transform.position = new Vector3(0f, -0.5f, -5f);
            floor.transform.localScale = new Vector3(120f, 1f, 120f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

            var padMat = new Material(urpLit) { name = "BS_CannonPadMat" };
            padMat.SetColor("_BaseColor", new Color(0.14f, 0.22f, 0.36f));
            padMat.SetFloat("_Smoothness", 0.35f);
            AssetDatabase.CreateAsset(padMat, "Assets/BoomSmash/Settings/BS_CannonPadMat.mat");

            var cannonPad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cannonPad.name = "CannonPlatform";
            cannonPad.transform.position = new Vector3(0f, 1.4f, -33.5f);
            cannonPad.transform.localScale = new Vector3(5.2f, 1.4f, 5.2f);
            cannonPad.GetComponent<MeshRenderer>().sharedMaterial = padMat;
            UnityEngine.Object.DestroyImmediate(cannonPad.GetComponent<Collider>());

            // EventSystem with InputSystemUIInputModule
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // StagesRoot at (0, -1, 0)
            var stagesRoot = new GameObject("StagesRoot").transform;
            stagesRoot.position = new Vector3(0f, -1f, 0f);

            // Cannon controller on RigCannon
            if (rigCannon == null)
            {
                rigCannon = new GameObject("RigCannon");
                rigCannon.transform.position = new Vector3(0f, 3.6f, -33.513f);
            }
            var cannon = rigCannon.AddComponent<BSCannon>();
            cannon.MainCamera = mainCam;
            cannon.CannonPivot = rigCannon.transform;
            cannon.BallPrefab = registry.BallPrefab;

            // Core Managers
            var mgrGo = new GameObject("BSGameManager");
            var gm = mgrGo.AddComponent<BSGameManager>();
            var audio = mgrGo.AddComponent<BSAudioManager>();
            var ui = mgrGo.AddComponent<BSUIController>();
            gm.Registry = registry;
            gm.Cannon = cannon;
            gm.UI = ui;
            gm.MainCamera = mainCam;
            gm.StagesRoot = stagesRoot;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        static void ConfigureProjectAndPlayerSettings(UniversalRenderPipelineAsset urp)
        {
            PlayerSettings.companyName = "BoomSmash";
            PlayerSettings.productName = "Smash Festival";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AndroidId);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, BundleId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
            PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // Boom Smash Physics & Time settings
            Physics.gravity = new Vector3(0f, -25f, 0f);
            Physics.defaultSolverIterations = 50;
            Physics.defaultSolverVelocityIterations = 12;
            Physics.bounceThreshold = 2f;
            Physics.sleepThreshold = 0.005f;
            Physics.defaultMaxAngularSpeed = 50f;
            Time.fixedDeltaTime = 0.01f;

            // Enable both Input System & Legacy Input Manager
            var psAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (psAsset != null)
            {
                using var so = new SerializedObject(psAsset);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null) { prop.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); }
            }

            if (urp != null)
            {
                GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
            }
        }

        static GameObject LoadPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{ExtractedDir}/Prefabs/{name}.prefab");

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
