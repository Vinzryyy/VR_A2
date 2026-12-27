using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pharaoh.Game
{
    /// <summary>First-person movement with keyboard and mouse or a gamepad.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class Explorer : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform lantern;
        [SerializeField] private float walkSpeed = 2.7f;
        [SerializeField] private float runSpeed = 4.6f;
        [SerializeField] private float stride = 1.9f;

        private const float EyeHeight = 1.62f, StickDegrees = 150f, KeyDegrees = 110f;

        /// <summary>Degrees for each step of the mouse. A browser counts larger steps, so it needs more for the same hand movement.</summary>
        private static float MouseDegrees => Platform.IsBrowser ? .21f : .14f;

        private CharacterController _body;
        private InputAction _move, _look, _stick, _keys, _run;
        private Vector3 _velocity;
        private float _pitch, _walked, _fall;

        public event Action Stepped;

        public bool Frozen { get; set; } = true;
        public float Sensitivity { get; set; } = 1f;
        public Transform Head => head;

        /// <summary>When set, replaces the keyboard. Used by the automatic player.</summary>
        public Vector3? Autopilot { get; set; }

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _move = new InputAction(binding: "<Gamepad>/leftStick");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow");
            _keys = new InputAction();
            _keys.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            _look = new InputAction(binding: "<Mouse>/delta");
            _stick = new InputAction(binding: "<Gamepad>/rightStick");
            _run = new InputAction(binding: "<Keyboard>/shift");
            _run.AddBinding("<Gamepad>/leftStickPress");
        }

        private void OnEnable() => Array.ForEach(new[] { _move, _look, _stick, _keys, _run }, a => a.Enable());
        private void OnDisable() => Array.ForEach(new[] { _move, _look, _stick, _keys, _run }, a => a.Disable());

        public void LookAt(Vector3 point)
        {
            Vector3 to = Quaternion.LookRotation(point - head.position).eulerAngles;
            transform.rotation = Quaternion.Euler(0f, to.y, 0f);
            _pitch = Mathf.DeltaAngle(0f, to.x);
        }

        public void Teleport(Vector3 position)
        {
            _body.enabled = false;
            transform.position = position;
            _body.enabled = true;
            _velocity = Vector3.zero;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;

            Vector3 wish = Vector3.zero;
            if (!Frozen)
            {
                Vector2 turn = _look.ReadValue<Vector2>() * MouseDegrees + _stick.ReadValue<Vector2>() * (StickDegrees * Time.deltaTime);
                turn.x += _keys.ReadValue<float>() * KeyDegrees * Time.deltaTime;
                transform.Rotate(0f, turn.x * Sensitivity, 0f);
                _pitch = Mathf.Clamp(_pitch - turn.y * Sensitivity, -80f, 80f);
                Vector2 input = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
                Vector3 direction = Autopilot ?? transform.right * input.x + transform.forward * input.y;
                wish = direction * (_run.IsPressed() || Autopilot.HasValue ? runSpeed : walkSpeed);
            }

            _velocity = Vector3.Lerp(_velocity, wish, 1f - Mathf.Exp(-11f * Time.deltaTime));
            _fall = _body.isGrounded ? -1f : _fall - 9.8f * Time.deltaTime;
            _body.Move((_velocity + Vector3.up * _fall) * Time.deltaTime);
            Walk(new Vector2(_body.velocity.x, _body.velocity.z).magnitude);
        }

        private void Walk(float speed)
        {
            float before = _walked;
            _walked += speed * Time.deltaTime / stride;
            if (Mathf.Floor(before) < Mathf.Floor(_walked)) Stepped?.Invoke();

            float strength = Mathf.Clamp01(speed / runSpeed), phase = _walked * Mathf.PI;
            head.SetLocalPositionAndRotation(
                new Vector3(Mathf.Sin(phase) * .022f * strength, EyeHeight - Mathf.Abs(Mathf.Sin(phase)) * .035f * strength, 0f),
                Quaternion.Euler(_pitch, 0f, Mathf.Sin(phase) * -.25f * strength));
            // The lantern lags behind the view a little, which makes shadows swing.
            lantern.rotation = Quaternion.Slerp(lantern.rotation, head.rotation, 1f - Mathf.Exp(-9f * Time.deltaTime));
        }
    }
}
