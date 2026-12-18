using System.Collections;
using UnityEngine;

namespace BoomSmash
{
    public class BSOpeningRocket : MonoBehaviour
    {
        public void Launch(Vector3 start, Vector3 target)
        {
            StartCoroutine(FlightRoutine(start, target));
        }

        IEnumerator FlightRoutine(Vector3 p0, Vector3 p2)
        {
            BSAudioManager.Instance?.Play("fireworkLaunch", 0.9f);
            Vector3 mid = (p0 + p2) * 0.5f + new Vector3(Random.Range(-3.5f, 3.5f), 6.5f, 0f);
            float duration = 0.85f;
            float elapsed = 0f;
            BSAudioManager.Instance?.Play("whoosh", 0.75f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float u = 1f - t;
                Vector3 pos = u * u * p0 + 2f * u * t * mid + t * t * p2;
                Vector3 deriv = 2f * u * (mid - p0) + 2f * t * (p2 - mid);
                transform.position = pos;
                if (deriv.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(deriv.normalized, Vector3.up);
                yield return null;
            }

            BSAudioManager.Instance?.Play("firework1", 1f);
            BSGameManager.Instance?.SpawnBreakEffect(BSObjectCategory.Tnt, p2);

            var hits = Physics.OverlapSphere(p2, 4.2f);
            for (int i = 0; i < hits.Length; i++)
            {
                var obj = hits[i].GetComponentInParent<BSSmashObject>();
                if (obj == null || obj.IsCleared) continue;
                if (obj.Category == BSObjectCategory.Tnt) { obj.DetonateTnt(); continue; }
                if (obj.Category == BSObjectCategory.JamJar || obj.Category == BSObjectCategory.Ice)
                {
                    obj.Shatter(obj.transform.position);
                    continue;
                }
                if (obj.Body != null)
                {
                    Vector3 dir = (obj.transform.position - p2 + Vector3.up * 1.6f).normalized;
                    obj.Body.AddForce(dir * (28f * obj.Body.mass), ForceMode.Impulse);
                    obj.Body.AddTorque(Random.insideUnitSphere * 14f, ForceMode.Impulse);
                }
            }

            Destroy(gameObject);
        }
    }
}
