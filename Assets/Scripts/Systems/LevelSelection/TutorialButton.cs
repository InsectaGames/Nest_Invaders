using UnityEngine;
using UnityEngine.UI;

public class TutorialButton : MonoBehaviour
{
    [Header("Nivel")]
    [SerializeField] private LevelDefinition levelDefinition;



    public void SelectLevel()
    {

        GameFlowController gameFlow = FindFirstObjectByType<GameFlowController>();

        if (gameFlow != null)
            gameFlow.LoadSelectedLevel(levelDefinition);
    }
}