using Tomino.Input;
using Tomino.Model;
using Tomino.View;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;
using TMPro;

namespace Tomino
{
    public class GameController : MonoBehaviour
    {
        public GameConfig gameConfig;
        public AlertView alertView; // Legacy - can be left empty
        public SettingsView settingsView;
        public GameObject screenButtons;
        public GameObject pausePanel;
        public GameObject boardContainer;
        
        [Header("Game Over Panel")]
        [Tooltip("Your custom game over panel with Replay and MainMenu buttons")]
        public GameObject gameOverPanel;
        
        [Header("Line Clear Particle Effects")]
        [Tooltip("Particle system to play when a line is cleared (should be in scene, positioned at camera)")]
        public ParticleSystem lineClearParticleSystem;
        [Tooltip("How long particles play before quiz appears (in seconds)")]
        public float particleLifetime = 1.0f;
        
        [Header("Score Display")]
        [Tooltip("Text component to display the line clear score")]
        public TextMeshProUGUI scoreText;
        [Tooltip("Text component to display the number of lines destroyed")]
        public TextMeshProUGUI linesText;
        [Tooltip("Text component to display the game timer (MM:SS format)")]
        public TextMeshProUGUI timerText;

        private Game _game;
        private UniversalInput _universalInput;
        private Board _board;
        private BoardView _boardView;
        private List<int> _clearedRowIndices = new List<int>(); // Track which rows were cleared
        private int _lineClearScore = 0; // Score for lines cleared (5 points per line)
        private int _linesDestroyed = 0; // Total number of lines destroyed
        private float _gameTimer = 0f; // Timer tracking elapsed game time in seconds
        private bool _isGamePaused = false; // Track if game is paused

        /// <summary>
        /// Gets the current game instance. Used by vocabulary system.
        /// </summary>
        public Game Game => _game;

        internal void Awake()
        {
            Application.targetFrameRate = 60;

            HandlePlayerSettings();
            Settings.changedEvent += HandlePlayerSettings;
            
            // Ensure game over panel is hidden at start
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
        }

        internal void Start()
        {
            _board = new Board(10, 20);

            gameConfig.boardView.SetBoard(_board);
            gameConfig.nextPieceView.SetBoard(_board);
            _boardView = gameConfig.boardView;

            _universalInput = new UniversalInput(new KeyboardInput(), gameConfig.boardView.touchInput);

            _game = new Game(_board, _universalInput);
            _game.FinishedEvent += OnGameFinished;
            
            // AudioManager integration - Game events
            _game.PieceFinishedFallingEvent += OnPieceFinishedFalling;
            _game.PieceRotatedEvent += () => AudioManager.Instance?.PlayRotateSound();
            _game.PieceMovedEvent += () => AudioManager.Instance?.PlayMoveSound();
            _game.LinesClearedEvent += OnLinesCleared;
            
            _game.Start();

            gameConfig.scoreView.game = _game;
            gameConfig.levelView.game = _game;
            
            // Initialize score, lines, and timer to 0
            _lineClearScore = 0;
            _linesDestroyed = 0;
            _gameTimer = 0f;
            _isGamePaused = false;
            UpdateScoreDisplay();
            UpdateLinesDisplay();
            UpdateTimerDisplay();
        }
        
        /// <summary>
        /// Event fired after line-clear particle effects finish.
        /// VocabularyGameController subscribes to this to show quiz.
        /// </summary>
        public event System.Action<int> OnLinesClearedAfterParticles;
        
        /// <summary>
        /// Called when piece finishes falling. Checks which rows are full before they're cleared.
        /// </summary>
        private void OnPieceFinishedFalling()
        {
            AudioManager.Instance?.PlayDropSound();
            
            // Check which rows are full BEFORE they're removed
            _clearedRowIndices.Clear();
            if (_board != null)
            {
                for (int row = 0; row < _board.height; row++)
                {
                    int blockCountInRow = _board.Blocks.Count(block => block.Position.Row == row);
                    if (blockCountInRow == _board.width)
                    {
                        // This row is full and will be cleared
                        _clearedRowIndices.Add(row);
                    }
                }
                // Sort from bottom to top (ascending row index)
                _clearedRowIndices.Sort();
            }
        }
        
        /// <summary>
        /// Called when lines are cleared. Pauses game, plays particles, then triggers quiz.
        /// </summary>
        private void OnLinesCleared(int linesCount)
        {
            if (linesCount <= 0) return;
            
            // Add 5 points per line cleared
            _lineClearScore += linesCount * 5;
            UpdateScoreDisplay();
            
            // Increment lines destroyed counter
            _linesDestroyed += linesCount;
            UpdateLinesDisplay();
            
            // Play line clear sound
            AudioManager.Instance?.PlayLineClearSound();
            
            // IMMEDIATELY pause game and stop input
            _game.Pause();
            _isGamePaused = true;
            
            // Play particle effects and wait for them to finish before showing quiz
            StartCoroutine(PlayLineClearParticlesAndNotify(linesCount));
        }
        
