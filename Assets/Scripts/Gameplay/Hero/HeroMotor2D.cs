using DuneRaiders.Combat;
using UnityEngine;

namespace DuneRaiders.Gameplay
{
    /// <summary>
    /// 2.5D hero controller. Physics runs on a single 2D plane (Rigidbody2D); depth comes from lanes the hero hops between.
    /// Run, jump with coyote time and buffering, double-jump, shemagh glide, Dune Roll with i-frames, and lane hops.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(HeroInput))]
    public class HeroMotor2D : MonoBehaviour, IDamageInterceptor
    {
        [Header("Ground movement")]
        public float moveSpeed = 6.5f;
        public float acceleration = 60f;
        public float airAcceleration = 35f;
        public float jumpVelocity = 13f;
        public float airJumpVelocity = 11f;
        [Tooltip("Releasing jump early cuts upward speed by this factor (variable jump height)")]
        public float jumpCutMultiplier = 0.5f;
        public float coyoteSeconds = 0.1f;
        public float jumpBufferSeconds = 0.12f;
        [Header("Glide")]
        public float glideFallSpeed = 1.8f;
        public float glideSeconds = 1.2f;
        [Header("Dune Roll")]
        public float rollSpeed = 11f;
        public float rollSeconds = 0.45f;
        public float rollInvulnerableSeconds = 0.3f;
        public float rollCooldown = 4f;
        [Header("Depth lanes")]
        public float laneHopSeconds = 0.25f;
        public float laneHopHeight = 0.6f;
        [Header("Ground check")]
        public Transform groundCheck;
        public float groundCheckRadius = 0.15f;
        [Tooltip("Used when the scene has no DepthLanes")]
        public LayerMask groundMask;
        [Header("Visuals")]
        [Tooltip("Child holding the Spine skeleton or sprites; receives hop arc and lane scale")]
        public Transform visualRoot;

        public bool IsGrounded { get; private set; }
        public int Facing { get; private set; } = 1;
        public DodgeRoll Roll { get; private set; }
        public AirMovement Air { get; private set; }
        public JumpAssist Jump { get; private set; }
        public LaneState Lanes { get; private set; }

        public event System.Action RollStarted;
        public event System.Action Jumped;
        public event System.Action Landed;
        public event System.Action<int> LaneChanged;

        Rigidbody2D _rb;
        HeroInput _in;
        DepthLanes _depth;
        int _lastLane;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.freezeRotation = true;
            _in = GetComponent<HeroInput>();
            Roll = new DodgeRoll(rollSeconds, rollInvulnerableSeconds, rollCooldown);
            Air = new AirMovement(1, glideSeconds);
            Jump = new JumpAssist(coyoteSeconds, jumpBufferSeconds);
        }

        void Start()
        {
            _depth = DepthLanes.Instance;
            int count = _depth != null ? _depth.Count : 1;
            int start = _depth != null ? _depth.startLane : 0;
            Lanes = new LaneState(count, start, laneHopSeconds);
            _lastLane = start;
            ApplyLane(start);
        }

        public void Configure(float speed, float rollCd, float iframes, float glide)
        {
            moveSpeed = speed;
            Roll = new DodgeRoll(rollSeconds, iframes, rollCd);
            Air = new AirMovement(1, glide);
        }

        LayerMask CurrentGround => _depth != null ? _depth.Get(Lanes.Target).ground : groundMask;

        void Update()
        {
            float dt = Time.deltaTime;
            Roll.Tick(dt);
            Lanes?.Tick(dt);
            Jump.Tick(dt, IsGrounded, _in.JumpPressed);

            if (_in.RollPressed && !Lanes.IsHopping && Roll.TryStart())
            {
                int dir = Mathf.Abs(_in.Move.x) > 0.1f ? (int)Mathf.Sign(_in.Move.x) : Facing;
                Facing = dir;
                RollStarted?.Invoke();
            }

            // Lane hops: grounded only, and only into a lane that has ground under us.
            if (!Roll.IsRolling && (_in.LaneUpPressed || _in.LaneDownPressed))
            {
                int dir = _in.LaneUpPressed ? +1 : -1;
                Lanes.TryHop(dir, IsGrounded, lane => _depth == null || _depth.HasGroundAt(lane, _rb.position));
            }

            if (!Roll.IsRolling && !Lanes.IsHopping)
            {
                if (Jump.TryConsumeGroundJump()) { SetVy(jumpVelocity); Jumped?.Invoke(); }
                else if (_in.JumpPressed && !IsGrounded && Air.TryAirJump()) { SetVy(airJumpVelocity); Jump.ClearBuffer(); Jumped?.Invoke(); }
            }

            // Variable jump height
            if (!_in.JumpHeld && _rb.linearVelocity.y > 0f && !Air.IsGliding)
            {
                var v = _rb.linearVelocity; v.y *= Mathf.Pow(jumpCutMultiplier, dt * 10f); _rb.linearVelocity = v;
            }

            if (Lanes.Current != _lastLane) { _lastLane = Lanes.Current; ApplyLane(_lastLane); LaneChanged?.Invoke(_lastLane); }
            UpdateVisualDepth();
        }

        void FixedUpdate()
        {
            bool wasGrounded = IsGrounded;
            IsGrounded = groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, CurrentGround);
            if (IsGrounded && !wasGrounded) { Air.Land(); Landed?.Invoke(); }

            var v = _rb.linearVelocity;
            if (Roll.IsRolling) v.x = Facing * rollSpeed;
            else
            {
                float target = _in.Move.x * moveSpeed;
                float accel = IsGrounded ? acceleration : airAcceleration;
                v.x = Mathf.MoveTowards(v.x, target, accel * Time.fixedDeltaTime);
                if (Mathf.Abs(_in.Move.x) > 0.1f) Facing = (int)Mathf.Sign(_in.Move.x);
            }

            Air.TickGlide(Time.fixedDeltaTime, _in.JumpHeld, !IsGrounded && v.y < 0f);
            if (Air.IsGliding) v.y = Mathf.Max(v.y, -glideFallSpeed);
            _rb.linearVelocity = v;
        }

        void ApplyLane(int lane)
        {
            if (_depth == null) return;
            var l = _depth.Get(lane);
            gameObject.layer = l.heroLayer;
            var p = transform.position; p.z = l.z; transform.position = p;
        }

        void UpdateVisualDepth()
        {
            if (_depth == null || visualRoot == null) return;
            // Physics stays on the hero's plane; the visual slides in Z and arcs up during a hop.
            float lane = Lanes.VisualLane;
            int a = Mathf.FloorToInt(lane), b = Mathf.Min(a + 1, _depth.Count - 1);
            float t = lane - a;
            var la = _depth.Get(a); var lb = _depth.Get(b);
            float z = Mathf.Lerp(la.z, lb.z, t) - transform.position.z;
            float scale = Mathf.Lerp(la.characterScale, lb.characterScale, t);
            visualRoot.localPosition = new Vector3(0f, Lanes.HopArc * laneHopHeight, z);
            visualRoot.localScale = new Vector3(Facing * scale, scale, 1f);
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
