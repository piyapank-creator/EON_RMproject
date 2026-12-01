using UnityEngine;

namespace EON.Combat
{
    /// <summary>ตัวเลขดาเมจลอยขึ้นแล้วจางหาย (ใช้ TextMesh ไม่ต้องพึ่งฟอนต์/Canvas) เรียก DamagePopup.Spawn(...)</summary>
    public class DamagePopup : MonoBehaviour
    {
        private static Font _font;

        private TextMesh _text;
        private float _age;
        private float _life = 0.8f;
        private Vector3 _velocity;
        private Color _color;

        public static void Spawn(Vector3 position, string text, Color color, float scale = 1f)
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("DamagePopup");
            go.transform.position = position + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.font = _font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = 0.07f * scale;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _font.material;
            mr.sortingOrder = 200;
            var popup = go.AddComponent<DamagePopup>();
            popup._text = tm;
            popup._color = color;
            popup._velocity = new Vector3(Random.Range(-0.3f, 0.3f), 2.2f, 0f);
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            transform.position += _velocity * Time.unscaledDeltaTime;
            _velocity.y = Mathf.MoveTowards(_velocity.y, 0.4f, 6f * Time.unscaledDeltaTime);
            var t = _age / _life;
            // เด้งขยายตอนเริ่ม แล้วจาง
            var pop = 1f + Mathf.Max(0f, 0.35f - t * 2f);
            transform.localScale = Vector3.one * pop;
            var c = _color; c.a = Mathf.Clamp01(1f - Mathf.Max(0f, t - 0.5f) * 2f);
            _text.color = c;
            if (_age >= _life) Destroy(gameObject);
        }
    }
}
