using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;
using Debug = UnityEngine.Debug;

namespace BoomSmash.EditorTools
{
    /// What the ads need in the phone's Xcode project (Plugins/iOS/BSAds.mm): in Info.plist the tracking question's text and the ad
    /// networks' SKAdNetwork ids, and Unity LevelPlay with Unity Ads through CocoaPods. That project is opened, and built, as
    /// Unity-iPhone.xcworkspace from then on. The simulator's project gets none of it: there a test screen stands in.
    public class BSIosAds : IPostprocessBuildWithReport
    {
        const string Pods = "  pod 'IronSourceSDK', '9.8.0.0'\n  pod 'IronSourceUnityAdsAdapter', '5.14.0.0'\n";

        /// Meta's SDK (Plugins/iOS/BSMeta.m), from Meta's own files: CocoaPods' list ends before this version. Do not go back to
        /// 18.1.0 - 19.0.1, with which some phones could not open the game after an App Store update. Its frameworks are dynamic, so
        /// they stand under the app's target too, which puts them into the app.
        const string MetaVersion = "19.1.0";
        static string MetaPods
        {
            get
            {
                string pods = "";
                foreach (string pod in new[] { "FBSDKCoreKit_Basics", "FBAEMKit", "FBSDKCoreKit" })
                    pods += $"  pod '{pod}', :podspec => 'https://raw.githubusercontent.com/facebook/facebook-ios-sdk/v{MetaVersion}/{pod}.podspec'\n";
                return pods;
            }
        }

        /// Google's consent form (Plugins/iOS/BSConsent.mm), once the game has its AdMob app's id.
        static string ConsentPod => BSConsent.AdMobIos.Length > 0 ? "  pod 'GoogleUserMessagingPlatform', '~> 3.0'\n" : "";

        const string TrackingText = "Your data will be used to show you ads that are more relevant to you. Your choice does not change the game.";

        /// Unity Ads' and ironSource's lists with AdMob's (November 2026). Unity's dashboard says when some are missing.
        static readonly string[] SkAdNetworks =
        {
            "cstr6suwn9", "4fzdc2evr5", "2fnua5tdw4", "ydx93a7ass", "p78axxw29g", "v72qych5uu",
            "ludvb6z3bs", "cp8zw746q7", "3sh42y64q3", "c6k4g5qg8m", "s39g8k73mm", "wg4vff78zm",
            "3qy4746246", "f38h382jlk", "hs6bdukanm", "mlmmfzh3r3", "v4nxqhlyqp", "wzmmz9fp6w",
            "su67r6k2v3", "yclnxrl5pm", "t38b2kh725", "7ug5zh24hu", "gta9lk7p23", "vutu7akeur",
            "y5ghdn5j9k", "v9wttpbfk9", "n38lu8286q", "47vhws6wlr", "kbd757ywx3", "9t245vhmpl",
            "a2p9lx4jpn", "22mmun2rn5", "44jx6755aq", "k674qkevps", "4468km3ulz", "2u9pt9hc89",
            "8s468mfl3y", "klf5c3l5u5", "ppxm28t8ap", "kbmxgpxpgc", "uw77j35x4d", "578prtvx9j",
            "4dzt52r2t5", "tl55sbb4fm", "c3frkrj4fj", "e5fvkxwrpn", "8c4e2ghe7u", "3rd42ekr43",
            "97r2b46745", "3qcr597p9d", "6yxyv74ff7", "k6y4y55b64", "294l99pt4k", "5f5u5tfb26",
            "9nlqeag3gk", "xga6mpmplv", "m8dbw4sv7c", "f73kdq92p3", "prcb7njmu6", "5a6flpkh64",
            "4pfyvq9l8r", "424m5254lk", "77y3x8wds4", "32z4fx6l9h", "f7s53z58qe", "4w7y6s5ca2",
            "mj797d8u6f", "v79kvwwj4g", "glqzh8vgby", "x44k69ngh6", "mp6xlyr22a", "vhf287vqwu",
            "5lm9lj6jb7", "488r3q3dtq", "zq492l623r", "a8cz6cu7e5", "238da6jt44", "5l3tpt7t6e",
            "g6gcrrvk4p", "pwa73g5rt2", "zmvfpc5aq8", "5tjdwbrq8w", "lr83yxwka7", "w9q455wk68",
            "9rd848q2bz", "n9x2a789qt", "feyaarzu9v", "mqn7fxpca7", "av6w8kgt66",
        };

