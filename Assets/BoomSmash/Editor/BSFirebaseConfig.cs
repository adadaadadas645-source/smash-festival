using System;
using System.IO;
using System.Security;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace BoomSmash.EditorTools
{
    /// What Google's gradle plugin would do with google-services.json, done here: the Firebase project of the Android app
    /// com.blocks.boom (Assets/Firebase/google-services.json) written as string resources of the Android build, so that
    /// Firebase Cloud Messaging can start (Plugins/Android/BSPush.androidlib). Without a client for this package nothing is
    /// written: no push token, everything else as before.
    class BSFirebaseConfig : IPostGenerateGradleAndroidProject
    {
        const string Source = "Assets/Firebase/google-services.json";

        [Serializable] class Project { public string project_number, project_id, storage_bucket; }
        [Serializable] class AndroidInfo { public string package_name; }
        [Serializable] class ClientInfo { public string mobilesdk_app_id; public AndroidInfo android_client_info; }
        [Serializable] class ApiKey { public string current_key; }
        [Serializable] class Client { public ClientInfo client_info; public ApiKey[] api_key; }
        [Serializable] class Services { public Project project_info; public Client[] client; }

        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string package = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (!File.Exists(Source))
            {
                Debug.LogWarning($"FIREBASE no {Source}: Android pushes are off in this build.");
                return;
            }
            Services s = null;
            try { s = JsonUtility.FromJson<Services>(File.ReadAllText(Source)); }
            catch (ArgumentException) { }
            Client c = null;
            if (s?.client != null) foreach (var x in s.client) if (x?.client_info?.android_client_info?.package_name == package) c = x;
            if (s?.project_info == null || c == null)
            {
                Debug.LogWarning($"FIREBASE google-services.json has no app for {package}: Android pushes are off. Add the Android app {package} in the Firebase console and download its file.");
                return;
            }
            string key = c.api_key != null && c.api_key.Length > 0 ? c.api_key[0].current_key ?? "" : "";
            var values = new System.Collections.Generic.Dictionary<string, string>
            {
                ["google_app_id"] = c.client_info.mobilesdk_app_id,
                ["gcm_defaultSenderId"] = s.project_info.project_number,
                ["project_id"] = s.project_info.project_id,
                ["google_api_key"] = key,
            };
            if (!string.IsNullOrEmpty(s.project_info.storage_bucket)) values["google_storage_bucket"] = s.project_info.storage_bucket;
            // Into the game's own module (unityLibrary), so the launcher and every library see them.
            string dir = Path.Combine(path, "src/main/res/values");
            Directory.CreateDirectory(dir);
            var xml = new System.Text.StringBuilder("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n");
            foreach (var kv in values) xml.Append($"    <string name=\"{kv.Key}\" translatable=\"false\">{SecurityElement.Escape(kv.Value)}</string>\n");
            xml.Append("</resources>\n");
            File.WriteAllText(Path.Combine(dir, "firebase_config.xml"), xml.ToString());
            Debug.Log($"FIREBASE config written for {package} (app {values["google_app_id"]})");
        }
    }
}
