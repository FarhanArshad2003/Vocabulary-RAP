using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Generates quiz questions from the dictionary and manages quiz logic.
    /// </summary>
    public class QuizManager : MonoBehaviour
    {
        public static QuizManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Generates a random quiz question from the dictionary.
        /// </summary>
        public QuizQuestion GenerateQuestion()
        {
            if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
            {
                Debug.LogWarning("Dictionary not loaded yet!");
                return null;
            }

            var word = DictionaryManager.Instance.GetRandomWord();
            if (word == null)
            {
                return null;
            }

            // Randomly select question type
            var questionTypes = new List<QuestionType> { QuestionType.Definition };
            
            // Add synonym question if available
            if (word.synonyms != null && word.synonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Synonym);
            }
            
            // Add antonym question if available
            if (word.antonyms != null && word.antonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Antonym);
            }
            
            // Add sentence context question if sentence exists
            if (!string.IsNullOrEmpty(word.sentence))
            {
                questionTypes.Add(QuestionType.SentenceContext);
            }

            var selectedType = questionTypes[UnityEngine.Random.Range(0, questionTypes.Count)];
            return GenerateQuestionOfType(word, selectedType);
        }

        /// <summary>
        /// Generates a quiz question for a specific word.
        /// Used for unlock challenges.
        /// </summary>
        public QuizQuestion GenerateQuestionForWord(WordData word)
        {
            if (word == null)
            {
                Debug.LogWarning("QuizManager: Word is null!");
                return null;
            }

            // Randomly select question type
            var questionTypes = new List<QuestionType> { QuestionType.Definition };
            
            // Add synonym question if available
            if (word.synonyms != null && word.synonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Synonym);
            }
            
            // Add antonym question if available
            if (word.antonyms != null && word.antonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Antonym);
            }
            
            // Add sentence context question if sentence exists
            if (!string.IsNullOrEmpty(word.sentence))
            {
                questionTypes.Add(QuestionType.SentenceContext);
            }

            var selectedType = questionTypes[UnityEngine.Random.Range(0, questionTypes.Count)];
            return GenerateQuestionOfType(word, selectedType);
        }

        /// <summary>
        /// Generates a quiz question from Unlocked/Mastered words only (for gameplay).
        /// </summary>
        public QuizQuestion GenerateQuestionFromUnlockedWords()
        {
            if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
            {
                Debug.LogWarning("Dictionary not loaded yet!");
                return null;
            }

            var word = DictionaryManager.Instance.GetRandomUnlockedWord();
            if (word == null)
            {
                Debug.LogWarning("No unlocked words available!");
                return null;
            }

            // Gameplay mode: exclude direct Definition type, use Synonym/Antonym/Meaning-in-context.
            var questionTypes = new List<QuestionType>();

            if (word.synonyms != null && word.synonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Synonym);
            }
            
            if (word.antonyms != null && word.antonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Antonym);
            }
            
            // "Meaning" in gameplay comes from sentence context.
            if (!string.IsNullOrEmpty(word.sentence))
            {
                questionTypes.Add(QuestionType.SentenceContext);
            }

            // Fallback when a word has no synonym/antonym/sentence data.
            if (questionTypes.Count == 0)
            {
                questionTypes.Add(QuestionType.Definition);
            }

            var selectedType = questionTypes[UnityEngine.Random.Range(0, questionTypes.Count)];
            return GenerateQuestionOfType(word, selectedType);
        }

        /// <summary>
        /// Generates a quiz question from Discovered words only (for gameplay when enabled).
        /// </summary>
        public QuizQuestion GenerateQuestionFromDiscoveredWords()
        {
            if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
            {
                Debug.LogWarning("Dictionary not loaded yet!");
                return null;
            }

            var word = DictionaryManager.Instance.GetRandomDiscoveredWord();
            if (word == null)
            {
                Debug.LogWarning("No discovered words available!");
                return null;
            }

            // Gameplay mode: exclude direct Definition type, use Synonym/Antonym/Meaning-in-context.
            var questionTypes = new List<QuestionType>();

            if (word.synonyms != null && word.synonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Synonym);
            }
            
            if (word.antonyms != null && word.antonyms.Count > 0)
            {
                questionTypes.Add(QuestionType.Antonym);
            }
            
            // "Meaning" in gameplay comes from sentence context.
            if (!string.IsNullOrEmpty(word.sentence))
            {
                questionTypes.Add(QuestionType.SentenceContext);
            }

            // Fallback when a word has no synonym/antonym/sentence data.
            if (questionTypes.Count == 0)
            {
                questionTypes.Add(QuestionType.Definition);
            }

            var selectedType = questionTypes[UnityEngine.Random.Range(0, questionTypes.Count)];
            return GenerateQuestionOfType(word, selectedType);
        }

        private QuizQuestion GenerateQuestionOfType(WordData word, QuestionType type)
        {
            string questionText;
            string correctAnswer;
            List<string> wrongAnswers = new();

            switch (type)
            {
                case QuestionType.Definition:
                    questionText = $"What is the meaning of \"{word.word}\"?";
                    correctAnswer = word.definition;
                    wrongAnswers = GenerateWrongDefinitions(word);
                    break;

                case QuestionType.Synonym:
                    questionText = $"Which word is a synonym of \"{word.word}\"?";
                    correctAnswer = word.synonyms[UnityEngine.Random.Range(0, word.synonyms.Count)];
                    wrongAnswers = GenerateWrongSynonyms(word);
                    break;

                case QuestionType.Antonym:
                    questionText = $"Which word is an antonym of \"{word.word}\"?";
                    correctAnswer = word.antonyms[UnityEngine.Random.Range(0, word.antonyms.Count)];
                    wrongAnswers = GenerateWrongAntonyms(word);
                    break;

                case QuestionType.SentenceContext:
                    questionText = $"In the sentence: \"{word.sentence}\"\nWhat does \"{word.word}\" mean?";
                    correctAnswer = word.definition;
                    wrongAnswers = GenerateWrongDefinitions(word);
                    break;

                default:
                    questionText = $"What is the meaning of \"{word.word}\"?";
                    correctAnswer = word.definition;
                    wrongAnswers = GenerateWrongDefinitions(word);
                    break;
            }

            // Create options list with correct answer
            var options = new List<string> { correctAnswer };
            options.AddRange(wrongAnswers.Take(3)); // Take 3 wrong answers

            // Shuffle options
            for (int i = 0; i < options.Count; i++)
            {
                var temp = options[i];
                var randomIndex = UnityEngine.Random.Range(i, options.Count);
                options[i] = options[randomIndex];
                options[randomIndex] = temp;
            }

            // Find correct answer index after shuffling
            int correctIndex = options.IndexOf(correctAnswer);

            return new QuizQuestion(questionText, options, correctIndex, word);
        }

        private List<string> GenerateWrongDefinitions(WordData correctWord)
        {
            var wrongWords = DictionaryManager.Instance.GetRandomWords(5, correctWord.word);
            return wrongWords.Select(w => w.definition).Where(d => !string.IsNullOrEmpty(d)).ToList();
        }

        private List<string> GenerateWrongSynonyms(WordData correctWord)
        {
            var wrongWords = DictionaryManager.Instance.GetRandomWords(5, correctWord.word);
            var wrongAnswers = new List<string>();
            
            foreach (var word in wrongWords)
            {
                if (word.synonyms != null && word.synonyms.Count > 0)
                {
                    foreach (var synonym in word.synonyms)
                    {
                        if (!string.IsNullOrEmpty(synonym))
                        {
                            wrongAnswers.Add(synonym);
                        }
                    }
                }
            }
            
            return wrongAnswers
                .Where(a => !string.IsNullOrEmpty(a))
                .Distinct()
                .OrderBy(_ => UnityEngine.Random.value)
                .ToList();
        }

        private List<string> GenerateWrongAntonyms(WordData correctWord)
        {
            var wrongWords = DictionaryManager.Instance.GetRandomWords(5, correctWord.word);
            var wrongAnswers = new List<string>();
            
            foreach (var word in wrongWords)
            {
                if (word.antonyms != null && word.antonyms.Count > 0)
                {
                    foreach (var antonym in word.antonyms)
                    {
                        if (!string.IsNullOrEmpty(antonym))
                        {
                            wrongAnswers.Add(antonym);
                        }
                    }
                }
            }
            
            return wrongAnswers
                .Where(a => !string.IsNullOrEmpty(a))
                .Distinct()
                .OrderBy(_ => UnityEngine.Random.value)
                .ToList();
        }
    }
}

