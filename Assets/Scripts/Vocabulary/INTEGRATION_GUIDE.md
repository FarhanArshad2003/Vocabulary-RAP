# Vocabulary Quiz System - Integration Guide

## Overview

This guide explains how to integrate the Vocabulary Quiz System with the Tomino Tetris game. We'll cover:
1. Setting default theme and enabling touch buttons
2. Scene structure (single scene vs separate scenes)
3. Complete layout setup
4. Line clear listener integration

## Part 1: Initial Setup - Default Theme & Touch Buttons

### Using GameInitializer (Recommended) ✅

1. **Create GameInitializer GameObject**
   - In your Main scene (`Assets/Tomino/Scene/Main.unity`), create an empty GameObject
   - Name it "GameInitializer"
   - Add Component → `Vocabulary.GameInitializer`
   - In Inspector, ensure:
     - ✅ **Set Default Theme**: Checked
     - ✅ **Enable Touch Buttons**: Checked
     - ✅ **Force Settings On Start**: Checked

2. **Set Execution Order (IMPORTANT)**
   - GameInitializer MUST run BEFORE GameController
   - Go to: **Edit → Project Settings → Script Execution Order**
   - Click the "+" button
   - Add `Vocabulary.GameInitializer`
   - Set it to run at **-100** (before default time)
   - This ensures settings are applied before GameController reads them

3. **Verify Settings**
   - Play the scene
   - Check Console for: "GameInitializer: Default theme set" and "GameInitializer: Touch buttons enabled"
   - Verify touch buttons are visible and working

### Alternative: Manual Settings in GameController

If you prefer to set these directly in GameController (not recommended, but works):

```csharp
internal void Awake()
{
    Application.targetFrameRate = 60;
    
    // Force default theme
    Settings.Theme = Settings.ThemeType.Default;
    
    // Enable touch buttons
    Settings.ScreenButtonsEnabled = true;
    
    HandlePlayerSettings();
    Settings.changedEvent += HandlePlayerSettings;
}
```

**Note:** GameInitializer is preferred because it's cleaner and doesn't modify the original Tomino code.

## Part 2: Scene Structure Decision

### Recommended: Single Scene Integration ✅

**Why Single Scene?**
- Simpler setup and management
- No scene loading delays
- Seamless gameplay experience
- Quiz appears as overlay, doesn't interrupt flow
- Easier to maintain

**Structure:**
```
Main Scene (Tomino/Scene/Main.unity)
├── GameController (existing)
├── GameInitializer (new)
├── DictionaryManager (new)
├── QuizManager (new)
├── Canvas (existing or new for quiz)
│   ├── QuizPanel (new)
│   │   ├── QuestionText
│   │   ├── AnswerButton1
│   │   ├── AnswerButton2
│   │   ├── AnswerButton3
│   │   ├── AnswerButton4
│   │   └── XPRewardText
│   └── VocabularyScoreDisplay (optional)
│       ├── XPText
│       └── AccuracyText
└── ... (other existing game objects)
```

### Alternative: Separate Scenes (Not Recommended)

If you want separate scenes:
- **MainMenu Scene**: Menu, settings
- **Game Scene**: Tetris gameplay + Quiz overlay
- **GameOver Scene**: Results, vocabulary stats

**Pros:**
- Better organization for complex games
- Can have dedicated menu scenes

**Cons:**
- More complex setup
- Scene loading overhead
- Need to persist vocabulary score across scenes

**If using separate scenes:**
- Make DictionaryManager and VocabularyScore persistent (DontDestroyOnLoad)
- Pass vocabulary score data between scenes via static class or ScriptableObject

## Part 3: Complete Layout Setup

### Step 1: Setup DictionaryManager

1. In Main scene, create empty GameObject → "DictionaryManager"
2. Add `DictionaryManager` component
3. Assign `Assets/data/New Data.json` to "Dictionary Json File"
   - This file contains words with: word, part_of_speech, definition, synonyms, antonyms, sentence
4. Verify in Console: "Dictionary loaded successfully: X words"

### Step 2: Setup QuizManager

1. Create empty GameObject → "QuizManager"
2. Add `QuizManager` component
3. No additional configuration needed

### Step 3: Create Quiz UI Canvas

**Option A: Use Existing Canvas (if available)**
- Find existing Canvas in scene
- Add QuizPanel as child

**Option B: Create New Canvas**
1. Right-click in Hierarchy → UI → Canvas
2. Set Canvas properties:
   - Render Mode: Screen Space - Overlay
   - Sort Order: 100 (to appear above game UI)

### Step 4: Create Quiz Panel

1. Right-click Canvas → UI → Panel → Name it "QuizPanel"
2. Set Panel properties:
   - Anchor: Top-Center or Center
   - Position: Adjust Y to desired location
   - Size: Width ~600, Height ~400
   - Add Image component:
     - Color: Semi-transparent (R:0, G:0, B:0, A:200)
     - Or use a nice background sprite

3. **Add Question Text:**
   - Right-click QuizPanel → UI → Text - TextMeshPro (or Text)
   - Name: "QuestionText"
   - Position: Top of panel
   - Font Size: 24-28
   - Alignment: Center, Top
   - Width: Match parent, Height: ~150
   - Text: "Sample Question Text"

