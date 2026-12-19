
using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour, IObserver<GameEvent<bool>>
{
    private Vector3 initialPosition;
    private Coroutine shakeCoroutine;

    private GameObject[] bosses;

    private float currentDuration;
    private float currentMagnitude;

    void Awake()
    {
        initialPosition = transform.localPosition;
    }

    void Start()
    {
        if (LevelSession.SelectedLevel.IsMidBossStage)
        {
            bosses = GameObject.FindGameObjectsWithTag("Boss");

            foreach (GameObject go in bosses)
            {
                go.GetComponent<CentipedeBodyFollow>().AddObserver(this);
            }
        }
    }

    public void Shake(float duration, float magnitude)
    {
        // Si ya existe un Shake activo, acumulamos intensidad.
        if (shakeCoroutine != null)
        {
            currentMagnitude = Mathf.Max(currentMagnitude, magnitude);
            currentDuration = Mathf.Max(currentDuration, duration);
            return;
        }

        currentDuration = duration;
        currentMagnitude = magnitude;

        shakeCoroutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        float elapsed = 0f;

        while (elapsed < currentDuration)
        {
            float strength = currentMagnitude *
                             (1f - elapsed / currentDuration);

            Vector3 offset = Random.insideUnitSphere * strength;

            transform.localPosition = initialPosition + offset;

            elapsed += Time.deltaTime;

            yield return null;
        }

        transform.localPosition = initialPosition;

        shakeCoroutine = null;
    }

    public void UpdateObserver(GameEvent<bool> data)
    {
        if (data.logicEvent != LogicEvent.CAMERA_SHAKE)
            return;

        Shake(0.3f, 0.2f);
    }
}
