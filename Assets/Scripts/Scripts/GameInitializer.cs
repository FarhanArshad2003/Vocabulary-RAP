using Tomino.Model;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Initializes game settings on startup.
    /// Sets default theme and enables touch buttons.
    /// Should run before GameController (set execution order).
    /// </summary>
    public class GameInitializer : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool setDefaultTheme = true;
        [SerializeField] private bool enableTouchButtons = true;
        [SerializeField] private bool forceSettingsOnStart = true;

        private void Awake()
        {
            if (forceSettingsOnStart)
            {
                InitializeSettings();
            }
        }

        private void InitializeSettings()
        {
            if (setDefaultTheme)
            {
                Settings.Theme = Settings.ThemeType.Default;
                Debug.Log("GameInitializer: Default theme set");
            }

            if (enableTouchButtons)
            {
                Settings.ScreenButtonsEnabled = true;
                Debug.Log("GameInitializer: Touch buttons enabled");
            }
        }

        /// <summary>
        /// Can be called manually to re-apply settings.
        /// </summary>
        public void ApplySettings()
        {
            InitializeSettings();
        }
    }
}
