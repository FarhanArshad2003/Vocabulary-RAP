# AudioManager Integration Example

This guide shows how to integrate the new AudioManager with your existing GameController.

## 🔄 Replacing Old AudioPlayer with AudioManager

Your existing `GameController.cs` uses `AudioPlayer`. Here's how to integrate the new `AudioManager`:

### Option 1: Replace AudioPlayer (Recommended)

**In GameController.cs**, replace the old audio calls:

**BEFORE:**
```csharp
_game.PieceFinishedFallingEvent += audioPlayer.PlayPieceDropClip;
_game.PieceRotatedEvent += audioPlayer.PlayPieceRotateClip;
_game.PieceMovedEvent += audioPlayer.PlayPieceMoveClip;
```

**AFTER:**
```csharp
_game.PieceFinishedFallingEvent += () => AudioManager.Instance?.PlayDropSound();
_game.PieceRotatedEvent += () => AudioManager.Instance?.PlayRotateSound();
_game.PieceMovedEvent += () => AudioManager.Instance?.PlayMoveSound();
_game.LinesClearedEvent += (linesCount) => AudioManager.Instance?.PlayLineClearSound();
```

### Option 2: Keep Both (Transition Period)

You can use both systems during transition:

```csharp
_game.PieceFinishedFallingEvent += () => {
    audioPlayer?.PlayPieceDropClip();
    AudioManager.Instance?.PlayDropSound();
};
```

---

## 📝 Complete GameController Integration Example

Here's a complete example showing how to update your `GameController.cs`:

```csharp
using Tomino.Input;
using Tomino.Model;
using Tomino.View;
using UnityEngine;

namespace Tomino
{
    public class GameController : MonoBehaviour
    {
        public GameConfig gameConfig;
        public AlertView alertView;
        public SettingsView settingsView;
        public GameObject screenButtons;
        public AudioSource musicAudioSource; // Keep for legacy music if needed

        private Game _game;
        private UniversalInput _universalInput;

        public Game Game => _game;

        internal void Awake()
        {
            Application.targetFrameRate = 60;
            HandlePlayerSettings();
            Settings.changedEvent += HandlePlayerSettings;
        }

        internal void Start()
        {
            Board board = new(10, 20);

            gameConfig.boardView.SetBoard(board);
            gameConfig.nextPieceView.SetBoard(board);

            _universalInput = new UniversalInput(new KeyboardInput(), gameConfig.boardView.touchInput);

            _game = new Game(board, _universalInput);
            _game.FinishedEvent += OnGameFinished;
            
            // NEW: AudioManager integration
            _game.PieceFinishedFallingEvent += () => AudioManager.Instance?.PlayDropSound();
            _game.PieceRotatedEvent += () => AudioManager.Instance?.PlayRotateSound();
            _game.PieceMovedEvent += () => AudioManager.Instance?.PlayMoveSound();
            _game.LinesClearedEvent += (linesCount) => AudioManager.Instance?.PlayLineClearSound();
            
            _game.Start();

            gameConfig.scoreView.game = _game;
            gameConfig.levelView.game = _game;
        }

        public void OnMoveLeftButtonTap()
        {
            _game.SetNextAction(PlayerAction.MoveLeft);
            AudioManager.Instance?.PlayMoveSound(); // Optional: immediate feedback
        }

        public void OnMoveRightButtonTap()
        {
            _game.SetNextAction(PlayerAction.MoveRight);
            AudioManager.Instance?.PlayMoveSound(); // Optional: immediate feedback
        }

        public void OnRotateButtonTap()
        {
            _game.SetNextAction(PlayerAction.Rotate);
            AudioManager.Instance?.PlayRotateSound(); // Optional: immediate feedback
        }

        private void OnGameFinished()
        {
            alertView.SetTitle(TextID.GameFinished);
            alertView.AddButton(TextID.PlayAgain, () => {
                _game.Start();
                AudioManager.Instance?.PlayButtonClick(); // Play click sound
            });
            alertView.Show();
        }

        private void HandlePlayerSettings()
        {
            screenButtons.SetActive(Settings.ScreenButtonsEnabled);
            gameConfig.boardView.touchInput.Enabled = !Settings.ScreenButtonsEnabled;
            
            // NEW: Use AudioManager for music control
            if (Settings.MusicEnabled)
            {
                AudioManager.Instance?.PlayMusic(AudioManager.Instance.backgroundMusicClip, true);
            }
            else
            {
                AudioManager.Instance?.StopMusic();
            }
        }

        internal void Update()
        {
            _game.Update(Time.deltaTime);
        }
    }
}
```

