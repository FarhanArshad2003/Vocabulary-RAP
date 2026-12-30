# Audio System - Complete Setup Guide

This audio system provides a complete, modular solution for managing all sounds in your Unity Tetris + Quiz game.

## 📦 Files Included

1. **AudioManager.cs** - Main singleton manager for all audio
2. **UIButtonSound.cs** - Easy button click sound integration
3. **BlockControllerExample.cs** - Example showing how to integrate with game logic
4. **PanelSoundController.cs** - Automatic panel open/close sounds

---

## 🚀 Quick Setup (5 Minutes)

### Step 1: Create AudioManager GameObject

1. In your Unity scene, create an empty GameObject:
   - Right-click in Hierarchy → Create Empty
   - Name it: **"AudioManager"**

2. Add the AudioManager component:
   - Select the AudioManager GameObject
   - In Inspector, click "Add Component"
   - Search for and add: **AudioManager**

3. The AudioManager will automatically:
   - Create two AudioSources at runtime (SFX and Music)
   - Set itself up as a singleton
   - Persist across scene loads (DontDestroyOnLoad)

### Step 2: Assign Audio Clips in Inspector

With AudioManager selected, you'll see organized sections in the Inspector:

#### **SFX Clips Section:**
- **Rotate SFX** - Sound for rotating pieces
- **Move Left/Right SFX** - Sound for horizontal movement
- **Block Landing SFX** - Sound when block lands
- **Block Shape Change SFX** - Sound for shape changes
- **Line Clear SFX** - Sound when line is cleared
- **Line Remove Animation SFX** - Sound during line removal
- **Panel Open SFX** - Sound when opening panels
- **Panel Close SFX** - Sound when closing panels
- **Button Click SFX** - Sound for button clicks

#### **Background Music Section:**
- **Background Music Clip** - Your main game music

#### **Volume Settings:**
- **Music Volume** (0-1 slider)
- **SFX Volume** (0-1 slider)

#### **Fade Settings (Optional):**
- **Enable Music Fade** - Smooth fade transitions
- **Fade Duration** - How long fades take (0.1-3 seconds)

**Drag and drop your audio clips into the appropriate fields!**

---

## 🎮 Usage Examples

### Method 1: Direct Calls (Recommended)

```csharp
// Play rotation sound
AudioManager.Instance.PlayRotateSound();

// Play move sound
AudioManager.Instance.PlayMoveSound();

// Play drop sound
AudioManager.Instance.PlayDropSound();

// Play line clear sound
AudioManager.Instance.PlayLineClearSound();

// Play button click
AudioManager.Instance.PlayButtonClick();

// Play panel sounds
AudioManager.Instance.PlayPanelOpen();
AudioManager.Instance.PlayPanelClose();
```

### Method 2: Generic SFX Playback

```csharp
// Play any AudioClip
AudioManager.Instance.PlaySFX(myCustomClip);

// Play random clip from array
AudioClip[] clickSounds = { click1, click2, click3 };
AudioManager.Instance.PlayRandomSFX(clickSounds);
```

### Method 3: Background Music Control

```csharp
// Play background music (loops by default)
AudioManager.Instance.PlayMusic(backgroundMusicClip, true);

// Stop music
AudioManager.Instance.StopMusic();

// Change music with fade
AudioManager.Instance.PlayMusic(newMusicClip, true);
```

### Method 4: Volume Control

```csharp
// Adjust both volumes
AudioManager.Instance.AdjustVolume(0.5f, 0.8f); // 50% music, 80% SFX

// Adjust individually
AudioManager.Instance.SetMusicVolume(0.6f);
AudioManager.Instance.SetSFXVolume(0.9f);
```

---

## 🔌 Integration with Existing Code

### Integrating with Tomino Game Events

If you're using the existing `GameController.cs` and `Game.cs` from Tomino, you can integrate like this:

**In GameController.cs:**

```csharp
private void Start()
{
    // ... existing code ...
    
    _game = new Game(board, _universalInput);
    _game.FinishedEvent += OnGameFinished;
    
    // Add audio integration
    _game.PieceFinishedFallingEvent += () => {
        AudioManager.Instance?.PlayDropSound();
    };
    
    _game.PieceRotatedEvent += () => {
        AudioManager.Instance?.PlayRotateSound();
    };
    
    _game.PieceMovedEvent += () => {
        AudioManager.Instance?.PlayMoveSound();
    };
    
    _game.LinesClearedEvent += (linesCount) => {
        AudioManager.Instance?.PlayLineClearSound();
    };
    
    // ... rest of code ...
}
```

