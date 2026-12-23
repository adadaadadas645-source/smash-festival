using UnityEditor;
using UnityEngine;

namespace BoomSmash.EditorTools
{
    /// Tries the game in another language in the editor (and in a development build) while the switch in BSLoc is off. The
    /// choice is kept until "Stop Test" and is read at the start of Play, so press Play again after choosing.
    static class BSLanguageTestMenu
    {
        [MenuItem("BoomSmash/Language/German")] static void De() => Test("de");
        [MenuItem("BoomSmash/Language/French")] static void Fr() => Test("fr");
        [MenuItem("BoomSmash/Language/Spanish")] static void Es() => Test("es");
        [MenuItem("BoomSmash/Language/Portuguese (Brazil)")] static void Pt() => Test("pt");
        [MenuItem("BoomSmash/Language/Italian")] static void It() => Test("it");
        [MenuItem("BoomSmash/Language/Russian")] static void Ru() => Test("ru");
        [MenuItem("BoomSmash/Language/Turkish")] static void Tr() => Test("tr");
        [MenuItem("BoomSmash/Language/Indonesian")] static void Id() => Test("id");
        [MenuItem("BoomSmash/Language/Japanese")] static void Ja() => Test("ja");
        [MenuItem("BoomSmash/Language/Korean")] static void Ko() => Test("ko");
        [MenuItem("BoomSmash/Language/Chinese (Simplified)")] static void Zh() => Test("zh");
        [MenuItem("BoomSmash/Language/English")] static void En() => Test("en");

        [MenuItem("BoomSmash/Language/Stop Test")]
        static void Stop()
        {
            PlayerPrefs.DeleteKey(BSLoc.TestKey);
            PlayerPrefs.Save();
            Debug.Log("Language test stopped: the game follows the switch in BSLoc again.");
        }

        static void Test(string lang)
        {
            PlayerPrefs.SetString(BSLoc.TestKey, lang);
            PlayerPrefs.Save();
            Debug.Log($"Language test: {lang}. It shows from the next Play.");
        }
    }
}
