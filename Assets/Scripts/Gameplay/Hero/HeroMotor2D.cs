using DuneRaiders.Combat;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>Run, jump, double-jump, shemagh glide and Dune Roll (with i-frames) on a single 2D gameplay plane.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(HeroInput))]
    public class HeroMotor2D : MonoBehaviour, IDamageInterceptor
    {
        [Header("Ground movement")]
        public float moveSpeed = 6.5f;
        public float acceleration = 60f;
        public float jumpVelocity = 13f;
        public float airJumpVelocity = 11f;
        [Header("Glide")]
        public float glideFallSpeed = 1.8f;
        public float glideSeconds = 1.2f;
        [Header("Dune Roll")]
        public float rollSpeed = 11f;
        public float rollSeconds = 0.45f;
        public float rollInvulnerableSeconds = 0.3f;
        public float rollCooldown = 4f;
        [Header("Ground check")]
        public Transform groundCheck;
        public float groundCheckRadius = 0.15f;
        public LayerMask groundMask;

        public bool IsGrounded { get; private set; }
        public int Facing { get; private set; } = 1;
        public DodgeRoll Roll { get; private set; }
        public AirMovement Air { get; private set; }

        /// <summary>Raised when a roll starts; used for the sand-cloud blind effect and animation.</summary>
        public event System.Action RollStarted;

        Rigidbody2D _rb;
        HeroInput _in;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
            _in = GetComponent<HeroInput>();
            Roll = new DodgeRoll(rollSeconds, rollInvulnerableSeconds, rollCooldown);
            Air = new AirMovement(1, glideSeconds);
        }

        public void Configure(float speed, float rollCd, float iframes, float glide)
        {
            moveSpeed = speed;
            Roll = new DodgeRoll(rollSeconds, iframes, rollCd);
            Air = new AirMovement(1, glide);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Roll.Tick(dt);

            if (_in.RollPressed && Roll.TryStart())
            {
                int dir = Mathf.Abs(_in.Move.x) > 0.1f ? (int)Mathf.Sign(_in.Move.x) : Facing;
                Facing = dir;
                RollStarted?.Invoke();
            }

            if (_in.JumpPressed && !Roll.IsRolling)
            {
                if (IsGrounded) SetVy(jumpVelocity);
                else if (Air.TryAirJump()) SetVy(airJumpVelocity);
            }
        }

        void FixedUpdate()
        {
            bool wasGrounded = IsGrounded;
            IsGrounded = groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundMask);
            if (IsGrounded && !wasGrounded) Air.Land();

            var v = _rb.linearVelocity;
            if (Roll.IsRolling)
            {
                v.x = Facing * rollSpeed;
            }
            else
            {
                float target = _in.Move.x * moveSpeed;
                v.x = Mathf.MoveTowards(v.x, target, acceleration * Time.fixedDeltaTime);
                if (Mathf.Abs(_in.Move.x) > 0.1f) Facing = (int)Mathf.Sign(_in.Move.x);
            }

            Air.TickGlide(Time.fixedDeltaTime, _in.JumpHeld, !IsGrounded && v.y < 0f);
            if (Air.IsGliding) v.y = Mathf.Max(v.y, -glideFallSpeed);
            _rb.linearVelocity = v;
        }

        void SetVy(float vy) { var v = _rb.linearVelocity; v.y = vy; _rb.linearVelocity = v; }

        public bool Intercept(ref DamageInfo info) => Roll.IsInvulnerable;

        void OnDrawGizmosSelected()
        {
            if (groundCheck == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
