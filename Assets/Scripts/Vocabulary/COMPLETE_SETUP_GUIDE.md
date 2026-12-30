# Complete Setup Guide - Tetris + Vocabulary Quiz Integration

This guide covers the complete integration of the Vocabulary Quiz System with the Tomino Tetris game, including default theme setup, touch button enabling, and quiz integration.

## 📋 Table of Contents

1. [Initial Setup - Theme & Touch Buttons](#1-initial-setup---theme--touch-buttons)
2. [Scene Structure Decision](#2-scene-structure-decision)
3. [Complete Layout Setup](#3-complete-layout-setup)
4. [Line Clear Listener Integration](#4-line-clear-listener-integration)
5. [Testing & Verification](#5-testing--verification)

---

## 1. Initial Setup - Theme & Touch Buttons

### Step 1.1: Create GameInitializer

1. Open your Main scene: `Assets/Tomino/Scene/Main.unity`
2. In Hierarchy, create an empty GameObject:
   - Right-click → Create Empty
   - Name it: **"GameInitializer"**
3. Add the `GameInitializer` component:
   - Select GameInitializer GameObject
   - Add Component → `Vocabulary.GameInitializer`
4. Configure in Inspector:
   - ✅ **Set Default Theme**: Checked
   - ✅ **Enable Touch Buttons**: Checked
   - ✅ **Force Settings On Start**: Checked

### Step 1.2: Set Script Execution Order (CRITICAL)

**This is essential!** GameInitializer must run BEFORE GameController.

1. Go to: **Edit → Project Settings → Script Execution Order**
2. Click the **"+"** button
3. Select: `Vocabulary.GameInitializer`
4. Set value to: **-100** (runs before default time)
5. Click **Apply**

**Why?** GameController reads settings in `Awake()`, so GameInitializer must set them first.

### Step 1.3: Verify Settings

1. Play the scene
2. Check Console for messages:
   - ✅ "GameInitializer: Default theme set"
   - ✅ "GameInitializer: Touch buttons enabled"
3. Verify touch buttons are visible on screen
4. Verify theme is default (not autumn/summer/teal)

---

## 2. Scene Structure Decision

### ✅ Recommended: Single Scene Integration

**We recommend using a SINGLE scene** for the following reasons:

#### Advantages:
- ✅ **Simpler setup** - Everything in one place
- ✅ **No scene loading** - Seamless gameplay
- ✅ **Quiz as overlay** - Doesn't interrupt game flow
- ✅ **Easier maintenance** - All components visible
- ✅ **Better performance** - No scene transitions

#### Scene Hierarchy Structure:
```
Main Scene (Tomino/Scene/Main.unity)
├── GameController (existing Tomino)
│   └── VocabularyGameController (new - added to same GameObject)
├── GameInitializer (new)
├── DictionaryManager (new)
├── QuizManager (new)
├── Canvas (existing or new)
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
└── ... (other existing Tomino objects)
```

### Alternative: Separate Scenes (Not Recommended)

If you need separate scenes:
- **MainMenu Scene**: Menu, settings, vocabulary stats
- **Game Scene**: Tetris + Quiz overlay
- **GameOver Scene**: Results, vocabulary summary

**If using separate scenes:**
- DictionaryManager already uses `DontDestroyOnLoad` ✅
- VocabularyScore should be made persistent
- Pass data between scenes via static class or ScriptableObject

---

## 3. Complete Layout Setup

### Step 3.1: Setup DictionaryManager

1. **Create DictionaryManager GameObject:**
   - Right-click in Hierarchy → Create Empty
   - Name: **"DictionaryManager"**
   - Add Component → `Vocabulary.DictionaryManager`

2. **Assign JSON File:**
   - Select DictionaryManager
   - In Inspector, find "Dictionary Json File" field
   - Drag `Assets/data/New Data.json` into the field
   - OR click the circle icon and select the file
   - This file contains words with: word, part_of_speech, definition, synonyms, antonyms, sentence

3. **Verify Loading:**
   - Play the scene
   - Check Console for: **"Dictionary loaded successfully: X words"**
   - If error appears, check JSON file path

### Step 3.2: Setup QuizManager

1. **Create QuizManager GameObject:**
   - Right-click in Hierarchy → Create Empty
   - Name: **"QuizManager"**
   - Add Component → `Vocabulary.QuizManager`
   - No additional configuration needed ✅

### Step 3.3: Create Quiz UI Canvas

**Option A: Use Existing Canvas**
- Find existing Canvas in scene
- Skip to Step 3.4

**Option B: Create New Canvas**
1. Right-click in Hierarchy → **UI → Canvas**
2. Name: **"QuizCanvas"**
3. Set Canvas properties:
   - **Render Mode**: Screen Space - Overlay
   - **Sort Order**: 100 (appears above game UI)
   - **Canvas Scaler**: Scale With Screen Size
   - **Reference Resolution**: 1920 x 1080

### Step 3.4: Create Quiz Panel

1. **Create Panel:**
   - Right-click Canvas → **UI → Panel**
   - Name: **"QuizPanel"**

2. **Configure Panel:**
   - **RectTransform**:
     - Anchor: **Top-Center** (or Center)
     - Position Y: **-100** (adjust as needed)
     - Width: **600**
     - Height: **400**
   - **Image Component**:
     - Color: **Semi-transparent black** (R:0, G:0, B:0, A:200)
     - OR use a nice background sprite

3. **Set Panel Inactive:**
   - Uncheck the checkbox in Inspector (top-left)
   - Panel should be hidden by default

### Step 3.5: Add Question Text

1. **Create Question Text:**
   - Right-click QuizPanel → **UI → Text - TextMeshPro** (or Text)
   - Name: **"QuestionText"**

2. **Configure Text:**
   - **RectTransform**:
     - Anchor: **Top-Stretch**
     - Top: **-20**
     - Left: **20**
     - Right: **-20**
     - Height: **150**
   - **Text Component**:
     - Font Size: **24-28**
     - Alignment: **Center, Top**
     - Text: **"Sample Question Text"**
     - Color: **White** (or your theme color)
     - Word Wrapping: **Enabled**

### Step 3.6: Add Answer Buttons (4 buttons)

For each button (1-4):

1. **Create Button:**
   - Right-click QuizPanel → **UI → Button - TextMeshPro** (or Button)
   - Name: **"AnswerButton1"**, **"AnswerButton2"**, etc.

2. **Configure Button:**
   - **RectTransform**:
     - Anchor: **Top-Stretch**
     - Top: **-180** (Button 1), **-250** (Button 2), **-320** (Button 3), **-390** (Button 4)
     - Left: **20**
     - Right: **-20**
     - Height: **60**
   - **Button Component**: Default settings OK

3. **Add Text to Button:**
   - Select the button
   - Find its **Text (TMP)** or **Text** child
   - Configure:
     - Font Size: **18-20**
     - Alignment: **Center, Middle**
     - Text: **"Answer Option"**
     - Color: **Black** (or readable color)

4. **Repeat for all 4 buttons**

### Step 3.7: Add XP Reward Text (Optional)

1. **Create XP Text:**
   - Right-click QuizPanel → **UI → Text - TextMeshPro**
   - Name: **"XPRewardText"**

2. **Configure:**
   - **RectTransform**: Center of panel
   - Font Size: **32**, **Bold**
   - Color: **Green** or **Gold**
   - Text: **"+50 XP"**
   - **Set Inactive** (uncheck in Inspector)

### Step 3.8: Add QuizView Component

1. **Select QuizPanel**
2. **Add Component** → `Vocabulary.QuizView`
3. **Assign References:**
   - **Quiz Panel**: Drag QuizPanel GameObject
   - **Question Text**: Drag QuestionText component
   - **Answer Buttons**: Drag all 4 buttons into array (size 4)
   - **Answer Button Texts**: Drag all 4 Text components into array (size 4)
   - **XP Reward Text**: Drag XPRewardText (optional, can leave empty)

### Step 3.9: Create Vocabulary Score Display (Optional)

1. **Create UI Text Elements:**
   - On Canvas, create two Text elements:
     - **"XPText"**: Shows "XP: 0"
     - **"AccuracyText"**: Shows "Accuracy: 0.0%"
   - Position: **Top-Right** or wherever you prefer

2. **Create Score Display GameObject:**
   - Right-click in Hierarchy → Create Empty
   - Name: **"VocabularyScoreDisplay"**
   - Add Component → `Vocabulary.VocabularyScoreView`

3. **Assign References:**
   - **XP Text**: Drag XPText
   - **Accuracy Text**: Drag AccuracyText
   - **Vocabulary Controller**: Will assign in next step

---

## 4. Line Clear Listener Integration

### Step 4.1: Connect VocabularyGameController

1. **Find GameController GameObject** in scene
2. **Add Component** → `Vocabulary.VocabularyGameController`
   - This adds the component to the same GameObject as GameController

3. **Assign References:**
   - **Tetris Game**: Leave **EMPTY** ✅
     - It will auto-find from GameController
   - **Quiz View**: Drag **QuizView** component from QuizPanel
   - **Enable Quizzes**: ✅ **Checked**

4. **If you created VocabularyScoreDisplay:**
   - Select VocabularyScoreDisplay
   - Assign **Vocabulary Controller** reference:
     - Drag VocabularyGameController component from GameController

### Step 4.2: How Line Clear Listener Works

**Automatic Integration - No Manual Setup Needed!**

The system works as follows:

1. **Game.cs** fires `LinesClearedEvent` when `RemoveFullRows()` returns > 0
2. **VocabularyGameController** subscribes to this event in `Start()`
3. When event fires:
   - `OnLinesCleared(int linesCount)` is called
   - If `enableQuizzes` is true and no quiz is active:
     - `ShowQuiz()` is called
     - Quiz appears as overlay
4. Player answers quiz
5. Quiz closes automatically
6. Gameplay continues (never paused)

**Timing:**
- VocabularyGameController uses a coroutine to wait for GameController to initialize
- This ensures the Game instance exists before subscribing to events

### Step 4.3: Verify Event Subscription

1. Play the scene
2. Check Console for:
   - ✅ "VocabularyGameController: Successfully subscribed to LinesClearedEvent."
3. If you see a warning, check:
   - GameController is in scene
   - GameController has started (Game instance created)

---

## 5. Testing & Verification

### Complete Testing Checklist

#### Initial Setup:
- [ ] GameInitializer is in scene
- [ ] Script execution order is set (-100)
- [ ] Console shows "Default theme set" and "Touch buttons enabled"
- [ ] Touch buttons are visible and working
- [ ] Theme is default (not other themes)

#### Dictionary System:
- [ ] DictionaryManager is in scene
- [ ] JSON file is assigned
- [ ] Console shows "Dictionary loaded successfully: X words"
- [ ] No errors in Console

#### Quiz System:
- [ ] QuizManager is in scene
- [ ] QuizPanel is created and configured
- [ ] QuizView component is added with all references
- [ ] QuizPanel is inactive by default

#### Integration:
- [ ] VocabularyGameController is on GameController GameObject
- [ ] QuizView is assigned
- [ ] Enable Quizzes is checked
- [ ] Console shows "Successfully subscribed to LinesClearedEvent"

#### Gameplay Testing:
- [ ] Play the game
- [ ] Clear a line in Tetris
- [ ] Quiz appears automatically ✅
- [ ] Quiz shows question and 4 answer options
- [ ] Correct answer awards XP (+50)
- [ ] Wrong answer has no penalty
- [ ] Quiz auto-closes after 10 seconds if no answer
- [ ] Gameplay continues while quiz is visible (non-blocking)
- [ ] Multiple line clears trigger multiple quizzes
- [ ] XP and accuracy display correctly (if added)

### Common Issues & Solutions

#### Issue: Quiz doesn't appear
**Solutions:**
1. Check Console for errors
2. Verify DictionaryManager loaded words
3. Check VocabularyGameController has QuizView assigned
4. Verify Enable Quizzes is checked
5. Check that Game instance exists (wait for GameController.Start())

#### Issue: Theme not default
**Solutions:**
1. Check GameInitializer is in scene
2. Verify execution order (GameInitializer at -100)
3. Check Settings.Theme in PlayerPrefs (can manually clear)

#### Issue: Touch buttons not working
**Solutions:**
1. Verify Settings.ScreenButtonsEnabled is true
2. Check screenButtons GameObject is active
3. Verify GameController's HandlePlayerSettings is called
4. Check GameInitializer enabled touch buttons

#### Issue: Line clear not triggering quiz
**Solutions:**
1. Add Debug.Log in OnLinesCleared to verify it's called
2. Check VocabularyGameController subscribed to event
3. Verify Enable Quizzes is checked
4. Check _quizActive flag isn't stuck (should reset after quiz closes)

---

## 6. Final Notes

### System Architecture Summary

```
Line Cleared Event Flow:
Game.RemoveFullRows() 
  → Game.LinesClearedEvent fires
    → VocabularyGameController.OnLinesCleared()
      → VocabularyGameController.ShowQuiz()
        → QuizView.ShowQuestion()
          → Player answers
            → VocabularyGameController.OnQuizAnswered()
              → Award XP (if correct)
                → Quiz closes
                  → Gameplay continues
```

### Key Features

✅ **Non-blocking**: Gameplay never pauses
✅ **Automatic**: Quizzes appear on line clear
✅ **Rewarding**: +50 XP for correct answers
✅ **Forgiving**: No penalty for wrong answers
✅ **Smart**: Avoids word repetition
✅ **Flexible**: Multiple question types

### Customization Points

- **XP Reward**: Edit `QuizView.cs` → `OnAnswerSelected()` → `xpReward = 50`
- **Auto-close Time**: Edit `QuizView.cs` → `autoCloseDelay = 10f`
- **Word Repetition**: Edit `DictionaryManager.cs` → `RecentWordsMemory = 10`
- **Question Types**: Already supports Definition, Synonym, Antonym, Sentence Context

---

## 🎉 Setup Complete!

Your Tetris + Vocabulary Quiz game is now fully integrated! 

**Next Steps:**
1. Test thoroughly
2. Adjust UI styling to match your preferences
3. Add animations (optional)
4. Add sound effects (optional)
5. Implement power-ups for correct answers (optional)

Enjoy your educational Tetris game! 🎮📚

