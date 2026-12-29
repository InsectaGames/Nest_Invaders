
using UnityEngine;
using System.Collections;

public class CameraForcedTutorial : MonoBehaviour, IObserver<GameEvent<int>>
{
    [SerializeField] private int TutorialStep;

    private Vector3 originalPos;

    [SerializeField] private Vector3 tutorialPos;

    public Vector3 OriginalPos => originalPos;
    public Vector3 TutorialPos => tutorialPos;

    private void Awake()
    {
        originalPos = transform.position;
    }

    public void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent != LogicEvent.TUTORIAL_STEP_CHANGED)
            return;

        if (data.data == TutorialStep)
            StartCoroutine(MoveTo(originalPos, tutorialPos, 0.5f));

        if (data.data == TutorialStep + 1)
            StartCoroutine(MoveTo(tutorialPos, originalPos, 0.5f));
    }

    public IEnumerator MoveTo(
        Vector3 startPosition,
        Vector3 targetPosition,
        float duration)
    {
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            float t = Mathf.Clamp01(elapsedTime / duration);

            Vector2 newPosition = Vector2.Lerp(
                 startPosition,
                 targetPosition,
                 t
                 );

            transform.position = new Vector3(
                newPosition.x,
                newPosition.y,
                transform.position.z
            );

            elapsedTime += Time.unscaledDeltaTime;

            yield return null;
        }

        transform.position = targetPosition;
    }
}
