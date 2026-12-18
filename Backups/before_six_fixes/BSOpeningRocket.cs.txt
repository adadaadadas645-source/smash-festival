using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BoomSmash
{
    /// The rocket power: three fireworks pop up under the table, their fuses spark and smoke, then they go off one after another:
    /// the first straight up out of sight and down on the top of the stack, the second round the left side and in, the third round
    /// the right side and in. Each bursts where it strikes.
    public class BSOpeningRocket : MonoBehaviour
    {
        public static float Reach = 0.7f, Push = 12f; // of one burst: a cannon's good hit where it strikes, not the whole table
        const float PopEvery = 0.1f, FuseTime = 0.95f, LaunchEvery = 0.32f;

        public static BSOpeningRocket Launch()
        {
            var r = new GameObject("Rockets").AddComponent<BSOpeningRocket>();
            r.StartCoroutine(r.Run());
            return r;
        }

        int _flying;

        IEnumerator Run()
        {
            var gm = BSGameManager.Instance;
            Bounds stack = gm.StackBounds();
            // In front of the table's leg, in the middle.
            Vector3 spot = new Vector3(stack.center.x, gm.TableTopY - 2.25f, stack.min.z - 1.6f);
            var places = new[] { new Vector3(-0.72f, 0.1f, 0.3f), new Vector3(0.78f, 0.15f, 0.45f), new Vector3(0.02f, -0.12f, 0f) };
            var leans = new[] { 9f, -13f, -2f };
            var rockets = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                rockets[i] = BSItemSkin.Rocket(transform);
                rockets[i].SetPositionAndRotation(spot + places[i], Quaternion.Euler(0f, 0f, leans[i]));
                StartCoroutine(Pop(rockets[i]));
                BSAudioManager.Instance?.PlayUi("popupOpen");
                yield return new WaitForSeconds(PopEvery);
            }

            // The fuses: sparks first, then fire and smoke, the rockets shaking.
            float smoke = 0f, spark = 0f;
            for (float t = 0f; t < FuseTime; t += Time.deltaTime)
            {
                float heat = Mathf.Clamp01(t / FuseTime);
                for (int i = 0; i < 3; i++)
                    rockets[i].position = spot + places[i] + (Vector3)(Random.insideUnitCircle * (0.05f * heat * heat));
                for (spark += Time.deltaTime * Mathf.Lerp(20f, 70f, heat); spark > 1f; spark--) Spark(Foot(rockets[Random.Range(0, 3)]), 2.6f);
                if (t > FuseTime * 0.5f)
                    for (smoke += Time.deltaTime * 34f; smoke > 1f; smoke--)
                        Smoke(Foot(rockets[Random.Range(0, 3)]) + Vector3.down * 0.1f, 0.5f, 1.5f, 0.32f, Vector3.down * 2.2f);
                yield return null;
            }

            _flying = 3;
            StartCoroutine(Fly(rockets[0], 0, stack));
            yield return new WaitForSeconds(LaunchEvery);
            StartCoroutine(Fly(rockets[2], 1, stack));
            yield return new WaitForSeconds(LaunchEvery);
            StartCoroutine(Fly(rockets[1], 2, stack));
            while (_flying > 0) yield return null;
            yield return new WaitForSeconds(0.2f);
            Destroy(gameObject);
        }

        static Vector3 Foot(Transform rocket) => rocket.position - rocket.up * 1.25f;

        static IEnumerator Pop(Transform r)
        {
            for (float t = 0f; t < 0.3f && r != null; t += Time.deltaTime)
            {
                float k = t / 0.3f, s = k - 1f;
                r.localScale = Vector3.one * Mathf.Max(0.01f, 1f + 2.7f * s * s * s + 1.7f * s * s);
                yield return null;
            }
            if (r != null) r.localScale = Vector3.one;
        }

        IEnumerator Fly(Transform r, int which, Bounds stack)
        {
            var gm = BSGameManager.Instance;
            BSAudioManager.Instance?.Play("fireworkLaunch", 0.8f);
            BSAudioManager.Instance?.VibrateLight();
            Vector3 from = r.position, up = r.up;
            float front = stack.min.z - 1.4f;
            if (which == 0)
            {
                // Out over the top of the screen, a breath, and down.
                var cam = gm.MainCamera;
                float high = cam.ViewportToWorldPoint(new Vector3(0.5f, 1.12f, cam.WorldToViewportPoint(from).z)).y;
                yield return Along(r, from, from + up * 2f, new Vector3(from.x, high - 2f, front), new Vector3(from.x, high, front), 0.8f, 1.6f);
                r.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.3f);
                r.gameObject.SetActive(true);
                Vector3 at = gm.RocketTarget(0f, 1f, stack);
                Vector3 start = new Vector3(at.x, high, at.z);
                yield return Along(r, start, Vector3.Lerp(start, at, 0.3f), Vector3.Lerp(start, at, 0.7f), at, 0.65f, 1.15f);
                Burst(r, at);
            }
            else
            {
                float side = which == 1 ? -1f : 1f;
                Vector3 at = gm.RocketTarget(-side * 0.26f, 0.62f, stack);
                float wide = stack.extents.x + 1.4f;
                Vector3 low = new Vector3(stack.center.x + side * wide, gm.TableTopY - 1.6f, front);
                Vector3 high = new Vector3(stack.center.x + side * (wide + 0.4f), Mathf.Lerp(gm.TableTopY, at.y, 0.95f), front);
                yield return Along(r, from, low, high, at, 1.5f, 1.2f);
                Burst(r, at);
            }
            _flying--;
        }

        /// Along a curve, nose first, smoke and sparks behind it.
        static IEnumerator Along(Transform r, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float seconds, float rush)
        {
            Vector3 last = Foot(r);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.Pow(t / seconds, rush), u = 1f - k;
                r.position = u * u * u * a + 3f * u * u * k * b + 3f * u * k * k * c + k * k * k * d;
                Vector3 way = 3f * u * u * (b - a) + 6f * u * k * (c - b) + 3f * k * k * (d - c);
                if (way.sqrMagnitude > 0.0001f) r.rotation = Quaternion.FromToRotation(Vector3.up, way.normalized);
                Vector3 foot = Foot(r);
                int puffs = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(last, foot) / 0.55f), 1, 7);
                for (int i = 1; i <= puffs; i++) Smoke(Vector3.Lerp(last, foot, i / (float)puffs), 0.75f, 1.35f, 0.55f, Vector3.zero);
                for (int i = 1; i <= puffs; i++)
                    BSSpriteFx.Spawn("fx_shot_glint", Vector3.Lerp(last, foot, i / (float)puffs), 1.5f, 0.5f, 0.2f, 15)?.Tint(Color.white, Fire);
                Spark(foot, 1.6f);
                last = foot;
                yield return null;
            }
            r.position = d;
        }

        static readonly Color Fire = new Color(1f, 0.93f, 0.45f), Ember = new Color(1f, 0.5f, 0.12f);

        static void Smoke(Vector3 at, float from, float to, float life, Vector3 velocity) =>
            BSSpriteFx.Spawn("fx_smoke", at + (Vector3)(Random.insideUnitCircle * 0.22f), from * Random.Range(0.6f, 1.2f), to * Random.Range(0.8f, 1.25f), life * Random.Range(0.7f, 1.2f), 14, velocity, 0.5f)?.Tint(Fire, Ember);

        static void Spark(Vector3 at, float speed)
        {
            Vector2 way = Random.insideUnitCircle * (speed * 1.3f) + Vector2.down * speed * 0.6f;
            BSSpriteFx.Spawn("fx_shot_glint", at, Random.Range(0.3f, 0.6f), 0.05f, Random.Range(0.25f, 0.5f), 15, way)?.Tint(new Color(1f, 0.95f, 0.5f), new Color(1f, 0.7f, 0.2f));
        }

        void Burst(Transform r, Vector3 at)
        {
            Destroy(r.gameObject);
            var gm = BSGameManager.Instance;
            BSAudioManager.Instance?.Play(Random.value < 0.5f ? "firework1" : "firework2", 1f);
            BSAudioManager.Instance?.VibrateLight();
            gm.RocketLanded();

            Vector3 near = at + Vector3.back * 1.2f;
            BSSpriteFx.Spawn("fx_shot_glint", near, 2.2f, 5.4f, 0.16f, 26);
            BSSpriteFx.Spawn("fx_shot_blast", near, 1.6f, 5.2f, 0.34f, 24);
            BSSpriteFx.Spawn("fx_shot_spark", near, 1.4f, 6f, 0.42f, 25);
            BSSpriteFx.Spawn("fx_impact_ring", near, 1f, 6.2f, 0.45f, 23)?.Tint(new Color(0.6f, 0.95f, 1f), new Color(1f, 0.85f, 0.3f));
            BSSpriteFx.Spawn("fx_smoke", near, 1.4f, 3.8f, 0.6f, 21, Vector3.up * 0.5f, 0.6f)?.Tint(Fire, Ember);
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18f;
                BSSpriteFx.Spawn("fx_shot_glint", near, Random.Range(0.6f, 1.1f), 0.1f, Random.Range(0.35f, 0.65f), 25,
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * Random.Range(5f, 9f))?.Tint(Fire, i % 2 == 0 ? Ember : new Color(0.5f, 0.9f, 1f));
            }

            gm.FreeTables();
            var done = new HashSet<BSSmashObject>();
            // Like a ball's blow: what is round the spot, and behind it, is driven back off the table.
            foreach (var hit in Physics.OverlapCapsule(at, at + Vector3.forward * 3f, Reach))
            {
                var obj = hit.GetComponentInParent<BSSmashObject>();
                if (obj == null || obj.IsCleared || !done.Add(obj)) continue;
                if (obj.Category == BSObjectCategory.Tnt) { obj.DetonateTnt(); continue; }
                if (obj.Category == BSObjectCategory.JamJar)
                {
                    obj.Shatter(obj.transform.position);
                    continue;
                }
                if (obj.Body == null) continue;
                Vector3 off = obj.transform.position - at;
                off.z = 0f;
                float near01 = 1f - 0.5f * Mathf.Clamp01(off.magnitude / (Reach + 0.5f));
                Vector3 dir = (Vector3.forward + Vector3.up * 0.3f + off * 0.35f).normalized;
                obj.Body.AddForce(dir * (Push * near01 * obj.Body.mass), ForceMode.Impulse);
                obj.Body.AddTorque(Random.insideUnitSphere * (6f * near01), ForceMode.Impulse);
            }
        }
    }
}