---

## 🎮 Button Integration

### Touch Buttons / Screen Buttons

If you have on-screen buttons, add sounds to their click handlers:

```csharp
public void OnMoveLeftButtonTap()
{
    _game.SetNextAction(PlayerAction.MoveLeft);
    AudioManager.Instance?.PlayMoveSound();
}

public void OnMoveRightButtonTap()
{
    _game.SetNextAction(PlayerAction.MoveRight);
    AudioManager.Instance?.PlayMoveSound();
}

public void OnRotateButtonTap()
{
    _game.SetNextAction(PlayerAction.Rotate);
    AudioManager.Instance?.PlayRotateSound();
}
```

### UI Buttons (Canvas)

For UI Buttons in Canvas, use the `UIButtonSound` component:

1. Select your Button GameObject
2. Add Component → **UIButtonSound**
3. Done! Automatic click sounds

---

## 📊 Vocabulary Quiz Integration

If you're using the Vocabulary Quiz system, integrate audio like this:

### In QuizView.cs:

```csharp
public void ShowQuiz()
{
    quizPanel.SetActive(true);
    AudioManager.Instance?.PlayPanelOpen();
}

public void HideQuiz()
{
    AudioManager.Instance?.PlayPanelClose();
    quizPanel.SetActive(false);
}

public void OnAnswerSelected(int answerIndex)
{
    AudioManager.Instance?.PlayButtonClick();
    // ... rest of answer logic
}
```

### In VocabularyGameController.cs:

```csharp
private void OnLinesCleared(int linesCount)
{
    // Existing logic...
    
    // Play line clear sound
    AudioManager.Instance?.PlayLineClearSound();
    
    // Show quiz panel with sound
    if (quizView != null)
    {
        AudioManager.Instance?.PlayPanelOpen();
        quizView.ShowQuiz();
    }
}
```

---

## 🎵 Music Integration

### Replace Old Music System

**BEFORE:**
```csharp
musicAudioSource.gameObject.SetActive(Settings.MusicEnabled);
```

**AFTER:**
```csharp
if (Settings.MusicEnabled)
{
    AudioManager.Instance?.PlayMusic(AudioManager.Instance.backgroundMusicClip, true);
}
else
{
    AudioManager.Instance?.StopMusic();
}
```

### Dynamic Music Changes

```csharp
// Play different music for different scenes
public void PlayMenuMusic()
{
    AudioManager.Instance?.PlayMusic(menuMusicClip, true);
}

public void PlayGameMusic()
{
    AudioManager.Instance?.PlayMusic(gameMusicClip, true);
}
```

---

## ✅ Quick Integration Checklist

- [ ] AudioManager GameObject created in scene
- [ ] All audio clips assigned in AudioManager Inspector
- [ ] GameController updated to use AudioManager instead of AudioPlayer
- [ ] Game events subscribed to AudioManager methods
- [ ] Button handlers call AudioManager methods
- [ ] Panel open/close sounds added
- [ ] Music system integrated with AudioManager
- [ ] Test all sounds in Play mode

---

## 🔍 Testing Your Integration

1. **Play Mode Test:**
   - Rotate piece → Should hear rotate sound
   - Move piece → Should hear move sound
   - Drop piece → Should hear drop sound
   - Clear line → Should hear line clear sound
   - Click button → Should hear button click
   - Open panel → Should hear panel open
   - Close panel → Should hear panel close

2. **Console Check:**
   - No warnings about null AudioManager
   - No warnings about missing clips (if clips are assigned)

3. **Volume Test:**
   - Adjust volume sliders in Inspector
   - Sounds should get louder/quieter

---

## 💡 Pro Tips

1. **Use Null-Conditional Operator (`?.`)**
   - `AudioManager.Instance?.PlaySound()` won't crash if AudioManager doesn't exist
   - Safe for optional audio features

2. **Don't Over-Call**
   - Game events already fire sounds, don't add extra calls in button handlers
   - OR: Remove game event subscriptions and only call from button handlers

3. **Music Fade**
   - Enable music fade for smooth transitions
   - Great for scene changes or menu → game transitions

4. **Volume Persistence**
   - Save volume to PlayerPrefs if you want settings to persist:
   ```csharp
   PlayerPrefs.SetFloat("MusicVolume", AudioManager.Instance.musicVolume);
   PlayerPrefs.SetFloat("SFXVolume", AudioManager.Instance.sfxVolume);
   ```

---

## 🎉 You're Done!

Your audio system is now fully integrated. All game events will trigger appropriate sounds automatically!