        /// <summary>
        /// Plays particle effects when lines are cleared, then notifies quiz system.
        /// Calculates Y position based on which line was cleared (line 1 = -3, line 10 = 0, line 20 = 3).
        /// </summary>
        private System.Collections.IEnumerator PlayLineClearParticlesAndNotify(int linesCount)
        {
            // If particle system assigned, play it at calculated Y positions
            if (lineClearParticleSystem != null && _board != null)
            {
                Debug.Log($"PlayLineClearParticlesAndNotify: {linesCount} lines cleared - playing particle system");
                
                // Board has 20 rows (0-19), user refers to lines 1-20 (1-indexed)
                // Row index 0 = Line 1 (bottom), Row index 19 = Line 20 (top)
                // Use the tracked cleared row indices to get actual row numbers
                for (int i = 0; i < linesCount && i < _clearedRowIndices.Count; i++)
                {
                    // Get the actual row index that was cleared (0-19)
                    int clearedRowIndex = _clearedRowIndices[i];
                    
                    // Convert row index (0-19) to line number (1-20) for user reference
                    // Row 0 = Line 1, Row 19 = Line 20
                    int clearedLineNumber = clearedRowIndex + 1;
                    
                    // Calculate Y position based on cleared line number
                    // Line 1 → Y = -3, Line 10 → Y = 0, Line 20 → Y = 3
                    // Examples: Line 5 → -1.5, Line 15 → 1.5
                    // Using simple linear interpolation: Y = -3 + (lineNumber - 1) * (6 / 19)
                    // This maps line 1 to -3 and line 20 to 3
                    float yPosition = -3f + (clearedLineNumber - 1) * (6f / 19f);
                    
                    Debug.Log($"PlayLineClearParticlesAndNotify: Row {clearedRowIndex} (Line {clearedLineNumber}) cleared, setting Y position to {yPosition}");
                    
                    // Set particle system position (keep X and Z as they are, only change Y)
                    Vector3 currentPos = lineClearParticleSystem.transform.position;
                    lineClearParticleSystem.transform.position = new Vector3(currentPos.x, yPosition, currentPos.z);
                    
                    // Stop and clear any existing particles, then play fresh
                    lineClearParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    lineClearParticleSystem.Clear();
                    
                    // Play the particle system
                    lineClearParticleSystem.Play();
                    Debug.Log($"PlayLineClearParticlesAndNotify: ParticleSystem.Play() called at Y={yPosition}! isPlaying={lineClearParticleSystem.isPlaying}");
                    
                    // Wait a bit before playing next particle (if multiple lines cleared)
                    if (i < linesCount - 1)
                    {
                        yield return new WaitForSeconds(0.1f); // Small delay between multiple particles
                    }
                }
                
                // Wait for particles to finish
                yield return new WaitForSeconds(particleLifetime);
            }
            else
            {
                Debug.LogWarning("PlayLineClearParticlesAndNotify: lineClearParticleSystem or board is not assigned!");
                // No particles, just wait a moment
                yield return new WaitForSeconds(0.5f);
            }
            
            // Now notify quiz system to show quiz
            OnLinesClearedAfterParticles?.Invoke(linesCount);
        }
        

        public void OnPauseButtonTap()
        {
            _game.Pause();
            _isGamePaused = true;
            //ShowPauseView();
        }

        public void OnMoveLeftButtonTap()
        {
            _game.SetNextAction(PlayerAction.MoveLeft);
            AudioManager.Instance?.PlayMoveSound(); // Immediate feedback for button press
        }

        public void OnMoveRightButtonTap()
        {
            _game.SetNextAction(PlayerAction.MoveRight);
            AudioManager.Instance?.PlayMoveSound(); // Immediate feedback for button press
        }

        public void OnMoveDownButtonTap()
        {
            _game.SetNextAction(PlayerAction.MoveDown);
            // Note: Move down doesn't play sound as it's continuous movement
        }

        public void OnRotateButtonTap()
        {
            _game.SetNextAction(PlayerAction.Rotate);
            AudioManager.Instance?.PlayRotateSound(); // Immediate feedback for button press
        }

        private void OnGameFinished()
        {
            // Pause timer when game finishes
            _isGamePaused = true;
            
            // Show custom game over panel (with Replay and MainMenu buttons)
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(true);
                AudioManager.Instance?.PlayPanelOpen();
            }
            else
            {
                // Fallback to legacy AlertView if custom panel not assigned
                Debug.LogWarning("GameOverPanel not assigned! Using legacy AlertView.");
                alertView.SetTitle(TextID.GameFinished);
                alertView.AddButton(TextID.PlayAgain, () => {
                    _game.Start();
                    AudioManager.Instance?.PlayButtonClick();
                }, () => {
                    AudioManager.Instance?.PlayButtonClick();
                });
                AudioManager.Instance?.PlayPanelOpen();
                alertView.Show();
            }
        }
        
