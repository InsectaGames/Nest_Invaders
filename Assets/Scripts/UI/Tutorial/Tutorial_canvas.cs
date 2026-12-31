
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class Tutorial_canvas : ASubject<GameEvent<int>>, IObserver<GameEvent<int>>
{
    [Header("Tutorial")]
    [SerializeField] public Sprite[] tutorial_but_sprites;
    [SerializeField] public EnemyTutorial[] enemyTutorials;
    [SerializeField] public Button but;

    [Header("Tutorial Events")]
    [SerializeField] private TutorialEvent[] tutorialEvents;
    [SerializeField] private CameraForcedTutorial cameraForced;

    [Header("Canvas")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;
    [SerializeField] private GraphicRaycaster graphicRaycaster_enemy;

    [Header("Timing")]
    [SerializeField] private float initialDelay = 2.5f;
    // [SerializeField] private float stepDelay = 0.5f;
    [SerializeField] private float fadeDuration = 0.5f;

    private int tutorialSteps;
    private bool canContinue;
    private bool waitingForEvent;

    private bool normalTutorialRunning;
    private bool enemyTutorialRunning;

    private bool isShowingExplanation;
    private bool tutorialCompleted;

    public bool IsHoldingGame => isShowingExplanation || (enemyTutorialRunning && Time.timeScale == 0f);

    public bool IsTutorialCompleted => tutorialCompleted && !enemyTutorialRunning;

    private readonly HashSet<TroopDefinition> shownEnemyTutorials = new();

    [Header("Try It Yourself")]
    [SerializeField] private Image tryItYourselfImage;
    [SerializeField] private Sprite[] tryItYourselfSprites;
    [SerializeField] private float blinkSpeed = 2f;

    private Coroutine blinkCoroutine;

    // Pasos que necesitan pulsar un botón externo.
    [SerializeField]public readonly int[] observerSteps = { 4, 6 , 8 , 10 , 13};

    private bool IsObserverStep(int step)
    {
        return System.Array.IndexOf(observerSteps, step) >= 0;
    }

    private void Start()
    {
        if (tryItYourselfImage != null)
            tryItYourselfImage.gameObject.SetActive(false);

        if (LevelSession.SelectedLevel == null || !LevelSession.SelectedLevel._tutorial)
        {
            tutorialCompleted = true;
            graphicRaycaster.enabled = false;
            return;
        }

        tutorialCompleted = false;

        // Suscripción bidireccional.
        foreach (TutorialEvent tutorialEvent in tutorialEvents)
        {
            if (tutorialEvent == null)
                continue;

            // El Canvas escucha al botón.
            tutorialEvent.AddObserver(this);

            // El botón escucha al Canvas.
            AddObserver(tutorialEvent);
        }

        //AddObserver(cameraForced);

        SetButtonAlpha(0f);

        but.interactable = false;
        graphicRaycaster.enabled = false;

        // Añadir nuestra función sin sustituir otros OnClick.
        but.onClick.AddListener(OnTutorialButtonPressed);

        StartCoroutine(TutorialRoutine());
    }

    // El botón del Canvas solo avanza los pasos normales.
    public void OnTutorialButtonPressed()
    {
        if (!canContinue)
            return;

        canContinue = false;

        // En los pasos normales avanzamos directamente.
        if (!IsObserverStep(tutorialSteps))
        {
            tutorialSteps++;
        }
    }

    // Recibimos la confirmación del botón externo.
    public void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent != LogicEvent.TUTORIAL_INCREMENT)
            return;

        if (!waitingForEvent)
            return;

        if (!IsObserverStep(tutorialSteps))
            return;

        if (data.data != tutorialSteps)
            return;

        waitingForEvent = false;
        tutorialSteps++;
    }

    // Corrutina para tutorial.
    private IEnumerator TutorialRoutine()
    {
        normalTutorialRunning = true;
        graphicRaycaster_enemy.enabled = false;

        HideTryItYourself();

        if (tutorial_but_sprites == null || tutorial_but_sprites.Length == 0)
        {
            normalTutorialRunning = false;
            yield break;
        }

        yield return new WaitForSecondsRealtime(initialDelay);

        while (tutorialSteps < tutorial_but_sprites.Length)
        {

            if (tutorialSteps == 1 && cameraForced != null)
            {
                yield return cameraForced.MoveTo(
                    cameraForced.OriginalPos,
                    cameraForced.TutorialPos,
                    0.5f
                );
            }
            // Pausar el juego para mostrar la explicación.
            isShowingExplanation = true;
            Time.timeScale = 0f;

            // Preparar el sprite actual.
            but.image.sprite = tutorial_but_sprites[tutorialSteps];

            SetButtonAlpha(1f);

            graphicRaycaster.enabled = true;
            but.interactable = true;

            bool observerStep = IsObserverStep(tutorialSteps);

            canContinue = true;

            // Esperar a que el jugador pulse el botón del tutorial.
            yield return new WaitUntil(() => !canContinue);

            isShowingExplanation = false;

            if (tutorialSteps == 2 && cameraForced != null)
            {
                yield return cameraForced.MoveTo(
                    cameraForced.TutorialPos,
                    cameraForced.OriginalPos,
                    0.5f
                );
            }

            but.interactable = false;
            graphicRaycaster.enabled = false;

            if (observerStep)
            {
                // Preparar la espera del evento.
                waitingForEvent = true;

                // Ocultar la explicación.
                yield return FadeButton(0f);

                // Activar el botón externo correspondiente.
                UpdateObservers(
                    new GameEvent<int>(
                        LogicEvent.TUTORIAL_STEP_CHANGED,
                        tutorialSteps
                    )
                );

                // Reanudar el juego.
                isShowingExplanation = false;
                Time.timeScale = 1f;

                // Mostrar el indicador Try It Yourself.
                ShowTryItYourself(tutorialSteps);

                // Esperar a que el jugador realice la acción.
                yield return new WaitUntil(() => !waitingForEvent);

                // Ocultar el indicador.
                HideTryItYourself();

                // Dar tiempo para ver el resultado.
                yield return new WaitForSecondsRealtime(initialDelay);

                // Pausar de nuevo.
                isShowingExplanation = true;
                Time.timeScale = 0f;

                // Restaurar los botones externos.
                UpdateObservers(new GameEvent<int>(LogicEvent.TUTORIAL_STEP_CHANGED, -1));
            }

            // Los pasos normales avanzan directamente
            // sin fade ni esperas adicionales.
        }

        // ==================================
        // FINALIZACIÓN DEL TUTORIAL
        // ==================================

        Time.timeScale = 0f;

        HideTryItYourself();

        UpdateObservers(new GameEvent<int>(LogicEvent.TUTORIAL_STEP_CHANGED, -1));

        yield return FadeButton(0f);

        Time.timeScale = 1f;

        graphicRaycaster.enabled = false;

        isShowingExplanation = false;
        tutorialCompleted = true;

        gameObject.SetActive(false);

        normalTutorialRunning = false;
    }


    private void ShowTryItYourself(int step)
    {
        if (tryItYourselfImage == null)
        {
            Debug.LogError("No has asignado tryItYourselfImage.");
            return;
        }

        // Buscar la posición del paso dentro de observerSteps.
        int spriteIndex = System.Array.IndexOf(observerSteps, step);

        if (spriteIndex < 0 ||
            tryItYourselfSprites == null ||
            spriteIndex >= tryItYourselfSprites.Length ||
            tryItYourselfSprites[spriteIndex] == null)
        {
            Debug.LogWarning(
                $"No hay sprite Try It Yourself asignado para el paso {step}."
            );
            return;
        }

        // Asignar sprite.
        tryItYourselfImage.sprite = tryItYourselfSprites[spriteIndex];

        // Evitar que intercepte clics.
        tryItYourselfImage.raycastTarget = false;

        // Reiniciar alfa.
        Color color = tryItYourselfImage.color;
        color.a = 1f;
        tryItYourselfImage.color = color;

        // Activar imagen.
        tryItYourselfImage.gameObject.SetActive(true);

        // Iniciar parpadeo.
        if (blinkCoroutine != null)
            StopCoroutine(blinkCoroutine);

        blinkCoroutine = StartCoroutine(BlinkTryItYourself());

        Debug.Log($"Try It Yourself activado para el paso {step}");
    }

    private void HideTryItYourself()
    {
        if (blinkCoroutine != null)
        {
            StopCoroutine(blinkCoroutine);
            blinkCoroutine = null;
        }

        if (tryItYourselfImage != null)
        {
            Color color = tryItYourselfImage.color;
            color.a = 1f;
            tryItYourselfImage.color = color;

            tryItYourselfImage.gameObject.SetActive(false);
        }
    }
    private IEnumerator BlinkTryItYourself()
    {
        while (tryItYourselfImage != null &&
               tryItYourselfImage.gameObject.activeInHierarchy)
        {
            Color color = tryItYourselfImage.color;

            color.a = (Mathf.Sin(
                Time.unscaledTime * blinkSpeed * Mathf.PI * 2f
            ) + 1f) * 0.5f;

            tryItYourselfImage.color = color;

            yield return null;
        }

        blinkCoroutine = null;
    }

    #region ENEMY TUTORIAL

    public void TriggerEnemyTutorial(TroopDefinition troop)
    {
        if (troop == null || enemyTutorialRunning || normalTutorialRunning)
            return;

        // Evitar mostrar varias veces el tutorial del mismo enemigo.
        if (shownEnemyTutorials.Contains(troop))
            return;

        foreach (EnemyTutorial et in enemyTutorials)
        {
            if (et.enemyTroop != troop || et.tutorialSprite == null)
                continue;

            // Mostrar sprite para et.tutorialSprite.
            Debug.Log($"Mostrando tutorial de {troop}");
            shownEnemyTutorials.Add(troop);
            enemyTutorialRunning = true;

            StartCoroutine(EnemyTutorialRoutine(et.tutorialSprite));
            return;
        }
    }

    private IEnumerator EnemyTutorialRoutine(Sprite tutorialSprite)
    {
        float previousTimeScale = Time.timeScale;

        // Preparar el único sprite del enemigo.
        but.image.sprite = tutorialSprite;
        but.interactable = false;
        canContinue = false;

        graphicRaycaster.enabled = true;

        // Mostrar el tutorial.
        SetButtonAlpha(1f);

        Time.timeScale = 0f;

        but.interactable = true;
        canContinue = true;

        // Esperar a que el jugador cierre el tutorial.
        yield return new WaitUntil(() => !canContinue);

        but.interactable = false;

        // Ocultar el tutorial.
        yield return FadeButton(0f);

        graphicRaycaster.enabled = false;

        // Restaurar el tiempo anterior.
        Time.timeScale = previousTimeScale;

        enemyTutorialRunning = false;
    }

    #endregion


    #region VISUALS

    private IEnumerator FadeButton(float to)
    {
        float from = but.image.color.a;
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);

            SetButtonAlpha(Mathf.Lerp(from, to, t));

            yield return null;
        }

        SetButtonAlpha(to);
    }

    private void SetButtonAlpha(float alpha)
    {
        Color color = but.image.color;
        color.a = alpha;
        but.image.color = color;
    }

    #endregion

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }
}
