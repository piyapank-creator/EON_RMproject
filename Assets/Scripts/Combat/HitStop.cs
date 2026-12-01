using System.Collections;
using UnityEngine;

namespace EON.Combat
{
    /// <summary>หยุดเวลาสั้นๆ ตอนตีโดน: HitStop.Do(0.05f) ซ้อนกันได้ ใช้เวลาจริง (ไม่โดน timeScale)</summary>
    public class HitStop : MonoBehaviour
    {
        private const float SlowScale = 0.04f;
        private static HitStop _instance;
        private float _until;
        private Coroutine _routine;

        public static void Do(float seconds)
        {
            if (seconds <= 0f) return;
            if (_instance == null)
            {
                var go = new GameObject("[HitStop]") { hideFlags = HideFlags.HideAndDontSave };
                _instance = go.AddComponent<HitStop>();
            }
            _instance.Begin(seconds);
        }

        private void Begin(float seconds)
        {
            _until = Mathf.Max(_until, Time.unscaledTime + seconds);
            if (_routine == null) _routine = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            Time.timeScale = SlowScale;
            while (Time.unscaledTime < _until) yield return null;
            Time.timeScale = 1f;
            _routine = null;
        }

        private void OnDisable()
        {
            if (_routine != null) Time.timeScale = 1f;
        }
    }
}
