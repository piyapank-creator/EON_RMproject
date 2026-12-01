using System.Collections.Generic;
using UnityEngine;
using EON.Player;

namespace EON.Combat
{
    /// <summary>
    /// ผูกท่าคอมโบ 3 ท่าเข้ากับพื้นที่โดนจริง (WBS 2.2.3): ในช่วง ActiveStart-ActiveEnd ของแต่ละท่า
    /// ตรวจ Hurtbox ในรูปทรง (Arc/Box) ไปทางที่หัน ตีเป้าหมายเดียวกันได้ครั้งเดียวต่อหนึ่งท่า
    /// ดาเมจ = ดาเมจพื้นฐาน (PlayerStats) x ตัวคูณท่า x โอกาสคริติคอล
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerStats))]
    public class PlayerMeleeAttack : MonoBehaviour
    {
        [Tooltip("ท่าที่ 1-3 ของคอมโบ (ลำดับตรงกับ ComboStep 0-2)")]
        [SerializeField] private AttackData[] _steps = new AttackData[3];
        [SerializeField] private bool _debugDraw = true;

        private PlayerController _controller;
        private PlayerStats _stats;
        private readonly HashSet<Hurtbox> _hitThisSwing = new HashSet<Hurtbox>();
        private readonly List<Collider2D> _results = new List<Collider2D>(16);
        private ContactFilter2D _filter;
        private int _serial = -1;

        public AttackData CurrentData => _steps != null && _steps.Length > 0
            ? _steps[Mathf.Clamp(_controller != null ? _controller.ComboStep : 0, 0, _steps.Length - 1)] : null;

        /// <summary>ยิงเมื่อตีโดนเป้าหมาย (เป้าหมาย, ผลลัพธ์)</summary>
        public event System.Action<Hurtbox, HitResult> Hit;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _stats = GetComponent<PlayerStats>();
            _filter = ContactFilter2D.noFilter;      // ไม่กรอง layer; รวม Trigger (Hurtbox เป็น Trigger)
        }

        private void Update()
        {
            if (!_controller.IsAttacking) return;
            if (_controller.AttackSerial != _serial)
            {
                _serial = _controller.AttackSerial;
                _hitThisSwing.Clear();
            }

            var data = CurrentData;
            if (data == null) return;
            var duration = Mathf.Max(0.01f, _controller.AttackDuration);
            var progress = 1f - _controller.AttackTimeRemaining / duration;
            if (progress < data.ActiveStart || progress > data.ActiveEnd) return;

            Scan(data);
        }

        private void Scan(AttackData data)
        {
            var origin = _controller.AimOrigin;
            var dir = _controller.Facing.sqrMagnitude > 0.001f ? _controller.Facing.normalized : Vector2.down;
            _results.Clear();

            if (data.Shape == AttackShape.Box)
            {
                var center = origin + dir * (data.Range * 0.5f);
                var angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                Physics2D.OverlapBox(center, new Vector2(data.Range, data.Width), angle, _filter, _results);
                if (_debugDraw) DrawBox(center, dir, data.Range, data.Width);
            }
            else
            {
                Physics2D.OverlapCircle(origin, data.Range, _filter, _results);
                if (_debugDraw) DrawArc(origin, dir, data.Range, data.ArcDegrees);
            }

            foreach (var col in _results)
            {
                var hb = col.GetComponent<Hurtbox>();
                if (hb == null || hb.Target == null || hb.Team == Team.Player || _hitThisSwing.Contains(hb)) continue;

                if (data.Shape == AttackShape.Arc && data.ArcDegrees < 359f)
                {
                    var closest = col.ClosestPoint(origin);
                    var to = closest - origin;
                    if (to.sqrMagnitude > 0.0025f && Vector2.Angle(dir, to) > data.ArcDegrees * 0.5f) continue;
                }

                _hitThisSwing.Add(hb);
                var away = ((Vector2)col.bounds.center - origin);
                away = away.sqrMagnitude > 0.0001f ? away.normalized : dir;
                var crit = Random.value < data.CritChance;
                var info = new DamageInfo
                {
                    Amount = _stats.AttackDamage * data.DamageMultiplier * (crit ? data.CritMultiplier : 1f),
                    Origin = origin,
                    Knockback = (dir * 0.65f + away * 0.35f).normalized * data.Knockback,
                    SourceTeam = Team.Player,
                    IsCritical = crit,
                    Source = gameObject
                };
                var result = hb.Target.TakeDamage(info);
                if (result == HitResult.Ignored) continue;
                HitStop.Do(data.HitStop);
                if (data.CameraShake > 0f) EON.Core.CameraShake.Shake(data.CameraShake);
                Hit?.Invoke(hb, result);
            }
        }

        private static void DrawArc(Vector2 o, Vector2 dir, float r, float arc)
        {
            const int n = 14;
            var start = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - arc * 0.5f;
            var prev = o + Polar(start, r);
            Debug.DrawLine(o, prev, Color.yellow, 0.05f);
            for (var i = 1; i <= n; i++)
            {
                var p = o + Polar(start + arc * i / n, r);
                Debug.DrawLine(prev, p, Color.yellow, 0.05f);
                prev = p;
            }
            Debug.DrawLine(o, prev, Color.yellow, 0.05f);
        }

        private static void DrawBox(Vector2 c, Vector2 dir, float len, float w)
        {
            var side = new Vector2(-dir.y, dir.x) * (w * 0.5f);
            var fwd = dir * (len * 0.5f);
            Vector2 a = c - fwd + side, b = c + fwd + side, d = c + fwd - side, e = c - fwd - side;
            Debug.DrawLine(a, b, Color.yellow, 0.05f); Debug.DrawLine(b, d, Color.yellow, 0.05f);
            Debug.DrawLine(d, e, Color.yellow, 0.05f); Debug.DrawLine(e, a, Color.yellow, 0.05f);
        }

        private static Vector2 Polar(float deg, float r) =>
            new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * r;
    }
}
