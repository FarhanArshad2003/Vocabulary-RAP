using UnityEngine;

public class McqAnswerTarget : MonoBehaviour
{
    [SerializeField] private VocabularyMcqGame mcqGame;
    [SerializeField] private int optionIndex;

    public void Configure(VocabularyMcqGame game, int index)
    {
        mcqGame = game;
        optionIndex = index;
    }

    public void OnMissileHit()
    {
        if (mcqGame == null)
        {
            Debug.LogWarning("McqAnswerTarget: MCQ Game reference is missing.");
            return;
        }

        mcqGame.HandleMissileHit(optionIndex);
    }
}