4. **Add Answer Buttons (4 buttons):**
   - For each button (1-4):
     - Right-click QuizPanel → UI → Button - TextMeshPro (or Button)
     - Name: "AnswerButton1", "AnswerButton2", etc.
     - Position: Arrange vertically or in 2x2 grid
     - Size: Width ~550, Height ~60
     - Spacing: ~10px between buttons
   
   - For each button, add Text child:
     - Right-click button → UI → Text - TextMeshPro (or Text)
     - Name: "AnswerText"
     - Font Size: 18-20
     - Alignment: Center, Middle
     - Text: "Answer Option"

5. **Add XP Reward Text (Optional):**
   - Right-click QuizPanel → UI → Text - TextMeshPro
   - Name: "XPRewardText"
   - Position: Center or below question
   - Font Size: 32, Bold
   - Color: Green or Gold
   - Text: "+50 XP"
   - Initially inactive

6. **Add QuizView Component:**
   - Select QuizPanel
   - Add Component → `QuizView`
   - Assign references:
     - Quiz Panel: Drag QuizPanel GameObject
     - Question Text: Drag QuestionText
     - Answer Buttons: Drag all 4 buttons into array
     - Answer Button Texts: Drag all 4 Text components into array
     - XP Reward Text: Drag XPRewardText (optional)

7. **Set QuizPanel inactive by default:**
   - Uncheck the checkbox in Inspector

### Step 5: Create Vocabulary Score Display (Optional)

1. Create UI Text elements on Canvas:
   - "XPText": Shows "XP: 0"
   - "AccuracyText": Shows "Accuracy: 0.0%"
   - Position: Top-right or wherever you want

2. Create empty GameObject → "VocabularyScoreDisplay"
3. Add `VocabularyScoreView` component
4. Assign references:
   - XP Text: Drag XPText
   - Accuracy Text: Drag AccuracyText
   - Vocabulary Controller: Will assign after next step

### Step 6: Connect VocabularyGameController

1. Find "GameController" GameObject in scene
2. Add Component → `VocabularyGameController`
3. Assign references:
   - **Tetris Game**: Leave empty (auto-finds from GameController)
   - **Quiz View**: Drag QuizView component from QuizPanel
   - **Enable Quizzes**: ✅ Checked

4. If you created VocabularyScoreDisplay:
   - Assign Vocabulary Controller reference in VocabularyScoreView

### Step 7: Verify Line Clear Listener

The line clear listener is automatically set up! Here's how it works:

1. `Game.cs` fires `LinesClearedEvent` when lines are cleared
2. `VocabularyGameController` subscribes to this event in `Start()`
3. When event fires → `OnLinesCleared()` → `ShowQuiz()`

**To verify it's working:**
- Play the game
- Clear a line
- Quiz should appear automatically

## Part 4: Testing Checklist

- [ ] GameInitializer sets default theme on start
- [ ] Touch buttons are enabled and visible
- [ ] Dictionary loads successfully (check Console)
- [ ] Quiz appears when line is cleared
- [ ] Quiz shows question and 4 answer options
- [ ] Correct answer awards XP
- [ ] Wrong answer has no penalty
- [ ] Quiz auto-closes after 10 seconds if no answer
- [ ] Gameplay continues while quiz is visible
- [ ] XP and accuracy display correctly (if added)

## Part 5: Customization

### Adjust Quiz Appearance
- Modify QuizPanel position, size, colors
- Change font sizes and styles
- Add animations (slide in/out, fade)

### Adjust Quiz Behavior
- Change XP reward: Edit `QuizView.cs` → `OnAnswerSelected()` → `xpReward` value
- Change auto-close time: Edit `QuizView.cs` → `autoCloseDelay` field
- Disable quizzes: Uncheck "Enable Quizzes" in VocabularyGameController

### Adjust Word Selection
- Change repetition memory: Edit `DictionaryManager.cs` → `RecentWordsMemory` constant

## Troubleshooting

**Quiz doesn't appear:**
1. Check Console for errors
2. Verify DictionaryManager loaded words
3. Check VocabularyGameController has QuizView assigned
4. Verify Enable Quizzes is checked
5. Check that GameController is in scene and Game instance exists

**Theme not default:**
1. Check GameInitializer is in scene
2. Verify execution order (GameInitializer before GameController)
3. Check Settings.Theme in code or PlayerPrefs

**Touch buttons not working:**
1. Verify Settings.ScreenButtonsEnabled is true
2. Check screenButtons GameObject is active
3. Verify GameController's HandlePlayerSettings is called

**Line clear not triggering quiz:**
1. Verify Game.LinesClearedEvent is firing (add Debug.Log)
2. Check VocabularyGameController subscribed to event
3. Verify Enable Quizzes is checked
4. Check _quizActive flag isn't stuck

## Next Steps

After setup is complete:
1. Test thoroughly
2. Adjust UI styling to match your game's theme
3. Consider adding animations
4. Add sound effects for quiz (correct/wrong answers)
5. Implement power-ups for correct answers (optional)

