using UnityEngine;
using UnityEngine.InputSystem;

namespace DuneRaiders.Gameplay
{
    /// <summary>Keyboard/mouse and gamepad bindings, defined in code so the prototype needs no asset setup.</summary>
    public class HeroInput : MonoBehaviour
    {
        public Vector2 Move { get; private set; }
        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public bool FireHeld { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool RollPressed { get; private set; }
        public bool MeleePressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool LaneUpPressed { get; private set; }   // hop to the background lane
        public bool LaneDownPressed { get; private set; } // hop to the foreground lane

        InputAction _move, _aimStick, _fire, _jump, _roll, _melee, _reload, _laneUp, _laneDown;
        Camera _cam;

        void Awake()
        {
            _cam = Camera.main;
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");
            _aimStick = new InputAction("AimStick", InputActionType.Value, "<Gamepad>/rightStick");
            _fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton"); _fire.AddBinding("<Gamepad>/rightTrigger");
            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space"); _jump.AddBinding("<Gamepad>/buttonSouth");
            _roll = new InputAction("Roll", InputActionType.Button, "<Keyboard>/leftShift"); _roll.AddBinding("<Gamepad>/buttonEast");
            _melee = new InputAction("Melee", InputActionType.Button, "<Keyboard>/f"); _melee.AddBinding("<Mouse>/rightButton"); _melee.AddBinding("<Gamepad>/rightShoulder");
            _reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r"); _reload.AddBinding("<Gamepad>/buttonWest");
            _laneUp = new InputAction("LaneUp", InputActionType.Button, "<Keyboard>/w"); _laneUp.AddBinding("<Gamepad>/dpad/up");
            _laneDown = new InputAction("LaneDown", InputActionType.Button, "<Keyboard>/s"); _laneDown.AddBinding("<Gamepad>/dpad/down");
        }

        void OnEnable() { foreach (var a in All()) a.Enable(); }
        void OnDisable() { foreach (var a in All()) a.Disable(); }
        InputAction[] All() => new[] { _move, _aimStick, _fire, _jump, _roll, _melee, _reload, _laneUp, _laneDown };

        void Update()
        {
            Move = _move.ReadValue<Vector2>();
            FireHeld = _fire.IsPressed();
            JumpHeld = _jump.IsPressed();
            JumpPressed = _jump.WasPressedThisFrame();
            RollPressed = _roll.WasPressedThisFrame();
            MeleePressed = _melee.WasPressedThisFrame();
            ReloadPressed = _reload.WasPressedThisFrame();
            LaneUpPressed = _laneUp.WasPressedThisFrame();
            LaneDownPressed = _laneDown.WasPressedThisFrame();

            var stick = _aimStick.ReadValue<Vector2>();
            if (stick.sqrMagnitude > 0.2f) AimDirection = stick.normalized;
            else if (Mouse.current != null && _cam != null)
            {
                Vector3 m = Mouse.current.position.ReadValue();
                m.z = Mathf.Abs(_cam.transform.position.z - transform.position.z); // perspective camera over sprite planes
                Vector2 world = _cam.ScreenToWorldPoint(m);
                var dir = world - (Vector2)transform.position;
                if (dir.sqrMagnitude > 0.01f) AimDirection = dir.normalized;
            }
            else if (Mathf.Abs(Move.x) > 0.1f) AimDirection = new Vector2(Mathf.Sign(Move.x), 0f);
        }
    }
}