### Integrating with UI Buttons

**Option A: Automatic (Easiest)**
1. Select any Button GameObject
2. Add Component → **UIButtonSound**
3. Done! Button will automatically play click sound

**Option B: Manual**
```csharp
public class MyButtonScript : MonoBehaviour
{
    public void OnButtonClick()
    {
        // Your button logic
        AudioManager.Instance.PlayButtonClick();
    }
}
```

### Integrating with Panels

**Option A: Automatic**
1. Add **PanelSoundController** component to your panel
2. Enable "Play On State Change"
3. Panel will automatically play sounds when shown/hidden

**Option B: Manual**
```csharp
public void ShowQuizPanel()
{
    quizPanel.SetActive(true);
    AudioManager.Instance.PlayPanelOpen();
}

public void HideQuizPanel()
{
    AudioManager.Instance.PlayPanelClose();
    quizPanel.SetActive(false);
}
```

---

## 📋 Complete Integration Checklist

- [ ] AudioManager GameObject created in scene
- [ ] AudioManager component added
- [ ] All SFX clips assigned in Inspector
- [ ] Background music clip assigned
- [ ] Volume sliders adjusted to preference
- [ ] Music fade enabled (optional but recommended)
- [ ] GameController updated to call audio events
- [ ] UI buttons have UIButtonSound component (or manual calls)
- [ ] Panels have PanelSoundController (or manual calls)
- [ ] Test all sounds in Play mode

---

## 🎯 Key Features

✅ **Singleton Pattern** - Only one AudioManager exists  
✅ **Auto-Setup** - AudioSources created automatically  
✅ **Null-Safe** - All methods check for null clips  
✅ **Volume Control** - Separate music and SFX volumes  
✅ **Music Fading** - Smooth transitions (optional)  
✅ **Easy Integration** - Simple method calls  
✅ **Inspector-Friendly** - Organized with headers and tooltips  
✅ **Persistent** - Survives scene loads  

---

## 🔧 Advanced Usage

### Custom Audio Clips

You can play any AudioClip at runtime:

```csharp
AudioClip customSound = Resources.Load<AudioClip>("Sounds/MyCustomSound");
AudioManager.Instance.PlaySFX(customSound);
```

### Random Sound Variations

For variety, use arrays of similar sounds:

```csharp
[SerializeField] private AudioClip[] moveSounds; // Assign multiple in Inspector

public void MovePiece()
{
    AudioManager.Instance.PlayRandomSFX(moveSounds);
}
```

### Dynamic Volume Based on Settings

```csharp
// Load saved volume from PlayerPrefs
float savedMusicVol = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
float savedSFXVol = PlayerPrefs.GetFloat("SFXVolume", 1f);
AudioManager.Instance.AdjustVolume(savedMusicVol, savedSFXVol);
```

---

## ⚠️ Troubleshooting

**Problem:** No sound plays  
- ✅ Check that AudioManager exists in scene
- ✅ Verify audio clips are assigned in Inspector
- ✅ Check volume sliders aren't at 0
- ✅ Ensure AudioSources were created (check AudioManager in Hierarchy)

**Problem:** Music doesn't fade  
- ✅ Enable "Enable Music Fade" in Inspector
- ✅ Set "Fade Duration" to desired value

**Problem:** Sounds overlap/cut off  
- ✅ This is normal for SFX - they use PlayOneShot
- ✅ Music will fade if enabled, otherwise stops immediately

**Problem:** AudioManager not found  
- ✅ Make sure AudioManager GameObject exists in scene
- ✅ Instance is created automatically on first access
- ✅ Check console for errors

---

## 📝 Notes

- AudioManager uses `DontDestroyOnLoad` so it persists across scenes
- SFX uses `PlayOneShot` so multiple sounds can play simultaneously
- Music uses a single AudioSource that can be faded
- All methods are null-safe and won't crash if clips aren't assigned
- Volume is clamped between 0 and 1 automatically

---

## 🎉 You're All Set!

Your audio system is now ready to use. Simply call `AudioManager.Instance.PlayXXXSound()` from anywhere in your code!

For questions or issues, check the code comments in AudioManager.cs - everything is fully documented.

