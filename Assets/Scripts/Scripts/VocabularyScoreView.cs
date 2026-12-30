using UnityEngine;
using UnityEngine.UI;
using Text = UnityEngine.UI.Text;

namespace Vocabulary
{
    /// <summary>
    /// Displays the vocabulary XP score on the UI.
    /// </summary>
    public class VocabularyScoreView : MonoBehaviour
    {
        [SerializeField] private Text xpText;
        [SerializeField] private Text accuracyText;
        [SerializeField] private VocabularyGameController vocabularyController;

        private VocabularyScore _vocabularyScore;

        private void Start()
        {
            if (vocabularyController != null)
            {
                _vocabularyScore = vocabularyController.GetVocabularyScore();
                if (_vocabularyScore != null)
                {
                    _vocabularyScore.XPAddedEvent += OnXPAdded;
                }
            }
        }

        private void Update()
        {
            if (_vocabularyScore != null)
            {
                if (xpText != null)
                {
                    xpText.text = $"XP: {_vocabularyScore.TotalXP}";
                }

                if (accuracyText != null)
                {
                    accuracyText.text = $"Accuracy: {_vocabularyScore.Accuracy:F1}%";
                }
            }
        }

        private void OnXPAdded(int amount)
        {
            // Could add animation or sound effect here
        }

        private void OnDestroy()
        {
            if (_vocabularyScore != null)
            {
                _vocabularyScore.XPAddedEvent -= OnXPAdded;
            }
        }
    }
}

