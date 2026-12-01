using UnityEngine;

namespace EON.Combat
{
    /// <summary>แถบ HP ลอยเหนือหัว (วาดจากสไปรต์สี่เหลี่ยมสร้างเอง ไม่ต้องมี asset) แสดงเมื่อเริ่มโดนตี</summary>
    [RequireComponent(typeof(Health))]
    public class WorldHealthBar : MonoBehaviour
    {
        private static Sprite _white;

        [SerializeField] private Vector2 _offset = new Vector2(0f, 1.55f);
        [SerializeField] private float _width = 1.0f;
        [SerializeField] private float _height = 0.12f;
        [SerializeField] private bool _hideWhenFull = true;

        private Health _health;
        private Transform _root, _fill;
        private SpriteRenderer _bg, _fg;

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (_white == null)
            {
                var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                tex.SetPixel(0, 0, Color.white); tex.Apply();
                _white = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
            }
            var rootGo = new GameObject("HealthBar");
            _root = rootGo.transform;
            _root.SetParent(transform, false);
            _root.localPosition = new Vector3(_offset.x - _width * 0.5f, _offset.y, 0f);
            _bg = MakeBar("BG", new Color(0.08f, 0.08f, 0.1f, 0.85f), 91, _width + 0.06f, _height + 0.06f, -0.03f);
            _fg = MakeBar("Fill", new Color(0.85f, 0.2f, 0.25f, 1f), 92, _width, _height, 0f);
            _fill = _fg.transform;
        }

        private SpriteRenderer MakeBar(string n, Color c, int order, float w, float h, float x)
        {
            var go = new GameObject(n);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _white; sr.color = c; sr.sortingOrder = order;
            return sr;
        }

        private void OnEnable() { _health.Changed += Refresh; Refresh(_health.Current, _health.Max); }
        private void OnDisable() => _health.Changed -= Refresh;

        private void Refresh(float cur, float max)
        {
            if (_root == null) return;
            var r = max <= 0f ? 0f : Mathf.Clamp01(cur / max);
            _fill.localScale = new Vector3(_width * r, _height, 1f);
            _root.gameObject.SetActive(!(_hideWhenFull && r >= 0.999f) && cur > 0f);
        }
    }
}
