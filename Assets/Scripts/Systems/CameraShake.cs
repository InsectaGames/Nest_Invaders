
using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour, IObserver<GameEvent<bool>>
{
    private Coroutine shakeCoroutine;

    private GameObject[] bosses;

    private float currentDuration;
    private float currentMagnitude;

    private Vector3 shakeOffset;
    private Vector3 lastShakeOffset;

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

    void LateUpdate()
    {
        // Quitamos el offset anterior para recuperar
        // la posición actual del movimiento de cámara.
        transform.localPosition -= lastShakeOffset;

        // Aplicamos el nuevo offset.
        transform.localPosition += shakeOffset;

        lastShakeOffset = shakeOffset;
    }

    public void Shake(float duration, float magnitude)
    {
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

            shakeOffset = Random.insideUnitSphere * strength;

            elapsed += Time.deltaTime;

            yield return null;
        }

        shakeOffset = Vector3.zero;

        // Eliminar el último desplazamiento aplicado.
        transform.localPosition -= lastShakeOffset;

        lastShakeOffset = Vector3.zero;

        shakeCoroutine = null;
    }

    public void UpdateObserver(GameEvent<bool> data)
    {
        if (data.logicEvent != LogicEvent.CAMERA_SHAKE)
            return;

        Shake(0.3f, 0.2f);
    }
}
