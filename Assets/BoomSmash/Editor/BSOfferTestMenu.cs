using UnityEditor;
using UnityEngine;

namespace BoomSmash.EditorTools
{
    /// Tries the offers in the editor, while playing: a campaign that starts now (from level 10 on) and the Remove Ads card as it
    /// opens by itself after the day's ads.
    static class BSOfferTestMenu
    {
        [MenuItem("BoomSmash/Offers/Start Campaign Now")]
        static void Campaign()
        {
            var ui = Application.isPlaying ? Object.FindAnyObjectByType<BSUIController>() : null;
            if (ui == null) { Debug.Log("Press Play first."); return; }
            ui.TestCampaign();
        }

        [MenuItem("BoomSmash/Offers/Show Tired of Ads")]
        static void NoAds()
        {
            var ui = Application.isPlaying ? Object.FindAnyObjectByType<BSUIController>() : null;
            if (ui == null) { Debug.Log("Press Play first."); return; }
            ui.TestNoAdsAsk();
        }

        [MenuItem("BoomSmash/Offers/Forget Campaigns and Ads Count")]
        static void Forget()
        {
            foreach (var k in new[] { "bs_camp_pack", "bs_camp_ends", "bs_camp_bought", "bs_camp_next", "bs_camp_turn", "bs_camp_seen",
                         "bs_camp_level", "bs_camp_day", "bs_camp_owed_deal", "bs_inter_day", "bs_inter_seen", "bs_noads_asked" })
                PlayerPrefs.DeleteKey(k);
            PlayerPrefs.Save();
            Debug.Log("Campaigns and today's ads count forgotten.");
        }
    }
}
