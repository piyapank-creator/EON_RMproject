using Unity.Cinemachine;
using UnityEngine;
using EON.Player;

namespace EON.Core
{
    /// <summary>
    /// Camera shake ผ่าน Cinemachine Impulse (WBS 2.1.4)
    /// เรียกจากที่ไหนก็ได้: CameraShake.Shake(0.5f)
    /// </summary>
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public class CameraShake : MonoBehaviour
    {
        private static CameraShake _instance;

        [SerializeField] private PlayerController _shakeOnPlayerHurt;
        [SerializeField, Min(0f)] private float _hurtShakeForce = 0.6f;

        private CinemachineImpulseSource _source;

        private void Awake()
        {
            _instance = this;
            _source = GetComponent<CinemachineImpulseSource>();
        }

        private void OnEnable()
        {
            if (_shakeOnPlayerHurt != null) _shakeOnPlayerHurt.Hurt += OnPlayerHurt;
        }

        private void OnDisable()
        {
            if (_shakeOnPlayerHurt != null) _shakeOnPlayerHurt.Hurt -= OnPlayerHurt;
            if (_instance == this) _instance = null;
        }

        private void OnPlayerHurt(Vector2 _) => Shake(_hurtShakeForce);

        public static void Shake(float force = 1f)
        {
            if (_instance != null) _instance._source.GenerateImpulseWithForce(force);
        }
    }
}
