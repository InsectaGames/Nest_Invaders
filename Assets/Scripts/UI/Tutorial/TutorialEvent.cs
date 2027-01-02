using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TutorialEvent : ASubject<GameEvent<int>>, IObserver<GameEvent<int>>
{
    [Header("Button")]
    [SerializeField] public Button button;

    [SerializeField] private int TutorialStep;

    [Header("Highlight")]
    [SerializeField] private Color highlightColor = Color.green;
    [SerializeField] private float blinkSpeed = 2f;

    private bool originalInteractable;
    private bool forcedByTutorial;
    private bool isOnEvent;
    private Graphic targetGraphic;
    private Color originalColor;

    private bool eventCompleted;


    private Coroutine highlightCoroutine;


    private ButtonCooldown buttonCooldown;

    public bool IsTutorialControlled => tutorialStarted && !TutorialFinished;

    public bool CanInteractDuringTutorial =>
    IsTutorialControlled && forcedByTutorial && !eventCompleted;

    private bool tutorialStarted;

    public bool TutorialFinished { get; private set; }

    public bool EventCompleted => eventCompleted;

    private void Start()
    {

        buttonCooldown = GetComponent<ButtonCooldown>();

        if (button == null)
            button = GetComponent<Button>();

        if (button == null)
        {
            Debug.LogError("TutorialEvent necesita un Button.", this);
            enabled = false;
            return;
        }

        // Guardar configuración original
        originalInteractable = button.interactable;


        if (LevelSession.SelectedLevel != null &&
    LevelSession.SelectedLevel._tutorial)
        {
            tutorialStarted = true;
            button.interactable = false;
        }

        targetGraphic = button.targetGraphic != null ? button.targetGraphic : button.image;

        if (targetGraphic != null)
            originalColor = targetGraphic.color;

        // Añadir nuestro evento sin eliminar los OnClick existentes.
        button.onClick.AddListener(OnButtonTriedIncrement);
    }

    // Se ejecuta cuando el jugador pulsa este botón.
    // El resto de funciones normales del Button siguen funcionando.
    public void OnButtonTriedIncrement()
    {
        if (!forcedByTutorial)
            return;

        forcedByTutorial = false;
        eventCompleted = true;

        button.interactable = false;

        StopHighlight();

        // Actualizar el estado según el cooldown.
        if (buttonCooldown != null)
            buttonCooldown.RefreshButtonState();

        UpdateObservers(new GameEvent<int>(
            LogicEvent.TUTORIAL_INCREMENT,
            TutorialStep
        ));
    }

    public void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent == LogicEvent.TUTORIAL_FINISHED)
        {
            tutorialStarted = false;
            TutorialFinished = true;
            forcedByTutorial = false;

            StopHighlight();

            if (buttonCooldown != null)
                buttonCooldown.RefreshButtonState();
            else
                button.interactable = originalInteractable;

            return;
        }

        if (data.logicEvent != LogicEvent.TUTORIAL_STEP_CHANGED)
            return;

        // -1 significa que ningún botón está siendo forzado.
        if (data.data == -1)
        {
            RestoreButton();
            return;
        }

        // Desde este momento, el tutorial controla todos los botones.
        tutorialStarted = true;

        if (data.data == TutorialStep)
        {
            EnableTutorialForced();
        }
        else
        {
            DisableTutorialForced();
        }
    }

    private void EnableTutorialForced()
    {
        if (eventCompleted)
        {
            button.interactable = false;
            return;
        }

        tutorialStarted = true;
        forcedByTutorial = true;

        if (buttonCooldown != null)
            buttonCooldown.RefreshButtonState();
        else
            button.interactable = true;

        StopHighlight();

        highlightCoroutine = StartCoroutine(HighlightButton());
    }

    private void DisableTutorialForced()
    {
        forcedByTutorial = false;

        button.interactable = false;

        StopHighlight();
    }

    private void RestoreButton()
    {
        forcedByTutorial = false;

        StopHighlight();

        if (tutorialStarted && !TutorialFinished)
        {
            button.interactable = false;
            return;
        }

        button.interactable = originalInteractable;
    }
    private void StopHighlight()
    {
        if (highlightCoroutine != null)
        {
            StopCoroutine(highlightCoroutine);
            highlightCoroutine = null;
        }

        if (targetGraphic != null)
            targetGraphic.color = originalColor;
    }

    // Parpadeo continuo entre el color original y verde.
    private IEnumerator HighlightButton()
    {

        while (forcedByTutorial)
        {
            float pulse = (Mathf.Sin(
                Time.unscaledTime * blinkSpeed * Mathf.PI * 2f
            ) + 1f) * 0.5f;

            if (targetGraphic != null)
            {
                targetGraphic.color = Color.Lerp(originalColor, highlightColor, pulse);
            }

            yield return null;
        }

        if (targetGraphic != null)
            targetGraphic.color = originalColor;

        highlightCoroutine = null;
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(OnButtonTriedIncrement);

        StopHighlight();

        if (button != null)
            button.interactable = originalInteractable;
    }
}