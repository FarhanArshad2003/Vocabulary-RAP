using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Helper class for parsing JSON arrays in Unity.
    /// Unity's JsonUtility doesn't support arrays directly, so we need this workaround.
    /// </summary>
    public static class JsonHelper
    {
        /// <summary>
        /// Parses a JSON array string into a List of objects.
        /// </summary>
        public static List<T> FromJsonArray<T>(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("JsonHelper: JSON string is null or empty");
                return new List<T>();
            }
            
            // Wrap the array in an object with a "items" field
            string wrappedJson = "{\"items\":" + json + "}";
            
            try
            {
                Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(wrappedJson);
                if (wrapper == null)
                {
                    Debug.LogWarning("JsonHelper: Wrapper is null after parsing");
                    return new List<T>();
                }
                
                if (wrapper.items == null)
                {
                    Debug.LogWarning("JsonHelper: Wrapper.items is null");
                    return new List<T>();
                }
                
                return new List<T>(wrapper.items);
            }
            catch (Exception e)
            {
                // JsonUtility is strict and doesn't always support the model types in this project.
                // We intentionally return an empty list here so DictionaryManager can fall back to
                // the manual parser without throwing/interrupting game flow.
                Debug.LogWarning($"JsonHelper: JsonUtility parse failed ({typeof(T).Name}). Falling back. Details: {e.Message}");
                return new List<T>();
            }
        }
        
        /// <summary>
        /// Custom parser specifically for WordData that manually extracts values.
        /// This bypasses JsonUtility entirely and manually parses the JSON structure.
        /// </summary>
        public static List<WordData> ParseWordDataArray(string json)
        {
            List<WordData> result = new List<WordData>();
            
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("JsonHelper: Custom parsing - JSON is null or empty");
                return result;
            }
            
            json = json.Trim();
            if (!json.StartsWith("[") || !json.EndsWith("]"))
            {
                Debug.LogError("JsonHelper: Custom parsing - Invalid JSON array format");
                return result;
            }
            
            // Remove outer brackets
            json = json.Substring(1, json.Length - 2).Trim();
            
            // Extract objects using brace counting
            int startIndex = 0;
            int braceCount = 0;
            int bracketCount = 0;
            bool inString = false;
            bool escaped = false;
            
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                
                if (escaped)
                {
                    escaped = false;
                    continue;
                }
                
                if (c == '\\')
                {
                    escaped = true;
                    continue;
                }
                
                if (c == '"')
                {
                    inString = !inString;
                    continue;
                }
                
                if (inString) continue;
                
                if (c == '{')
                {
                    if (braceCount == 0 && bracketCount == 0) startIndex = i;
                    braceCount++;
                }
                else if (c == '}')
                {
                    braceCount--;
                    if (braceCount == 0 && bracketCount == 0)
                    {
                        string objStr = json.Substring(startIndex, i - startIndex + 1).Trim();
                        
                        WordData word = ParseWordDataObject(objStr);
                        if (word != null && !string.IsNullOrEmpty(word.word))
                        {
                            // Validate that all required fields are present
                            if (string.IsNullOrEmpty(word.part_of_speech))
                            {
                                Debug.LogWarning($"JsonHelper: Word '{word.word}' missing part_of_speech");
                            }
                            if (string.IsNullOrEmpty(word.definition))
                            {
                                Debug.LogWarning($"JsonHelper: Word '{word.word}' missing definition");
                            }
                            
                            result.Add(word);
                            if (result.Count <= 5 || result.Count % 50 == 0)
                            {
                                Debug.Log($"JsonHelper: Custom parser extracted word {result.Count}: '{word.word}' ({word.part_of_speech}) - {word.synonyms.Count} synonyms, {word.antonyms.Count} antonyms");
                            }
                        }
                        else if (word == null)
                        {
                            Debug.LogWarning($"JsonHelper: Failed to parse object at index {startIndex}");
                        }
                        
                        // Skip comma and whitespace
                        int nextIndex = i + 1;
                        while (nextIndex < json.Length && (json[nextIndex] == ',' || char.IsWhiteSpace(json[nextIndex])))
                        {
                            nextIndex++;
                        }
                        i = nextIndex - 1;
                    }
                }
                else if (c == '[')
                {
                    bracketCount++;
                }
                else if (c == ']')
                {
                    bracketCount--;
                }
            }
            
            Debug.Log($"JsonHelper: Custom parser extracted {result.Count} words total");
            return result;
        }
        
        /// <summary>
        /// Manually parses a WordData object from JSON string without using JsonUtility.
        /// Extracts data in the format:
        /// {
        ///   "word": "...",
        ///   "part_of_speech": "...",
        ///   "definition": "...",
        ///   "synonyms": ["...", "..."],
        ///   "antonyms": ["...", "..."],
        ///   "sentence": "..."
        /// }
        /// </summary>
        private static WordData ParseWordDataObject(string json)
        {
            try
            {
                WordData word = new WordData();
                
                // Pattern to match: "fieldName": "value" (handles escaped quotes)
                // Matches: "word": "Capricious" or "definition": "changing suddenly..."
                string stringValuePattern = @"""([^""\\]|\\.)*""";
                
                // Extract "word" field
                var wordMatch = Regex.Match(json, @"""word""\s*:\s*" + stringValuePattern);
                if (wordMatch.Success)
                {
                    string value = wordMatch.Groups[0].Value;
                    // Remove quotes and unescape
                    value = value.Substring(value.IndexOf(':') + 1).Trim().Trim('"');
                    word.word = UnescapeJsonString(value);
                }
                
                // Extract "part_of_speech" field
                var posMatch = Regex.Match(json, @"""part_of_speech""\s*:\s*" + stringValuePattern);
                if (posMatch.Success)
                {
                    string value = posMatch.Groups[0].Value;
                    value = value.Substring(value.IndexOf(':') + 1).Trim().Trim('"');
                    word.part_of_speech = UnescapeJsonString(value);
                }
                
                // Extract "definition" field
                var defMatch = Regex.Match(json, @"""definition""\s*:\s*" + stringValuePattern);
                if (defMatch.Success)
                {
                    string value = defMatch.Groups[0].Value;
                    value = value.Substring(value.IndexOf(':') + 1).Trim().Trim('"');
                    word.definition = UnescapeJsonString(value);
                }
                
                // Extract "sentence" field
                var sentMatch = Regex.Match(json, @"""sentence""\s*:\s*" + stringValuePattern);
                if (sentMatch.Success)
                {
                    string value = sentMatch.Groups[0].Value;
                    value = value.Substring(value.IndexOf(':') + 1).Trim().Trim('"');
                    word.sentence = UnescapeJsonString(value);
                }
                
                // Extract "synonyms" array - find position and extract using bracket counting
                int synStart = json.IndexOf("\"synonyms\"");
                if (synStart >= 0)
                {
                    synStart = json.IndexOf('[', synStart);
                    if (synStart >= 0)
                    {
                        int bracketCount = 0;
                        bool inStr = false;
                        bool escaped = false;
                        int synEnd = synStart;
                        
                        for (int i = synStart; i < json.Length; i++)
                        {
                            char c = json[i];
                            if (escaped) { escaped = false; continue; }
                            if (c == '\\') { escaped = true; continue; }
                            if (c == '"') { inStr = !inStr; continue; }
                            if (inStr) continue;
                            if (c == '[') bracketCount++;
                            if (c == ']') { bracketCount--; if (bracketCount == 0) { synEnd = i; break; } }
                        }
                        
                        if (synEnd > synStart)
                        {
                            string arrayContent = json.Substring(synStart + 1, synEnd - synStart - 1);
                            var synItems = Regex.Matches(arrayContent, stringValuePattern);
                            foreach (Match m in synItems)
                            {
                                string item = m.Value.Trim('"');
                                word.synonyms.Add(UnescapeJsonString(item));
                            }
                        }
                    }
                }
                
                // Extract "antonyms" array - same approach
                int antStart = json.IndexOf("\"antonyms\"");
                if (antStart >= 0)
                {
                    antStart = json.IndexOf('[', antStart);
                    if (antStart >= 0)
                    {
                        int bracketCount = 0;
                        bool inStr = false;
                        bool escaped = false;
                        int antEnd = antStart;
                        
                        for (int i = antStart; i < json.Length; i++)
                        {
                            char c = json[i];
                            if (escaped) { escaped = false; continue; }
                            if (c == '\\') { escaped = true; continue; }
                            if (c == '"') { inStr = !inStr; continue; }
                            if (inStr) continue;
                            if (c == '[') bracketCount++;
                            if (c == ']') { bracketCount--; if (bracketCount == 0) { antEnd = i; break; } }
                        }
                        
                        if (antEnd > antStart)
                        {
                            string arrayContent = json.Substring(antStart + 1, antEnd - antStart - 1);
                            var antItems = Regex.Matches(arrayContent, stringValuePattern);
                            foreach (Match m in antItems)
                            {
                                string item = m.Value.Trim('"');
                                word.antonyms.Add(UnescapeJsonString(item));
                            }
                        }
                    }
                }
                
                // Validate that we extracted at least the word field
                if (string.IsNullOrEmpty(word.word))
                {
                    Debug.LogWarning("JsonHelper: Parsed WordData object has no word field");
                    return null;
                }
                
                return word;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"JsonHelper: Failed to parse WordData object: {e.Message}");
                Debug.LogWarning($"JsonHelper: JSON snippet: {json.Substring(0, Math.Min(200, json.Length))}...");
                return null;
            }
        }
        
        /// <summary>
        /// Unescapes JSON string (handles \", \\, \n, etc.)
        /// </summary>
        private static string UnescapeJsonString(string str)
        {
            if (string.IsNullOrEmpty(str))
                return str;
            
            return str.Replace("\\\"", "\"")
                     .Replace("\\\\", "\\")
                     .Replace("\\n", "\n")
                     .Replace("\\r", "\r")
                     .Replace("\\t", "\t");
        }
        
        /// <summary>
        /// Alternative parsing method that manually extracts JSON objects from array.
        /// This is a fallback when JsonUtility fails. Uses bracket counting to properly
        /// handle nested objects and arrays.
        /// </summary>
        public static List<T> FromJsonArrayManual<T>(string json) where T : class, new()
        {
            List<T> result = new List<T>();
            
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("JsonHelper: Manual parsing - JSON is null or empty");
                return result;
            }
            
            // Remove whitespace and brackets
            json = json.Trim();
            if (!json.StartsWith("["))
            {
                Debug.LogError("JsonHelper: Manual parsing - JSON does not start with '['");
                return result;
            }
            
            if (!json.EndsWith("]"))
            {
                Debug.LogError("JsonHelper: Manual parsing - JSON does not end with ']'");
                return result;
            }
            
            // Remove outer brackets
            json = json.Substring(1, json.Length - 2).Trim();
            
            // Parse objects by counting braces AND brackets (handles nested objects/arrays)
            int startIndex = 0;
            int braceCount = 0;
            int bracketCount = 0;
            bool inString = false;
            bool escaped = false;
            
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                
                if (escaped)
                {
                    escaped = false;
                    continue;
                }
                
                if (c == '\\')
                {
                    escaped = true;
                    continue;
                }
                
                if (c == '"')
                {
                    inString = !inString;
                    continue;
                }
                
                if (inString) continue;
                
                // Track both braces {} and brackets [] for nested structures
                if (c == '{')
                {
                    if (braceCount == 0 && bracketCount == 0) startIndex = i;
                    braceCount++;
                }
                else if (c == '}')
                {
                    braceCount--;
                    if (braceCount == 0 && bracketCount == 0)
                    {
                        // Found complete object (all braces and brackets closed)
                        string objStr = json.Substring(startIndex, i - startIndex + 1);
                        
                        // Clean up the object string - remove leading/trailing whitespace
                        objStr = objStr.Trim();
                        
                        // Validate object structure
                        if (!objStr.StartsWith("{") || !objStr.EndsWith("}"))
                        {
                            Debug.LogWarning($"JsonHelper: Invalid object structure at index {startIndex}");
                            continue;
                        }
                        
                        // Skip comma and whitespace if present
                        int nextIndex = i + 1;
                        while (nextIndex < json.Length && (json[nextIndex] == ',' || char.IsWhiteSpace(json[nextIndex])))
                        {
                            nextIndex++;
                        }
                        i = nextIndex - 1; // -1 because loop will increment
                        
                        try
                        {
                            T item;
                            
                            // Try JsonUtility first
                            try
                            {
                                item = JsonUtility.FromJson<T>(objStr);
                            }
                            catch
                            {
                                // If JsonUtility fails, try creating a compact version (remove extra whitespace)
                                string compactJson = CompactJson(objStr);
                                item = JsonUtility.FromJson<T>(compactJson);
                            }
                            
                            if (item != null)
                            {
                                result.Add(item);
                                if (result.Count <= 5 || result.Count % 50 == 0)
                                {
                                    Debug.Log($"JsonHelper: Successfully parsed object {result.Count}");
                                }
                            }
                            else
                            {
                                Debug.LogWarning($"JsonHelper: Parsed object {result.Count} is null");
                            }
                        }
                        catch (Exception e)
                        {
                            Debug.LogWarning($"JsonHelper: Manual parsing - Failed to parse object {result.Count}: {e.Message}");
                            if (result.Count < 3) // Log full object for first few failures
                            {
                                Debug.LogWarning($"JsonHelper: Full object string ({objStr.Length} chars):");
                                Debug.LogWarning(objStr);
                            }
                            // Continue with next object
                        }
                    }
                }
                else if (c == '[')
                {
                    bracketCount++;
                }
                else if (c == ']')
                {
                    bracketCount--;
                }
            }
            
            Debug.Log($"JsonHelper: Manual parsing extracted {result.Count} objects");
            return result;
        }

        /// <summary>
        /// Compacts JSON by removing unnecessary whitespace (but preserves string content).
        /// This can help JsonUtility parse JSON that has formatting issues.
        /// </summary>
        private static string CompactJson(string json)
        {
            if (string.IsNullOrEmpty(json))
                return json;
            
            StringBuilder sb = new StringBuilder();
            bool inString = false;
            bool escaped = false;
            
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                
                if (escaped)
                {
                    sb.Append(c);
                    escaped = false;
                    continue;
                }
                
                if (c == '\\')
                {
                    sb.Append(c);
                    escaped = true;
                    continue;
                }
                
                if (c == '"')
                {
                    inString = !inString;
                    sb.Append(c);
                    continue;
                }
                
                if (inString)
                {
                    // Preserve all characters inside strings
                    sb.Append(c);
                }
                else
                {
                    // Remove whitespace outside strings
                    if (!char.IsWhiteSpace(c))
                    {
                        sb.Append(c);
                    }
                }
            }
            
            return sb.ToString();
        }

        [Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }
    }
}

