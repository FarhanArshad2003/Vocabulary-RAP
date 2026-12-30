using System;
using System.Collections.Generic;

namespace Vocabulary
{
    /// <summary>
    /// Represents a vocabulary word with all its associated data.
    /// </summary>
    [Serializable]
    public class WordData
    {
        public string word = "";
        public string part_of_speech = "";
        public string definition = "";
        public List<string> synonyms;
        public List<string> antonyms;
        public string sentence = "";

        public WordData()
        {
            synonyms = new List<string>();
            antonyms = new List<string>();
        }
    }

    /// <summary>
    /// Wrapper class for JSON deserialization.
    /// </summary>
    [Serializable]
    public class WordDataList
    {
        public List<WordData> words;
    }
}