        /// The simulator's build made to see the consent form: it alone gets that form's pod and id.
        public static bool ConsentTest;

        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.iOS) return;
            string path = report.summary.outputPath;
            if (PlayerSettings.iOS.sdkVersion != iOSSdkVersion.DeviceSDK)
            {
                if (ConsentTest) AddConsentOnly(path);
                return;
            }

            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            plist.root.SetString("NSUserTrackingUsageDescription", TrackingText);
            var items = plist.root.CreateArray("SKAdNetworkItems");
            foreach (string id in SkAdNetworks) items.AddDict().SetString("SKAdNetworkIdentifier", id + ".skadnetwork");
            // Meta: nothing by itself, BSMeta.m tells it what happened.
            foreach (string off in new[] { "FacebookAutoLogAppEventsEnabled", "FBSDKAutoLogMetaDataEnabled", "FBSDKAutoLogProductImprovementEnabled" })
                plist.root.SetBoolean(off, false);
            if (BSMeta.Ready)
            {
                plist.root.SetString("FacebookAppID", BSMeta.AppId);
                plist.root.SetString("FacebookClientToken", BSMeta.ClientToken);
                plist.root.SetString("FacebookDisplayName", UnityEngine.Application.productName);
            }
            else Debug.LogWarning("META ids are empty (Scripts/BSMeta.cs): this build does not measure the ads");
            if (BSConsent.AdMobIos.Length > 0) plist.root.SetString("GADApplicationIdentifier", BSConsent.AdMobIos);
            else Debug.LogWarning("CONSENT the AdMob id is empty (Scripts/BSConsent.cs): no consent form in this build");
            plist.WriteToFile(file);

            file = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromFile(file);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", false);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AdSupport.framework", false);
            project.WriteToFile(file);

            File.WriteAllText(Path.Combine(path, "Podfile"),
                "source 'https://cdn.cocoapods.org/'\nplatform :ios, '15.0'\n\ntarget 'UnityFramework' do\n" + Pods + ConsentPod + MetaPods +
                "end\n\ntarget 'Unity-iPhone' do\n" + MetaPods + "end\n\nuse_frameworks! :linkage => :static\n");
            InstallPods(path);
        }

        static void AddConsentOnly(string path)
        {
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            plist.root.SetString("GADApplicationIdentifier", BSConsent.AdMobIos);
            plist.WriteToFile(file);
            File.WriteAllText(Path.Combine(path, "Podfile"),
                "source 'https://cdn.cocoapods.org/'\nplatform :ios, '15.0'\n\ntarget 'UnityFramework' do\n" + ConsentPod +
                "end\n\nuse_frameworks! :linkage => :static\n");
            InstallPods(path);
        }

        static void InstallPods(string path)
        {
            var info = new ProcessStartInfo("/bin/bash", "-lc \"pod install\"") { WorkingDirectory = path, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            info.EnvironmentVariables["PATH"] = "/opt/homebrew/bin:/usr/local/bin:" + System.Environment.GetEnvironmentVariable("PATH");
            info.EnvironmentVariables["LANG"] = "en_US.UTF-8";
            using (var p = Process.Start(info))
            {
                // Both read at once: a full pipe would stop the other.
                var err = p.StandardError.ReadToEndAsync();
                string output = p.StandardOutput.ReadToEnd() + err.Result;
                p.WaitForExit();
                if (p.ExitCode != 0) Debug.LogError($"ADS pod install failed ({p.ExitCode}): run it by hand in {path}\n{output}");
                else Debug.Log($"ADS pod install done: open {path}/Unity-iPhone.xcworkspace");
            }
        }
    }
}
