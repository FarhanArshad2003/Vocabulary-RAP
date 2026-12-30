using System;
using System.Collections.Generic;

namespace Vocabulary
{
    /// <summary>
    /// Represents a quiz question with multiple choice answers.
    /// </summary>
    [Serializable]
    public class QuizQuestion
    {
        public string questionText;
        public List<string> options;
        public int correctAnswerIndex;
        public WordData wordData;

        public QuizQuestion(string question, List<string> options, int correctIndex, WordData word)
        {
            questionText = question;
            this.options = options;
            correctAnswerIndex = correctIndex;
            wordData = word;
        }
    }

    /// <summary>
    /// Types of questions that can be generated.
    /// </summary>
    public enum QuestionType
    {
        Definition,      // "What is the meaning of [word]?"
        Synonym,         // "Which word is a synonym of [word]?"
        Antonym,         // "Which word is an antonym of [word]?"
        SentenceContext  // "In the sentence '[sentence]', what does [word] mean?"
    }
}