        /// <summary>
        /// Called when Replay button is clicked on game over panel.
        /// Restarts the game.
        /// </summary>
        public void OnReplayButtonClicked()
        {
            Debug.Log("OnReplayButtonClicked called!");
            
            AudioManager.Instance?.PlayButtonClick();
            AudioManager.Instance?.PlayPanelClose();
            
            // Hide panel and restart game
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
            
            _game.Start();
            
            // Reset score, lines, and timer to 0 when replaying
            _lineClearScore = 0;
            _linesDestroyed = 0;
            _gameTimer = 0f;
            _isGamePaused = false;
            UpdateScoreDisplay();
            UpdateLinesDisplay();
            UpdateTimerDisplay();
        }
        
        /// <summary>
        /// Called when Main Menu button is clicked on game over panel.
        /// Loads the main menu scene.
        /// </summary>
        public void OnMainMenuButtonClicked()
        {
            Debug.Log("OnMainMenuButtonClicked called!");
            
            AudioManager.Instance?.PlayButtonClick();
            AudioManager.Instance?.PlayPanelClose();
            
            // Hide panel and load main menu
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }
            
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        internal void Update()
        {
            _game.Update(Time.deltaTime);
            
            // Update game timer (only when game is not paused)
            if (!_isGamePaused)
            {
                _gameTimer += Time.deltaTime;
                UpdateTimerDisplay();
            }
        }
        
        /// <summary>
        /// Resumes the game and unpauses the timer.
        /// Called by VocabularyGameController when quiz is finished.
        /// </summary>
        public void ResumeGame()
        {
            _game.Resume();
            _isGamePaused = false;
        }

        private void ShowPauseView()
        {
            AudioManager.Instance?.PlayPanelOpen();
            alertView.SetTitle(TextID.GamePaused);
            alertView.AddButton(TextID.Resume, _game.Resume, () => AudioManager.Instance?.PlayButtonClick());
            alertView.AddButton(TextID.NewGame, _game.Start, () => AudioManager.Instance?.PlayButtonClick());
            alertView.AddButton(TextID.Settings, ShowSettingsView, () => AudioManager.Instance?.PlayButtonClick());
            alertView.Show();
        }

        /// <summary>
        /// Shows the settings view. Can be called from UI button onClick.
        /// </summary>
        public void ShowSettingsView()
        {
            AudioManager.Instance?.PlayButtonClick();
            settingsView.Show(ShowPauseView);
        }

        private void HandlePlayerSettings()
        {
            // Check if GameObjects still exist (they might be destroyed when returning to main menu)
            if (screenButtons != null)
            {
                screenButtons.SetActive(Settings.ScreenButtonsEnabled);
            }
            
            if (gameConfig != null && gameConfig.boardView != null && gameConfig.boardView.touchInput != null)
            {
                gameConfig.boardView.touchInput.Enabled = !Settings.ScreenButtonsEnabled;
            }
            
            // AudioManager music control
            if (Settings.MusicEnabled)
            {
                if (AudioManager.Instance != null && AudioManager.Instance.backgroundMusicClip != null)
                {
                    AudioManager.Instance.PlayMusic(AudioManager.Instance.backgroundMusicClip, true);
                }
            }
            else
            {
                AudioManager.Instance?.StopMusic();
            }
        }
        
        private void OnDestroy()
        {
            // Unsubscribe from settings changed event to prevent accessing destroyed objects
            Settings.changedEvent -= HandlePlayerSettings;
        }
        public void PauseGameplay()
        {
            OnPauseButtonTap();
            pausePanel.SetActive(true);
            boardContainer.SetActive(false);
        }
        
        /// <summary>
        /// Updates the score display text with the current line clear score.
        /// </summary>
        private void UpdateScoreDisplay()
        {
            if (scoreText != null)
            {
                scoreText.text = $"Score: {_lineClearScore:D2}";
            }
        }
        
        /// <summary>
        /// Updates the lines display text with zero-padded format (e.g., "Lines: 01", "Lines: 02").
        /// </summary>
        private void UpdateLinesDisplay()
        {
            if (linesText != null)
            {
                linesText.text = $"Lines: {_linesDestroyed:D2}";
            }
        }
        
        /// <summary>
        /// Updates the timer display text in MM:SS format (e.g., "00:00", "01:23").
        /// </summary>
        private void UpdateTimerDisplay()
        {
            if (timerText != null)
            {
                int minutes = Mathf.FloorToInt(_gameTimer / 60f);
                int seconds = Mathf.FloorToInt(_gameTimer % 60f);
                timerText.text = $"Time: {minutes:D2}:{seconds:D2}";
            }
        }
        
        /// <summary>
        /// Gets the current line clear score. Can be accessed by other scripts.
        /// </summary>
        public int GetLineClearScore()
        {
            return _lineClearScore;
        }
        
        /// <summary>
        /// Gets the total number of lines destroyed. Can be accessed by other scripts.
        /// </summary>
        public int GetLinesDestroyed()
        {
            return _linesDestroyed;
        }

    }
}
