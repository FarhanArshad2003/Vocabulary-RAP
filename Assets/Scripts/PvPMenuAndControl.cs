using UnityEngine;
using UnityEngine.UI;

namespace DuoProject
{
    /// <summary>
    /// Attach to an empty GameObject.
    /// Click Player vs Player button => hides menu panel and enables both joystick controls.
    /// </summary>
    public sealed class PvPMenuAndControl : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Button playerVsPlayerButton;
        [SerializeField] private GameObject mainMenuPanel;

        [Header("Joysticks")]
        [SerializeField] private GameObject player1Joystick;
        [SerializeField] private GameObject player2Joystick;

        [Header("Players")]
        [SerializeField] private GameObject player1;
        [SerializeField] private GameObject player2;

        [Header("Speeds")]
        [SerializeField] private float player1Speed = 5f;
        [SerializeField] private float player2Speed = 5f;

        private PlayerMoveByJoystick2D _p1Mover;
        private PlayerMoveByJoystick2D _p2Mover;

        private void Awake()
        {
            if (playerVsPlayerButton != null)
                playerVsPlayerButton.onClick.AddListener(OnClickPlayerVsPlayer);

            if (player1 != null) _p1Mover = Ensure<PlayerMoveByJoystick2D>(player1);
            if (player2 != null) _p2Mover = Ensure<PlayerMoveByJoystick2D>(player2);

            if (_p1Mover != null)
            {
                _p1Mover.Setup(player1Joystick, player1Speed);
                _p1Mover.enabled = false;
            }

            if (_p2Mover != null)
            {
                _p2Mover.Setup(player2Joystick, player2Speed);
                _p2Mover.enabled = false;
            }
        }

        private void OnClickPlayerVsPlayer()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);

            if (player1Joystick != null) player1Joystick.SetActive(true);
            if (player2Joystick != null) player2Joystick.SetActive(true);

            if (_p1Mover != null) _p1Mover.enabled = true;
            if (_p2Mover != null) _p2Mover.enabled = true;
        }

        private static T Ensure<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}

