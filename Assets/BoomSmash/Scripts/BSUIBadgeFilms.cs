using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BoomSmash
{
    /// The home page's badges are alive: each is a short film that plays round and round over its still picture.
    public partial class BSUIController
    {
        readonly List<(Image still, PackedFilm film)> _badgeFilms = new List<(Image, PackedFilm)>();

        void BuildBadgeFilms()
        {
            // The size at which the badge in the film is as large as its picture.
            AddBadgeFilm("EventBalloon", "badge_balloon", 254f);
            AddBadgeFilm("EventDuck", "badge_duck", 237.5f);
            AddBadgeFilm("EventJump", "badge_jump", 190f);
            AddBadgeFilm("NoAdsBadge", "badge_remove_ads", 265.5f);
        }

        void AddBadgeFilm(string badge, string clip, float size)
        {
            var still = _menuRoot.transform.Find(badge + "/Art").GetComponent<Image>();
            var film = MakeFilm(still.transform, clip, true);
            if (film == null) return;
            Center(film.Screen.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
            _badgeFilms.Add((still, film));
        }

        /// They rest while the home page is not there; the still picture shows until a film's first frame is ready.
        void TickBadgeFilms()
        {
            foreach (var (still, film) in _badgeFilms)
            {
                bool seen = still.gameObject.activeInHierarchy;
                if (seen && !film.Player.isPlaying)
                {
                    if (film.Running) film.Player.Play(); // stopped by the phone, not by us
                    else if (!film.Player.sendFrameReadyEvents) RunFilm(film);
                }
                else if (!seen && (film.Running || film.Player.sendFrameReadyEvents))
                {
                    film.Player.sendFrameReadyEvents = false;
                    RestFilm(film);
                }
                // Hidden, not switched off: it is what takes the tap.
                if (seen) still.canvasRenderer.SetAlpha(film.Running ? 0f : 1f);
            }
        }
    }
}
