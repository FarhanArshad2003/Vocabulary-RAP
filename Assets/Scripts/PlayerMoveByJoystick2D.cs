using UnityEngine;

namespace DuoProject
{
    /// <summary>
    /// Moves this player in 3D (XZ plane) using joystick axis.
    /// Supports any joystick exposing Direction / Horizontal / Vertical.
    /// </summary>
    public sealed class PlayerMoveByJoystick2D : MonoBehaviour
    {
        [SerializeField] private GameObject joystickObject;
        [SerializeField] private float moveSpeed = 100f;
        [SerializeField] private float inputDeadZone = 0.2f;
        [SerializeField] private bool useUnscaledTime = false;

        private JoystickAxisAdapter _axis;
        private float _retryTimer;
        private Vector2 _lastInput;

        public Vector2 LastInput => _lastInput;
        public bool IsMoving => _lastInput.sqrMagnitude >= 0.0001f;

        public void Setup(GameObject joystick, float speed)
        {
            joystickObject = joystick;
            moveSpeed = speed;
            _axis = joystickObject != null ? JoystickAxisAdapter.TryCreateFrom(joystickObject) : null;
        }

        private void OnEnable()
        {
            if (_axis == null && joystickObject != null)
                _axis = JoystickAxisAdapter.TryCreateFrom(joystickObject);
        }

        private void Update()
        {
            if (joystickObject == null || !joystickObject.activeInHierarchy)
            {
                _lastInput = Vector2.zero;
                return;
            }

            if (_axis == null && joystickObject != null)
            {
                _retryTimer -= Time.unscaledDeltaTime;
                if (_retryTimer <= 0f)
                {
                    _retryTimer = 0.5f;
                    _axis = JoystickAxisAdapter.TryCreateFrom(joystickObject);
                }
            }

            if (_axis == null) return;

            var dir = _axis.Read();
            if (dir.sqrMagnitude < inputDeadZone * inputDeadZone)
            {
                _lastInput = Vector2.zero;
                return;
            }

            _lastInput = dir;

            var dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            // 3D ground movement: joystick X -> world/local X, joystick Y -> world/local Z.
            var delta = new Vector3(dir.x, 0f, dir.y) * moveSpeed * dt;
            transform.position += delta;
        }
    }
}

