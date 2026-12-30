# Quick Reference Card - Tetris + Vocabulary Quiz

## 🚀 Quick Setup (5 Minutes)

### 1. GameInitializer (Theme & Touch Buttons)
- Create empty GameObject → "GameInitializer"
- Add `Vocabulary.GameInitializer` component
- Check all 3 boxes in Inspector
- **Set Script Execution Order**: Edit → Project Settings → Script Execution Order → Add `Vocabulary.GameInitializer` → Set to **-100**

### 2. DictionaryManager
- Create empty GameObject → "DictionaryManager"
- Add `Vocabulary.DictionaryManager` component
- Assign `Assets/data/New Data.json` to "Dictionary Json File"

### 3. QuizManager
- Create empty GameObject → "QuizManager"
- Add `Vocabulary.QuizManager` component
- Done! ✅

### 4. Quiz UI
- Create Canvas (if needed)
- Create Panel → "QuizPanel" (inactive by default)
- Add QuestionText, 4 AnswerButtons, XPRewardText (optional)
- Add `Vocabulary.QuizView` component to QuizPanel
- Assign all references

### 5. Integration
- Select GameController GameObject
- Add `Vocabulary.VocabularyGameController` component
- Assign QuizView reference
- Check "Enable Quizzes"

## ✅ Verification Checklist

- [ ] Console: "Default theme set" + "Touch buttons enabled"
- [ ] Console: "Dictionary loaded successfully: X words"
- [ ] Console: "Successfully subscribed to LinesClearedEvent"
- [ ] Touch buttons visible and working
- [ ] Clear a line → Quiz appears ✅

## 🔧 Key Components

| Component | Purpose | Required? |
|-----------|---------|-----------|
| GameInitializer | Sets default theme & touch buttons | ✅ Yes |
| DictionaryManager | Loads words from JSON | ✅ Yes |
| QuizManager | Generates questions | ✅ Yes |
| QuizView | Displays quiz UI | ✅ Yes |
| VocabularyGameController | Connects quiz to Tetris | ✅ Yes |
| VocabularyScoreView | Shows XP/Accuracy | ⚪ Optional |

## 📍 Important Files

- **Main Scene**: `Assets/Tomino/Scene/Main.unity`
- **Dictionary JSON**: `Assets/data/New Data.json`
- **GameInitializer**: `Assets/Vocabulary/Scripts/GameInitializer.cs`
- **Complete Guide**: `Assets/Vocabulary/COMPLETE_SETUP_GUIDE.md`

## 🐛 Quick Troubleshooting

| Problem | Solution |
|---------|----------|
| Quiz doesn't appear | Check Enable Quizzes, verify DictionaryManager loaded, check Console |
| Theme not default | Check GameInitializer execution order (-100) |
| Touch buttons not working | Verify Settings.ScreenButtonsEnabled = true |
| Line clear not triggering | Check VocabularyGameController subscribed to event (Console) |

## 🎯 Event Flow

```
Line Cleared → LinesClearedEvent → OnLinesCleared() → ShowQuiz() → Quiz Appears
```

## 💡 Pro Tips

1. **Script Execution Order is critical** - GameInitializer must run first
2. **QuizPanel should be inactive** by default
3. **Game instance auto-finds** - Leave Tetris Game field empty in VocabularyGameController
4. **Non-blocking design** - Gameplay continues during quiz
5. **Word repetition prevention** - Last 10 words are avoided

---

**Need more details?** See `COMPLETE_SETUP_GUIDE.md`
