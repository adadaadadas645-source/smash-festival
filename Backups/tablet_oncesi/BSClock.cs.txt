using UnityEngine;

namespace BoomSmash
{
    /// The clock before a time left: its long hand goes round, the short one after it at a twelfth of the speed.
    public class BSClock : MonoBehaviour
    {
        const float Round = 4f; // seconds for the long hand's turn
        public RectTransform Minute, Hour;

        void Update()
        {
            float turns = Time.unscaledTime / Round;
            Minute.localRotation = Quaternion.Euler(0f, 0f, -360f * Mathf.Repeat(turns, 1f));
            Hour.localRotation = Quaternion.Euler(0f, 0f, -360f * Mathf.Repeat(turns / 12f, 1f));
        }
    }
}
