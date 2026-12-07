
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Tutorial_canvas : MonoBehaviour, IObserver<GameEvent<int>>
{
    [Header("Tutorial")]
    [SerializeField] public Sprite[] tutorial_but_sprites;
    [SerializeField] public Button but;
    [SerializeField] public Button skip_but;

    [Header("Canvas")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;
    [SerializeField] private TMP_Text skip_text;

    [Header("Timing")]
    [SerializeField] private float initialDelay = 2f;
    [SerializeField] private float stepDelay = 0.15f;
    [SerializeField] private float fadeDuration = 0.5f;

    private int tutorialSteps;
    private bool skipTutorial = false;
    private bool canContinue;
    private bool waitingForEvent;

    // Pasos que dependen de otro botón del juego.
    private readonly int[] observerSteps = { 4 ,6};
    private int observerEventsReceived;
    private const int MAX_OBSERVER_EVENTS = 2;


  


    public void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent != LogicEvent.TUTORIAL_INCREMENT)
            return;

        if (!waitingForEvent)
            return;

        if (observerEventsReceived >= MAX_OBSERVER_EVENTS)
            return;

        observerEventsReceived++;

        tutorialSteps++;
        waitingForEvent = false;

        Debug.Log($"Tutorial Observer: {observerEventsReceived}/{MAX_OBSERVER_EVENTS}");
    }

    public void OnTutorialButtonPressed()
    {
        if (!canContinue)
            return;

        canContinue = false;

        // Comprobar si el paso actual depende de un evento externo.
        if (System.Array.IndexOf(observerSteps, tutorialSteps) >= 0)
        {
            waitingForEvent = true;
        }
        else
        {
            tutorialSteps++;
        }
    }


    public void OnSkipButtonPressed()
    {
        skipTutorial = true;
    }

    void Start()
    {
        gameObject.SetActive(LevelSession.SelectedLevel._tutorial);

        if (!LevelSession.SelectedLevel._tutorial)
            return;

        Color color = but.image.color;
        color.a = 0f;
        but.image.color = color;
        skip_but.image.color = color;

        skip_but.interactable = false;
        but.interactable = false;
        graphicRaycaster.enabled = false;

        StartCoroutine(TutorialRoutine());
    }


    IEnumerator FinalFadeButtonTutorial()
    {
        float elapsed = 0f;
        Color color = but.image.color;
        Time.timeScale = 1f;


        // FADE OUT.
        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            color.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            but.image.color = color;
            skip_text.color = color;
            skip_but.image.color = color;

            yield return null;
        }

        graphicRaycaster.enabled = false;
        but.interactable = false;
        skip_but.interactable = false;


    }

    IEnumerator TutorialRoutine()
    {
        yield return new WaitForSecondsRealtime(initialDelay);

        while (tutorialSteps < tutorial_but_sprites.Length && !skipTutorial)
        {
            // El juego se pausa al comenzar cada explicación.
           

            yield return new WaitForSecondsRealtime(stepDelay);
            Time.timeScale = 0f;

            // Preparar nuevo sprite.
            but.image.sprite = tutorial_but_sprites[tutorialSteps];

            Debug.Log("Nuevo sprite de turotial" + tutorial_but_sprites[tutorialSteps].name);

            Color color = but.image.color;
            color.a = 0f;
            but.image.color = color;
            skip_text.color = color;
            skip_but.image.color = color;


            // Activar interacción.
            graphicRaycaster.enabled = true;
            

            // FADE IN.
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
                but.image.color = color;
                skip_but.image.color = color;
                skip_text.color = color;

                yield return null;
            }
            
            but.interactable = true;
            skip_but.interactable = true;

            color.a = 1f;
            but.image.color = color;

            canContinue = true;

            // Esperar pulsación.
            yield return new WaitUntil(() => !canContinue || skipTutorial);

            but.interactable = false;
            skip_but.interactable = false;

            if (skipTutorial)
            {
                StartCoroutine(FinalFadeButtonTutorial());
                break;
            }
                

            // FADE OUT.
            elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                color.a = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
                but.image.color = color;
                skip_text.color = color;
                skip_but.image.color = color;

                yield return null;
            }

            color.a = 0f;
            but.image.color = color;
            skip_but.image.color= color;

            // Desactivar interacción.
            graphicRaycaster.enabled = false;

            // Reanudar juego entre explicaciones.
            Time.timeScale = 1f;

            // Si depende de un evento externo, esperar a que ocurra.
            if (waitingForEvent)
            {
                yield return new WaitUntil(() => !waitingForEvent);

                yield return new WaitForSeconds(3f);
            }
            else
            {
                yield return new WaitForSeconds(stepDelay);
            }
        }


        if (skipTutorial)
            yield break;

        // Finalizar tutorial.
        Time.timeScale = 1f;
        graphicRaycaster.enabled = false;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }
}