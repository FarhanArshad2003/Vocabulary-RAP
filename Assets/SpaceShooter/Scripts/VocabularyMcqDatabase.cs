using System;
using System.Collections.Generic;
using System.Linq;
using Tomino.Model;
using UnityEngine;
using Vocabulary;

[Serializable]
public class VocabularyMcqItem
{
    public string word;
    public string definition;
    public string questionText;
    public string[] synonymPool;
    /// <summary>Global distractor pool (optional / legacy); synonym rounds use this word's <see cref="wordAntonyms"/>.</summary>
    public string[] antonymPool;
    /// <summary>Antonyms of <see cref="word"/> only — used as correct answer for antonym questions.</summary>
    public string[] wordAntonyms;
    public string[] definitionPool;

    [Tooltip("Exactly 3 options. Put the correct one at Correct Option Index.")]
    public string[] options = new string[3];

    [Range(0, 2)]
    public int correctOptionIndex;

    /// <summary>Legacy: dual-target rounds (two correct bubbles). Adapter now uses single-correct MCQ only.</summary>
    public bool dualSynonymTargets;
    /// <summary>Legacy dual mode: distractor index. Single-correct mode uses <see cref="correctOptionIndex"/> only.</summary>
    public int antonymDistractorIndex = -1;

    /// <summary>Set when options are rolled: true = antonym question, false = synonym.</summary>
    public bool lastQuestionIsAntonym;
}

/// <summary>
/// Adapter that builds SpaceShooter MCQ data from DictionaryManager words.
/// Each round: 3 options, exactly one correct — synonym asks for a synonym (two antonym decoys);
/// antonym asks for an antonym (two synonym decoys). Options are shuffled; <see cref="VocabularyMcqItem.correctOptionIndex"/> marks the answer.
/// </summary>
public static class VocabularyMcqDataAdapter
{
    private const string WordStatePrefsPrefix = "WordState_";
    private const int InProgressStateValue = 1;
    private const int UnlockedStateValue = 2;
    private const int MasteredStateValue = 3;
    /// <summary>On first run (or if fewer words are unlocked), set this many words to Unlocked in dictionary order (MCQ-ready words only).</summary>
    private const int InitialUnlockedWordCount = 5;

    public static List<VocabularyMcqItem> LoadFromDictionaryManager()
    {
        List<VocabularyMcqItem> empty = new List<VocabularyMcqItem>();
        if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            return empty;
        }

