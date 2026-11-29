using UnityEngine;

public class CallGameFlow : MonoBehaviour
{
    [SerializeField] private GameFlowController gfc;
    

   public void OnCreditsEnded()
    {
        gfc.ReturnToMenu();

    }
}
