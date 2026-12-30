using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Manages the vocabulary dictionary loaded from JSON.
    /// Handles word selection and prevents frequent repetition.
    /// 
    /// Expected JSON format: Array of objects with fields:
    /// - word (string)
    /// - part_of_speech (string)
    /// - definition (string)
    /// - synonyms (string array)
    /// - antonyms (string array)
    /// - sentence (string)
    /// 
    /// Example file: Assets/data/New Data.json
    /// </summary>
    public class DictionaryManager : MonoBehaviour
    {
        [SerializeField] private TextAsset dictionaryJsonFile;
        
        private List<WordData> _allWords = new List<WordData>();
        private Queue<string> _recentWords = new();
        private const int RecentWordsMemory = 10; // Don't repeat words in last 10 selections
        
        public static DictionaryManager Instance { get; private set; }
        
        public int WordCount => _allWords.Count;
        public bool IsLoaded => _allWords.Count > 0;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadDictionary();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Loads the dictionary from the JSON file.
        /// </summary>
        private void LoadDictionary()
        {
            if (dictionaryJsonFile == null)
            {
                Debug.LogError("Dictionary JSON file is not assigned!");
                return;
            }

            try
            {
                var jsonText = dictionaryJsonFile.text;
                
                if (string.IsNullOrEmpty(jsonText))
                {
                    Debug.LogError("Dictionary JSON file is empty!");
                    return;
                }
                
                // Remove BOM (Byte Order Mark) if present
                if (jsonText.Length > 0 && jsonText[0] == '\uFEFF')
                {
                    jsonText = jsonText.Substring(1);
                }
                
                // Trim whitespace
                jsonText = jsonText.Trim();
                
                // Sanitize JSON: Replace curly quotes with straight quotes
                // Unity's JsonUtility is strict and doesn't handle curly quotes well
                jsonText = jsonText.Replace('\u2018', '\''); // Left single quotation mark
                jsonText = jsonText.Replace('\u2019', '\''); // Right single quotation mark
                jsonText = jsonText.Replace('\u201C', '"');  // Left double quotation mark
                jsonText = jsonText.Replace('\u201D', '"');  // Right double quotation mark
                jsonText = jsonText.Replace('\u201A', '\''); // Single low-9 quotation mark
                jsonText = jsonText.Replace('\u201E', '"');  // Double low-9 quotation mark
                
                Debug.Log($"Attempting to parse JSON file: {dictionaryJsonFile.name}, Length: {jsonText.Length}");
                
                // Try parsing as array using JsonHelper
                try
                {
                    // Log first 500 characters for debugging
                    string preview = jsonText.Length > 500 ? jsonText.Substring(0, 500) + "..." : jsonText;
                    Debug.Log($"JSON Preview (first 500 chars): {preview}");
                    
                    _allWords = JsonHelper.FromJsonArray<WordData>(jsonText);
                    Debug.Log($"JsonHelper parsing result: {(_allWords != null ? _allWords.Count.ToString() : "null")} words");
                }
                catch (Exception e1)
                {
                    Debug.LogWarning($"JsonHelper parsing failed: {e1.Message}");
                    Debug.LogWarning($"Stack trace: {e1.StackTrace}");
                    _allWords = new List<WordData>(); // Initialize to empty list instead of null
                }
                
                // Alternative parsing if the above doesn't work
                if (_allWords == null || _allWords.Count == 0)
                {
                    Debug.Log("Trying alternative parsing method (wrapped object)...");
                    try
                    {
                        // Try parsing as wrapped object
                        var jsonArray = "{\"words\":" + jsonText + "}";
                        Debug.Log($"Wrapped JSON preview (first 300 chars): {jsonArray.Substring(0, Math.Min(300, jsonArray.Length))}...");
                        var wrapper = JsonUtility.FromJson<WordDataList>(jsonArray);
                        if (wrapper != null && wrapper.words != null)
                        {
                            _allWords = new List<WordData>(wrapper.words);
                        }
                        else
                        {
                            _allWords = new List<WordData>();
                        }
                        Debug.Log($"Alternative parsing result: {(_allWords != null ? _allWords.Count.ToString() : "null")} words");
                    }
                    catch (Exception e2)
                    {
                        Debug.LogWarning($"Alternative parsing failed: {e2.Message}");
                        Debug.LogWarning($"Alternative parsing stack trace: {e2.StackTrace}");
                        _allWords = new List<WordData>(); // Ensure it's initialized
                    }
                }
                
                // Last resort: Custom WordData parser (bypasses JsonUtility entirely)
                if (_allWords == null || _allWords.Count == 0)
                {
                    Debug.Log("Trying custom WordData parser (bypasses JsonUtility)...");
                    try
                    {
                        _allWords = JsonHelper.ParseWordDataArray(jsonText);
                        Debug.Log($"Custom parser result: {(_allWords != null ? _allWords.Count.ToString() : "null")} words");
                    }
                    catch (Exception e3)
                    {
                        Debug.LogError($"Custom parser failed: {e3.Message}");
                        Debug.LogError($"Stack trace: {e3.StackTrace}");
                        _allWords = new List<WordData>();
                    }
                }
                
                // Final fallback: Manual parsing with JsonUtility
                if (_allWords == null || _allWords.Count == 0)
                {
                    Debug.Log("Trying manual parsing method with JsonUtility...");
                    try
                    {
                        _allWords = JsonHelper.FromJsonArrayManual<WordData>(jsonText);
                        Debug.Log($"Manual parsing result: {(_allWords != null ? _allWords.Count.ToString() : "null")} words");
                    }
                    catch (Exception e4)
                    {
                        Debug.LogError($"Manual parsing also failed: {e4.Message}");
                        _allWords = new List<WordData>();
                    }
                }
                
                // Try parsing first few characters to see structure
                if (_allWords == null || _allWords.Count == 0)
                {
                    string preview = jsonText.Length > 200 ? jsonText.Substring(0, 200) + "..." : jsonText;
                    Debug.LogError($"Failed to parse JSON. Preview: {preview}");
                    Debug.LogError("JSON structure might be invalid. Expected format: [{\"word\":\"...\",\"part_of_speech\":\"...\",\"definition\":\"...\",...},...]");
                }

                if (_allWords != null && _allWords.Count > 0)
                {
                    Debug.Log($"Dictionary loaded successfully: {_allWords.Count} words");
                }
                else
                {
                    Debug.LogError("Dictionary loaded but no words found!");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to load dictionary: {e.Message}\nStack Trace: {e.StackTrace}");
            }
        }

        /// <summary>
        /// Gets a random word from the dictionary, avoiding recently used words.
        /// </summary>
        public WordData GetRandomWord()
        {
            if (_allWords.Count == 0)
            {
                Debug.LogWarning("Dictionary is empty!");
                return null;
            }

            // Filter out recently used words
            var availableWords = _allWords.Where(w => !_recentWords.Contains(w.word)).ToList();
            
            // If all words were recently used, reset the queue
            if (availableWords.Count == 0)
            {
                _recentWords.Clear();
                availableWords = _allWords;
            }

            // Select random word
            var randomIndex = UnityEngine.Random.Range(0, availableWords.Count);
            var selectedWord = availableWords[randomIndex];

            // Add to recent words queue
            _recentWords.Enqueue(selectedWord.word);
            if (_recentWords.Count > RecentWordsMemory)
            {
                _recentWords.Dequeue();
            }

            return selectedWord;
        }

        /// <summary>
        /// Gets multiple random words (useful for generating wrong answers).
        /// </summary>
        public List<WordData> GetRandomWords(int count, string excludeWord = null)
        {
            var words = new List<WordData>();
            var availableWords = _allWords.Where(w => w.word != excludeWord).ToList();

            for (int i = 0; i < count && availableWords.Count > 0; i++)
            {
                var randomIndex = UnityEngine.Random.Range(0, availableWords.Count);
                words.Add(availableWords[randomIndex]);
                availableWords.RemoveAt(randomIndex);
            }

            return words;
        }

        /// <summary>
        /// Gets all words from the dictionary.
        /// Returns a copy of the list to prevent external modification.
        /// </summary>
        public List<WordData> GetAllWords()
        {
            return new List<WordData>(_allWords);
        }

        /// <summary>
        /// Gets only words that are Unlocked or Mastered (for gameplay quizzes).
        /// </summary>
        public List<WordData> GetUnlockedAndMasteredWords()
        {
            var unlockedWords = new List<WordData>();
            
            foreach (var word in _allWords)
            {
                if (word == null || string.IsNullOrEmpty(word.word))
                    continue;

                // Check word state from PlayerPrefs
                string key = "WordState_" + word.word;
                int savedState = PlayerPrefs.GetInt(key, (int)WordState.Locked);
                WordState state = (WordState)savedState;

                // Only include Unlocked or Mastered words
                if (state == WordState.Unlocked || state == WordState.Mastered)
                {
                    unlockedWords.Add(word);
                }
            }

            return unlockedWords;
        }

        /// <summary>
        /// Gets a random word from Unlocked/Mastered words only.
        /// </summary>
        public WordData GetRandomUnlockedWord()
        {
            var unlockedWords = GetUnlockedAndMasteredWords();
            
            if (unlockedWords.Count == 0)
            {
                return null;
            }

            // Filter out recently used words
            var availableWords = unlockedWords.Where(w => !_recentWords.Contains(w.word)).ToList();
            
            // If all words were recently used, reset the queue
            if (availableWords.Count == 0)
            {
                _recentWords.Clear();
                availableWords = unlockedWords;
            }

            // Select random word
            var randomIndex = UnityEngine.Random.Range(0, availableWords.Count);
            var selectedWord = availableWords[randomIndex];

            // Add to recent words queue
            _recentWords.Enqueue(selectedWord.word);
            if (_recentWords.Count > RecentWordsMemory)
            {
                _recentWords.Dequeue();
            }

            return selectedWord;
        }

        /// <summary>
        /// Gets only words that are Discovered (for gameplay quizzes when enabled).
        /// </summary>
        public List<WordData> GetDiscoveredWords()
        {
            var discoveredWords = new List<WordData>();
            
            foreach (var word in _allWords)
            {
                if (word == null || string.IsNullOrEmpty(word.word))
                    continue;

                // Check word state from PlayerPrefs
                string key = "WordState_" + word.word;
                int savedState = PlayerPrefs.GetInt(key, (int)WordState.Locked);
                WordState state = (WordState)savedState;

                // Only include Discovered words
                if (state == WordState.InProgress)
                {
                    discoveredWords.Add(word);
                }
            }

            return discoveredWords;
        }

        /// <summary>
        /// Gets a random word from Discovered words only.
        /// </summary>
        public WordData GetRandomDiscoveredWord()
        {
            var discoveredWords = GetDiscoveredWords();
            
            if (discoveredWords.Count == 0)
            {
                return null;
            }

            // Filter out recently used words
            var availableWords = discoveredWords.Where(w => !_recentWords.Contains(w.word)).ToList();
            
            // If all words were recently used, reset the queue
            if (availableWords.Count == 0)
            {
                _recentWords.Clear();
                availableWords = discoveredWords;
            }

            // Select random word
            var randomIndex = UnityEngine.Random.Range(0, availableWords.Count);
            var selectedWord = availableWords[randomIndex];

            // Add to recent words queue
            _recentWords.Enqueue(selectedWord.word);
            if (_recentWords.Count > RecentWordsMemory)
            {
                _recentWords.Dequeue();
            }

            return selectedWord;
        }
    }
}