        try
        {
            List<WordData> words = DictionaryManager.Instance.GetAllWords();
            if (words == null || words.Count == 0)
            {
                return empty;
            }

            EnsureMinimumUnlockedWords(words);

            List<WordData> validWords = words
                .Where(word => IsUnlockedForGameplay(word.word) && HasRequiredMcqData(word))
                .ToList();
            if (validWords.Count == 0)
            {
                Debug.LogWarning("VocabularyMcqDataAdapter: No unlocked words with at least 2 synonyms and 2 antonyms.");
                return empty;
            }

            // Wrong options can come from all words (including locked), not just unlocked.
            List<string> globalAntonymPool = words
                .SelectMany(w => w.antonyms ?? new List<string>())
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<string> globalSynonymPool = words
                .SelectMany(w => w.synonyms ?? new List<string>())
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            List<string> globalDefinitionPool = words
                .Select(w => w.definition)
                .Where(d => !string.IsNullOrWhiteSpace(d))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            System.Random random = new System.Random(unchecked((int)DateTime.UtcNow.Ticks));
            List<VocabularyMcqItem> result = new List<VocabularyMcqItem>(validWords.Count);

            foreach (WordData word in validWords)
            {
                List<string> synonyms = word.synonyms
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                List<string> antonyms = word.antonyms
                    .Where(a => !string.IsNullOrWhiteSpace(a))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                int synonymCount = synonyms.Count;
                int antonymCount = antonyms.Count;
                // Antonym MCQ needs ≥2 synonyms (wrong) and ≥1 antonym of this word (correct).
                if (synonymCount < 2 || antonymCount < 1)
                {
                    continue;
                }

                VocabularyMcqItem item = new VocabularyMcqItem
                {
                    word = word.word,
                    definition = word.definition,
                    synonymPool = synonyms.ToArray(),
                    antonymPool = globalAntonymPool.ToArray(),
                    wordAntonyms = antonyms.ToArray(),
                    definitionPool = globalDefinitionPool.ToArray(),
                    options = new string[3]
                };
                RerollOptions(item, random);

                result.Add(item);
            }

            Debug.Log($"VocabularyMcqDataAdapter: Built {result.Count} MCQs from DictionaryManager.");
            return result;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"VocabularyMcqDataAdapter: Failed to build MCQs: {e.Message}");
            return empty;
        }
    }

    private static void EnsureMinimumUnlockedWords(List<WordData> words)
    {
        if (words == null || words.Count == 0)
        {
            return;
        }

        int target = Mathf.Max(1, InitialUnlockedWordCount);
        int alreadyUnlocked = words.Count(w => w != null && IsUnlockedForGameplay(w.word));
        if (alreadyUnlocked >= target)
        {
            return;
        }

        int granted = 0;
        foreach (WordData word in words)
        {
            if (word == null || string.IsNullOrWhiteSpace(word.word))
            {
                continue;
            }

            if (!HasRequiredMcqData(word))
            {
                continue;
            }

            if (IsUnlockedForGameplay(word.word))
            {
                continue;
            }

            PlayerPrefs.SetInt(GetWordStateKey(word.word), UnlockedStateValue);
            granted++;
            alreadyUnlocked++;
            if (alreadyUnlocked >= target)
            {
                break;
            }
        }

        if (granted > 0)
        {
            PlayerPrefs.Save();
            AchievementManager.RefreshMilestoneAchievementsFromWordStates();
            ChallengeManager.RefreshWordStateChallenges();
            Debug.Log($"VocabularyMcqDataAdapter: Auto-unlocked {granted} word(s) so at least {Mathf.Min(target, alreadyUnlocked)} are playable.");
        }
    }

    private static bool IsUnlockedForGameplay(string word)
    {
        if (string.IsNullOrWhiteSpace(word))
        {
            return false;
        }

        int stateValue = PlayerPrefs.GetInt(GetWordStateKey(word), (int)WordState.Locked);
        bool allowDiscoveredWords = Settings.UseDiscoveredWords;
        if (allowDiscoveredWords && stateValue == InProgressStateValue)
        {
            return true;
        }

        return stateValue == UnlockedStateValue || stateValue == MasteredStateValue;
    }

    private static string GetWordStateKey(string word)
    {
        return WordStatePrefsPrefix + word;
    }

    private static bool HasRequiredMcqData(WordData word)
    {
        if (word == null || string.IsNullOrWhiteSpace(word.word))
        {
            return false;
        }

        if (word.synonyms == null)
        {
            return false;
        }

        int uniqueSynonymCount = word.synonyms
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        if (uniqueSynonymCount < 2)
        {
            return false;
        }

        if (word.antonyms == null)
        {
            return false;
        }

        int uniqueAntonymCount = word.antonyms
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        return uniqueAntonymCount >= 2;
    }

    public static void RerollOptions(VocabularyMcqItem item)
    {
        RerollOptions(item, null);
    }

    private static void RerollOptions(VocabularyMcqItem item, System.Random sharedRandom)
    {
        if (item == null || item.synonymPool == null || item.antonymPool == null)
        {
            return;
        }

        List<string> synonyms = item.synonymPool
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        List<string> wordAntonyms = item.wordAntonyms != null
            ? item.wordAntonyms
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
            : new List<string>();
        List<string> definitions = item.definitionPool != null
            ? item.definitionPool.Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : new List<string>();

        // Single-correct MCQ: synonym question = 1 synonym + 2 antonyms; antonym question = 1 antonym + 2 synonyms.
        if (synonyms.Count < 2 || wordAntonyms.Count < 2)
        {
            return;
        }

        List<string> availableTypes = new List<string> { "synonym", "antonym" };
        if (!string.IsNullOrWhiteSpace(item.definition) && definitions.Count >= 3)
        {
            availableTypes.Add("meaning");
        }
        string selectedType = availableTypes[UnityEngine.Random.Range(0, availableTypes.Count)];

        string correctAnswer;
        List<string> optionBag;

        switch (selectedType)
        {
            case "antonym":
            {
                item.questionText = $"Which option is an antonym of <color=#0CC000>\"{item.word}\"</color>?";
                string antA = wordAntonyms[UnityEngine.Random.Range(0, wordAntonyms.Count)];

                List<string> synPool = synonyms
                    .Where(s => !s.Equals(item.word, StringComparison.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                if (synPool.Count < 2)
                {
                    return;
                }

                string syn1 = synPool[UnityEngine.Random.Range(0, synPool.Count)];
                List<string> synRest = synPool
                    .Where(s => !s.Equals(syn1, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (synRest.Count < 1)
                {
                    return;
                }

                string syn2 = synRest[UnityEngine.Random.Range(0, synRest.Count)];

                correctAnswer = antA;
                optionBag = new List<string> { antA, syn1, syn2 };
                break;
            }
            default:
            {
                item.questionText = $"Which option is a synonym of \"<color=#0CC000>{item.word}</color>\"?";
                string synA = synonyms[UnityEngine.Random.Range(0, synonyms.Count)];

                string ant1 = wordAntonyms[UnityEngine.Random.Range(0, wordAntonyms.Count)];
                List<string> otherAnts = wordAntonyms
                    .Where(a => !a.Equals(ant1, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (otherAnts.Count < 1)
                {
                    return;
                }

                string ant2 = otherAnts[UnityEngine.Random.Range(0, otherAnts.Count)];

                correctAnswer = synA;
                optionBag = new List<string> { synA, ant1, ant2 };
                break;
            }
        }

        for (int i = optionBag.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (optionBag[i], optionBag[swapIndex]) = (optionBag[swapIndex], optionBag[i]);
        }

        item.options = optionBag.ToArray();
        item.correctOptionIndex = optionBag.IndexOf(correctAnswer);
        item.lastQuestionIsAntonym = string.Equals(selectedType, "antonym", StringComparison.Ordinal);
        item.dualSynonymTargets = false;
        item.antonymDistractorIndex = -1;
    }
}
