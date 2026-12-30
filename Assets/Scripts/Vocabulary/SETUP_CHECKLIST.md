# Quick Setup Checklist

Follow these steps to get the vocabulary quiz system working:

## ✅ Step 0: Initialize Game Settings (Default Theme & Touch Buttons)
- [ ] Create empty GameObject named "GameInitializer"
- [ ] Add `GameInitializer` component
- [ ] Verify settings:
  - [ ] Set Default Theme: ✅ Checked
  - [ ] Enable Touch Buttons: ✅ Checked
  - [ ] Force Settings On Start: ✅ Checked
- [ ] Set Script Execution Order (Edit → Project Settings → Script Execution Order):
  - [ ] Add `Vocabulary.GameInitializer` and set to -100 (runs before default)

## ✅ Step 1: DictionaryManager Setup
- [ ] Create empty GameObject named "DictionaryManager"
- [ ] Add `DictionaryManager` component
- [ ] Assign `Assets/data/New Data.json` to "Dictionary Json File" field
   - This file contains words with: word, part_of_speech, definition, synonyms, antonyms, sentence

## ✅ Step 2: QuizManager Setup  
- [ ] Create empty GameObject named "QuizManager"
- [ ] Add `QuizManager` component
- [ ] No additional configuration needed

## ✅ Step 3: Quiz UI Setup
- [ ] Create Canvas (if not exists) - set to "Screen Space - Overlay"
- [ ] Create Panel child of Canvas - name it "QuizPanel"
  - [ ] Add Image component with semi-transparent background (alpha ~200)
  - [ ] Position: Center or Top-Center
  - [ ] Set inactive by default
- [ ] Add Question Text (Text component) to QuizPanel
- [ ] Create 4 Button GameObjects as children of QuizPanel
  - [ ] Each button needs a Text child for answer text
- [ ] (Optional) Add XP Reward Text component
- [ ] Add `QuizView` component to QuizPanel
- [ ] Assign all references in QuizView:
  - [ ] Quiz Panel → QuizPanel GameObject
  - [ ] Question Text → Question Text component
  - [ ] Answer Buttons → Array of 4 Button components
  - [ ] Answer Button Texts → Array of 4 Text components
  - [ ] XP Reward Text → Reward Text (optional)

## ✅ Step 4: Connect to Game
- [ ] Find GameController GameObject in scene
- [ ] Add `VocabularyGameController` component to GameController
- [ ] Assign references:
  - [ ] Tetris Game → Leave empty (auto-finds from GameController)
  - [ ] Quiz View → QuizView component on QuizPanel
  - [ ] Enable Quizzes → Check the box

## ✅ Step 5: Test
- [ ] Play the game
- [ ] Clear a line in Tetris
- [ ] Quiz should appear automatically
- [ ] Answer the question
- [ ] Verify XP is awarded for correct answers

## ✅ Step 6: (Optional) Score Display
- [ ] Create UI Text for XP display
- [ ] Create UI Text for Accuracy display  
- [ ] Add `VocabularyScoreView` component to a GameObject
- [ ] Assign references:
  - [ ] XP Text → XP Text component
  - [ ] Accuracy Text → Accuracy Text component
  - [ ] Vocabulary Controller → VocabularyGameController component

## Troubleshooting

**Quiz doesn't show:**
1. Check Console for "Dictionary loaded successfully" message
2. Verify DictionaryManager has JSON file assigned
3. Check that Enable Quizzes is checked
4. Verify QuizPanel is set up correctly

**Game reference error:**
- VocabularyGameController will auto-find Game from GameController
- If it can't find it, make sure GameController is in the scene and has started

**UI not visible:**
- Check Canvas render mode
- Verify QuizPanel is active when quiz shows
- Check all UI references are assigned

