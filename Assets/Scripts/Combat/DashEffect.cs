using UnityEngine;

namespace EON.Combat
{
    /// <summary>
    /// เอฟเฟกต์ Dash ใช้ร่วมกันได้ทั้งศัตรูและผู้เล่น: ภาพเงาตกค้าง (afterimage) ไล่ตามตัวละคร + ฝุ่นฟุ้งตอนเริ่มพุ่ง
    /// สร้างจากโค้ดทั้งหมด ไม่ต้องมี asset
    /// </summary>
    public static class DashEffect
    {
        private static Sprite _dot;

        /// <summary>เงาตกค้าง 1 ภาพ ณ ตำแหน่ง/เฟรมปัจจุบันของ source แล้วค่อยๆ จางหาย</summary>
        public static void Ghost(SpriteRenderer source, Color tint, float life = 0.26f)
        {
            if (source == null || source.sprite == null) return;
            var go = new GameObject("DashGhost");
            var t = source.transform;
            go.transform.SetPositionAndRotation(t.position, t.rotation);
            go.transform.localScale = t.lossyScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = source.sprite;
            sr.flipX = source.flipX;
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder - 1;
            sr.color = tint;
            go.AddComponent<FadeAndDie>().Init(sr, tint, life, 0f, default);
        }

        /// <summary>ฝุ่นฟุ้งที่เท้า: จุดกลมๆ กระจายสวนทิศพุ่ง</summary>
        public static void Dust(Vector2 feetPos, Vector2 dashDir, int count = 7)
        {
            EnsureDot();
            var back = dashDir.sqrMagnitude > 0.0001f ? -dashDir.normalized : Vector2.down;
            for (var i = 0; i < count; i++)
            {
                var go = new GameObject("DashDust");
                var jitter = Random.insideUnitCircle * 0.18f;
                go.transform.position = feetPos + jitter + back * Random.Range(0f, 0.25f);
                var s = Random.Range(0.12f, 0.24f);
                go.transform.localScale = new Vector3(s, s, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _dot;
                sr.sortingOrder = 8;
                var c = new Color(0.72f, 0.68f, 0.62f, 0.7f);
                sr.color = c;
                var vel = back * Random.Range(0.6f, 1.6f) + Random.insideUnitCircle * 0.9f;
                go.AddComponent<FadeAndDie>().Init(sr, c, Random.Range(0.28f, 0.45f), 1.8f, vel);
            }
        }

        private static void EnsureDot()
        {
            if (_dot != null) return;
            const int N = 16;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < N; y++)
                for (var x = 0; x < N; x++)
                {
                    var dx = (x + 0.5f) / N * 2f - 1f; var dy = (y + 0.5f) / N * 2f - 1f;
                    tex.SetPixel(x, y, dx * dx + dy * dy <= 1f ? Color.white : Color.clear);
                }
            tex.Apply();
            _dot = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        }

        private class FadeAndDie : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private Color _c;
            private float _life, _t, _grow;
            private Vector2 _vel;
            private Vector3 _baseScale;

            public void Init(SpriteRenderer sr, Color c, float life, float grow, Vector2 vel)
            {
                _sr = sr; _c = c; _life = Mathf.Max(0.01f, life); _grow = grow; _vel = vel; _baseScale = transform.localScale;
            }

            private void Update()
            {
                _t += Time.deltaTime;
                var k = Mathf.Clamp01(_t / _life);
                var col = _c; col.a = _c.a * (1f - k);
                _sr.color = col;
                if (_grow > 0f) transform.localScale = _baseScale * (1f + _grow * k);
                if (_vel != Vector2.zero) transform.position += (Vector3)(_vel * Time.deltaTime * (1f - k));
                if (k >= 1f) Destroy(gameObject);
            }
        }
    }
}
