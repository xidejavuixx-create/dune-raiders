using DuneRaiders.Combat;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>
    /// Perspective camera for 2.5D: sprite planes at real Z distances give parallax for free,
    /// so the rig only follows the hero (look-ahead, vertical dead zone, level bounds) and adds trauma shake.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig25D : MonoBehaviour
    {
        public HeroMotor2D target;
        public float distance = 14f;
        public float heightOffset = 2f;
        public float fieldOfView = 35f;
        public Vector2 levelBoundsX = new Vector2(-1000f, 1000f);
        public CameraFollow follow = new CameraFollow();
        public ScreenShake shake = new ScreenShake();

        static CameraRig25D _main;
        /// <summary>Add screen shake from anywhere (hits, explosions, boss intros). 0.2 small hit, 0.5 heavy, 1.0 boss roar.</summary>
        public static void Shake(float trauma) { if (_main != null) _main.shake.Add(trauma); }

        void Awake()
        {
            _main = this;
            var cam = GetComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = fieldOfView;
        }

        void Start()
        {
            if (target == null) target = FindFirstObjectByType<HeroMotor2D>();
            follow.MinX = levelBoundsX.x; follow.MaxX = levelBoundsX.y;
            if (target != null) follow.Snap(target.transform.position.x, target.transform.position.y);
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.deltaTime;
            var p = target.transform.position;
            follow.Tick(dt, p.x, p.y, target.Facing, target.IsGrounded);
            shake.Tick(dt);
            float t = Time.time * 25f;
            var (sx, sy, roll) = shake.Offset(Mathf.PerlinNoise(t, 0f) * 2f - 1f, Mathf.PerlinNoise(0f, t) * 2f - 1f, Mathf.PerlinNoise(t, t) * 2f - 1f);
            transform.position = new Vector3(follow.X + sx, follow.Y + heightOffset + sy, -distance); // fixed depth: lanes slide in Z, the camera does not
            transform.rotation = Quaternion.Euler(0f, 0f, roll);
        }
    }
}
