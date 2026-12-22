using UnityEditor;
using UnityEngine;

namespace BoomSmash.EditorTools
{
    /// Tries the Update card in the editor, where the server is never asked: the choice is kept until "Stop Test", so it also
    /// shows at the next Play. "Required" has no close; stop the test to get rid of it.
    static class BSUpdateTestMenu
    {
        const string Key = "bs_update_test";

        [MenuItem("BoomSmash/Update Card/Show Offered (with X)")]
        static void Offered() => Test("optional");

        [MenuItem("BoomSmash/Update Card/Show Required (no X)")]
        static void Required() => Test("forced");

        [MenuItem("BoomSmash/Update Card/Stop Test")]
        static void Stop()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            Debug.Log("Update card test stopped. (A required card already open stays until Play is stopped.)");
        }

        static void Test(string mode)
        {
            PlayerPrefs.SetString(Key, mode);
            PlayerPrefs.Save();
            var ui = Application.isPlaying ? Object.FindAnyObjectByType<BSUIController>() : null;
            if (ui != null) ui.TestUpdate();
            Debug.Log($"Update card test: {mode}. " + (ui != null ? "Opened now." : "It opens on the home page at the next Play."));
        }
    }
}
