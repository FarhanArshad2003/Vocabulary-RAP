# Vocabulary Quiz System - Setup Guide

This document explains how to set up the vocabulary quiz system that integrates with your Tetris game.

## Overview

The vocabulary system consists of several components:
- **DictionaryManager**: Loads and manages words from JSON
- **QuizManager**: Generates quiz questions
- **QuizView**: UI overlay for displaying quizzes
- **VocabularyGameController**: Connects quizzes to Tetris gameplay
- **VocabularyScore**: Tracks XP and accuracy

## Setup Instructions

### 1. Create DictionaryManager GameObject

1. In your scene, create an empty GameObject named "DictionaryManager"
2. Add the `DictionaryManager` component to it
3. In the Inspector, assign the `New Data.json` file to the "Dictionary Json File" field
   - The file is located at: `Assets/data/New Data.json`
   - This file contains words with: word, part_of_speech, definition, synonyms, antonyms, sentence

### 2. Create QuizManager GameObject

1. Create an empty GameObject named "QuizManager"
2. Add the `QuizManager` component to it
   - No configuration needed, it will automatically use DictionaryManager

### 3. Create Quiz UI

1. Create a Canvas for the quiz UI (if you don't have one already)
2. Create a Panel as a child of the Canvas - this will be the quiz overlay
3. Set the Panel's properties:
   - Add a semi-transparent background (Image component with alpha ~200)
   - Position it where you want the quiz to appear (e.g., top-center, bottom-center)
   - Make it inactive by default

4. Add UI elements to the Panel:
   - **Question Text**: Create a Text component for the question
   - **Answer Buttons**: Create 4 Button GameObjects as children
     - Each button should have a Text child for the answer text
   - **XP Reward Text** (optional): A Text component to show "+50 XP" when correct

5. Add the `QuizView` component to the Panel GameObject
6. In the Inspector, assign all the UI references:
   - Quiz Panel: The Panel GameObject itself
   - Question Text: The question Text component
   - Answer Buttons: Array of 4 Button components
   - Answer Button Texts: Array of 4 Text components (children of buttons)
   - XP Reward Text: The reward Text component (optional)

### 4. Connect to GameController

1. Find your `GameController` GameObject in the scene
2. Add the `VocabularyGameController` component to it
3. In the Inspector, assign:
   - **Tetris Game**: Reference to the `Game` component (you may need to expose this in GameController or find it)
   - **Quiz View**: Reference to the QuizView component you created
   - **Enable Quizzes**: Check this box to enable quizzes (uncheck to disable)

### 5. (Optional) Add Vocabulary Score Display

1. Create UI Text elements for displaying XP and Accuracy
2. Add the `VocabularyScoreView` component to a GameObject
3. Assign:
   - **XP Text**: Text component for XP display
   - **Accuracy Text**: Text component for accuracy display
   - **Vocabulary Controller**: Reference to VocabularyGameController

### 6. Modify GameController (if needed)

If the `Game` instance is not easily accessible, you may need to modify `GameController.cs` to expose it or pass it to `VocabularyGameController`.

Example modification:
```csharp
public class GameController : MonoBehaviour
{
    // ... existing code ...
    public Game game; // Make this public or add a getter
    
    // In VocabularyGameController, you can now reference:
    // vocabularyController.tetrisGame = gameController.game;
}
```

## How It Works

1. **Line Clear Detection**: When a line is cleared in Tetris, the `Game.LinesClearedEvent` is triggered
2. **Quiz Trigger**: `VocabularyGameController` listens to this event and shows a quiz
3. **Question Generation**: `QuizManager` selects a random word and generates a question
4. **Player Answer**: Player selects an answer from the 4 options
5. **Reward System**: 
   - Correct answer: +50 XP
   - Wrong answer: No penalty, game continues
6. **Non-Blocking**: The quiz overlay doesn't pause the game - Tetris continues in the background

## Question Types

The system generates different types of questions:
- **Definition**: "What is the meaning of [word]?"
- **Synonym**: "Which word is a synonym of [word]?" (if synonyms available)
- **Antonym**: "Which word is an antonym of [word]?" (if antonyms available)
- **Sentence Context**: "In the sentence '[sentence]', what does [word] mean?"

## Customization

### Adjusting XP Rewards
Edit `QuizView.cs` - change the `xpReward` value in `OnAnswerSelected()` method (currently 50).

### Changing Auto-Close Time
In `QuizView`, adjust the `autoCloseDelay` field (default: 10 seconds).

### Disabling Quizzes
Uncheck "Enable Quizzes" in `VocabularyGameController` or set `enableQuizzes = false` in code.

### Word Repetition
In `DictionaryManager`, adjust `RecentWordsMemory` constant (default: 10) to change how many recent words to avoid.

## Troubleshooting

**Quiz doesn't appear:**
- Check that DictionaryManager has the JSON file assigned
- Verify DictionaryManager loaded words (check Console for "Dictionary loaded successfully")
- Ensure VocabularyGameController has the Game reference assigned
- Check that Enable Quizzes is checked

**JSON parsing errors:**
- Verify the JSON file format matches the expected structure
- Check Console for specific error messages

**UI not showing:**
- Ensure Canvas is set to Screen Space - Overlay or Screen Space - Camera
- Check that Quiz Panel is active when quiz is shown
- Verify all UI references are assigned in QuizView

## Notes

- The quiz system is designed to be non-intrusive - gameplay continues while quiz is shown
- Words are selected randomly but avoid recent repetition
- The system gracefully handles missing data (empty synonyms/antonyms)
- All vocabulary-related code is in the `Vocabulary` namespace to avoid conflicts

