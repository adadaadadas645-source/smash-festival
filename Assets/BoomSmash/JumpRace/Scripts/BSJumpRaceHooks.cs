using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// Joins the Jump Race to the rest of the game. Everything about the race lives in this folder
    /// (Assets/BoomSmash/JumpRace); delete the folder and the game builds without it.
    public partial class BSUIController
    {
        partial void BuildFeatureUi(Transform root) => BuildJumpUi(root);

        partial void TickFeatures() => TickJump();

        partial void AddFeatureBadges(Vector2 left)
        {
            MakeEventMedallion(_menuRoot.transform, "EventJump", "badge_jump", "", left, new Vector2(22f, -770f), OpenJump);
            // The size at which the badge in the film is as large as its picture.
            AddBadgeFilm("EventJump", "badge_jump", 190f);
        }

        partial void AddFeatureOverlays(List<GameObject> list)
        {
            list.Add(_jumpIntro); list.Add(_jumpMatch); list.Add(_jumpTrack); list.Add(_jumpInfo);
            list.Add(_jumpOver); list.Add(_jumpDone); list.Add(_jumpUnlock); list.Add(_jumpWon);
            list.Add(_jumpLeave); list.Add(_jumpEnded); list.Add(_jumpCongrats);
        }
    }

    public partial class BSGameManager
    {
        partial void OnFeatureLevelLost() => BSJumpRace.Lost();

        partial void OnFeatureLevelWon(bool firstTry) => BSJumpRace.Won(firstTry);
    }
}
