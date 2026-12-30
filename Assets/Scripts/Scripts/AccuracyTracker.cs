using System;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Central place to compute and broadcast quiz accuracy changes.
    /// QuizView updates PlayerPrefs counters; UI listeners update immediately via this event.
    /// </summary>
    public static class AccuracyTracker
    {
        public static event Action<float, float, float> AccuracyChanged;
        // Args: (accuracyPercent, correctAnswers, totalQuestions)

        public static float GetAccuracyPercent(float correctAnswers, float totalQuestions)
        {
            if (totalQuestions <= 0f) return 0f;
            float accuracy = (correctAnswers / totalQuestions) * 100f;
            return Mathf.Round(accuracy * 10f) / 10f; // Round to 1 decimal place
        }

        public static void RefreshAndNotify()
        {
            float correctAnswers = PlayerPrefs.GetFloat("correctAnswers", 0f);
            float totalQuestions = PlayerPrefs.GetFloat("totalQuestions", 0f);
            float accuracyPercent = GetAccuracyPercent(correctAnswers, totalQuestions);

            // Keep the legacy "accuracy" key updated for any existing UI logic.
            PlayerPrefs.SetFloat("accuracy", accuracyPercent);
            PlayerPrefs.Save();

            AccuracyChanged?.Invoke(accuracyPercent, correctAnswers, totalQuestions);
        }
    }
}

