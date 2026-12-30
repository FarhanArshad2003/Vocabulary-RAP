using UnityEngine;

namespace DuoProject
{
    /// <summary>
    /// Plays directional animation states from joystick movement.
    /// Works with animator controllers that use state names (no parameters required).
    /// </summary>
    public sealed class JoystickAnimationByDirection : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerMoveByJoystick2D movementSource;

        [Header("State names")]
        [SerializeField] private string idleState = "Idle";
        [SerializeField] private string leftState = "Walk_Left";
        [SerializeField] private string rightState = "Walk_Right";
        [SerializeField] private string upState = "Move_Up";
        [SerializeField] private string downState = "Walk_Down";
        [SerializeField] private string upLeftState = "";
        [SerializeField] private string upRightState = "";
        [SerializeField] private string downLeftState = "";
        [SerializeField] private string downRightState = "";

        [Header("Tuning")]
        [SerializeField] private float deadZone = 0.15f;
        [SerializeField] private float diagonalThreshold = 0.35f;
        [SerializeField] private float crossFadeTime = 0.08f;
        [SerializeField] private float inputSmoothSpeed = 14f;
        [SerializeField] private float idleEnterDelay = 0.12f;
        [SerializeField] private bool forceStateWhileMoving = true;

        private string _currentState;
        private Vector2 _smoothedInput;
        private float _idleTimer;
        private float _forceTimer;

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (movementSource == null) movementSource = GetComponent<PlayerMoveByJoystick2D>();
        }

        private void Update()
        {
            if (animator == null || movementSource == null) return;

            var input = movementSource.LastInput;
            if (!movementSource.enabled)
                input = Vector2.zero;
           
            // Smooth noisy joystick input so state changes are less jittery.
            var t = 1f - Mathf.Exp(-inputSmoothSpeed * Time.unscaledDeltaTime);
            _smoothedInput = Vector2.Lerp(_smoothedInput, input, t);

            var nextState = ResolveState(_smoothedInput);
            if (string.IsNullOrEmpty(nextState)) return;

            if (nextState != _currentState)
            {
                animator.CrossFade(nextState, crossFadeTime, 0);
                _currentState = nextState;
                _forceTimer = 0f;
                return;
            }

            // Some controllers have exit-time transitions that can pull state to Idle.
            // Re-assert desired movement state while input is active.
            if (forceStateWhileMoving && nextState != idleState)
            {
                _forceTimer += Time.unscaledDeltaTime;
                if (_forceTimer >= 0.15f)
                {
                    _forceTimer = 0f;
                    var info = animator.GetCurrentAnimatorStateInfo(0);
                    if (!info.IsName(nextState))
                        animator.Play(nextState, 0, 0f);
                }
            }
        }

        private string ResolveState(Vector2 input)
        {
            if (input.sqrMagnitude < deadZone * deadZone)
            {
                _idleTimer += Time.unscaledDeltaTime;
                // Keep previous motion state briefly to avoid instant flicker to idle.
                if (_idleTimer < idleEnterDelay && !string.IsNullOrEmpty(_currentState) && _currentState != idleState)
                    return _currentState;

                return idleState;
            }

            _idleTimer = 0f;

            var absX = Mathf.Abs(input.x);
            var absY = Mathf.Abs(input.y);

            // Diagonal zone: use diagonal clips if provided.
            if (absX >= diagonalThreshold && absY >= diagonalThreshold)
            {
                if (input.x < 0f && input.y > 0f && !string.IsNullOrEmpty(upLeftState)) return upLeftState;
                if (input.x > 0f && input.y > 0f && !string.IsNullOrEmpty(upRightState)) return upRightState;
                if (input.x < 0f && input.y < 0f && !string.IsNullOrEmpty(downLeftState)) return downLeftState;
                if (input.x > 0f && input.y < 0f && !string.IsNullOrEmpty(downRightState)) return downRightState;
            }

            // Fallback: pick dominant axis so there is always one directional animation.
            string candidate = absX >= absY
                ? (input.x >= 0f ? rightState : leftState)
                : (input.y >= 0f ? upState : downState);

            return candidate;
        }
    }
}

