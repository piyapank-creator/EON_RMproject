using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EON.Player;

namespace EON.Combat
{
    /// <summary>
    /// HUD ผู้เล่น (WBS 2.2.5): แถบ HP + ตัวเลข, แถบคูลดาวน์ Dash, ท่าคอมโบ, ข้อความตายพร้อมกด R เกิดใหม่
    /// สร้าง UI ด้วยโค้ดทั้งหมด (ไม่ต้องมี prefab) เพื่อให้ทีมเปลี่ยนเป็น UI จริงของ Phase 4 ได้ง่าย
    /// </summary>
    public class PlayerHud : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private Health _health;

        private RectTransform _hpFill, _hpGhost, _dashFill;
        private Text _hpText, _comboText;
        private GameObject _deathPanel;
        private float _ghostRatio = 1f;
        private Font _font;

        private void Awake()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerController>();
            if (_health == null && _player != null) _health = _player.GetComponent<Health>();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        private void OnEnable()
        {
            if (_health != null) _health.Changed += OnHealthChanged;
            if (_player != null) { _player.Died += OnDied; _player.Revived += OnRevived; }
        }

        private void OnDisable()
        {
            if (_health != null) _health.Changed -= OnHealthChanged;
            if (_player != null) { _player.Died -= OnDied; _player.Revived -= OnRevived; }
        }

        private void Start()
        {
            if (_health != null) OnHealthChanged(_health.Current, _health.Max);
        }

        private void Update()
        {
            if (_health != null)
            {
                var r = _health.Ratio;
                _ghostRatio = Mathf.MoveTowards(_ghostRatio, r, Time.unscaledDeltaTime * 0.6f);   // แถบสีขาวไล่ตามหลัง
                SetFill(_hpGhost, _ghostRatio);
            }
            if (_player != null)
            {
                var dash = _player.Dash;
                var ready = dash.IsReady;
                var total = Mathf.Max(0.01f, _player.GetComponent<PlayerStats>().Movement.DashCooldown);
                SetFill(_dashFill, ready ? 1f : 1f - Mathf.Clamp01(dash.CooldownRemaining / total));
                _comboText.text = _player.IsAttacking ? $"COMBO {_player.ComboStep + 1}/3" : string.Empty;
            }
            if (_deathPanel.activeSelf && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                _player.Revive();
        }

        private void OnHealthChanged(float cur, float max)
        {
            SetFill(_hpFill, max <= 0f ? 0f : cur / max);
            _hpText.text = $"HP {Mathf.CeilToInt(cur)} / {Mathf.CeilToInt(max)}";
        }

        private void OnDied() => _deathPanel.SetActive(true);
        private void OnRevived() { _deathPanel.SetActive(false); _ghostRatio = 1f; }

        private static void SetFill(RectTransform rt, float ratio)
        {
            if (rt == null) return;
            ratio = Mathf.Clamp01(ratio);
            rt.gameObject.SetActive(ratio > 0.002f);
            rt.anchorMax = new Vector2(ratio, 1f);
        }

        // ---------- UI building ----------
        private void Build()
        {
            var canvasGo = new GameObject("HudCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // กรอบ HP (มุมซ้ายบน)
            var frame = Panel("HpFrame", canvasGo.transform, new Color(0.05f, 0.05f, 0.08f, 0.85f));
            Anchor(frame, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -40), new Vector2(520, 44));
            _hpGhost = Fill("Ghost", frame, new Color(1f, 1f, 1f, 0.55f));
            _hpFill = Fill("Fill", frame, new Color(0.82f, 0.18f, 0.22f, 1f));
            _hpText = Label("HpText", frame, 24, TextAnchor.MiddleCenter);
            Stretch(_hpText.rectTransform, 0, 0, 0, 0);

            // คูลดาวน์ Dash
            var dashFrame = Panel("DashFrame", canvasGo.transform, new Color(0.05f, 0.05f, 0.08f, 0.85f));
            Anchor(dashFrame, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -94), new Vector2(260, 14));
            _dashFill = Fill("DashFill", dashFrame, new Color(0.35f, 0.75f, 1f, 1f));

            _comboText = Label("Combo", canvasGo.transform, 28, TextAnchor.UpperLeft);
            Anchor(_comboText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -118), new Vector2(300, 40));

            // หน้าจอตาย
            _deathPanel = new GameObject("DeathPanel", typeof(RectTransform), typeof(Image)).gameObject;
            _deathPanel.transform.SetParent(canvasGo.transform, false);
            var dimg = _deathPanel.GetComponent<Image>(); dimg.color = new Color(0f, 0f, 0f, 0.65f);
            Stretch(_deathPanel.GetComponent<RectTransform>(), 0, 0, 0, 0);
            var title = Label("Title", _deathPanel.transform, 96, TextAnchor.MiddleCenter);
            title.text = "YOU DIED"; title.color = new Color(0.85f, 0.2f, 0.22f);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(900, 140));
            var hint = Label("Hint", _deathPanel.transform, 36, TextAnchor.MiddleCenter);
            hint.text = "Press R to revive";
            Anchor(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(900, 60));
            _deathPanel.SetActive(false);
        }

        private static RectTransform Panel(string n, Transform parent, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = c;
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform Fill(string n, RectTransform parent, Color c)
        {
            var rt = Panel(n, parent, c);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3, 3); rt.offsetMax = new Vector2(-3, -3);
            return rt;
        }

        private Text Label(string n, Transform parent, int size, TextAnchor anchor)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font; t.fontSize = size; t.alignment = anchor; t.color = Color.white;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min; rt.anchorMax = max;
            rt.pivot = new Vector2(min.x == 0 ? 0 : 0.5f, min.y == 1 ? 1 : 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, float l, float b, float r, float t)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        }
    }
}
