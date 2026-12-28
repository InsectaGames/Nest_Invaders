
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Tutorial_canvas : MonoBehaviour
{
    [Header("Tutorial")]
    [SerializeField] public Sprite[] tutorial_but_sprites;
    [SerializeField] public Button but;

    [Header("Canvas")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;

    [Header("Timing")]
    [SerializeField] private float initialDelay = 2.5f;
    [SerializeField] private float fadeDuration = 0.5f;

    private int tutorialSteps;

    private bool canContinue;

    public void OnTutorialButtonPressed()
    {
        if (!canContinue)
            return;

        canContinue = false;
        tutorialSteps++;
    }

 
    private void Start()
    {
        gameObject.SetActive(LevelSession.SelectedLevel._tutorial);

        if (!LevelSession.SelectedLevel._tutorial)
            return;

        Color color = but.image.color;
        color.a = 0f;

        but.image.color = color;
        but.interactable = false;

        graphicRaycaster.enabled = false;

        StartCoroutine(TutorialRoutine());
    }

    private IEnumerator FinalFadeButtonTutorial()
    {
        float elapsed = 0f;
        Color color = but.image.color;

        Time.timeScale = 1f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            color.a = Mathf.Lerp(color.a, 0f, elapsed / fadeDuration);

            but.image.color = color;


            yield return null;
        }

        color.a = 0f;

        but.image.color = color;
        graphicRaycaster.enabled = false;
        but.interactable = false;
        canContinue = false;

        gameObject.SetActive(false);
    }

    private IEnumerator TutorialRoutine()
    {
        yield return new WaitForSecondsRealtime(initialDelay);
        
        
            float elapsed = 0f;
            but.image.sprite = tutorial_but_sprites[tutorialSteps];
            Color color = but.image.color;
            color.a = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                color.a = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);

                but.image.color = color;

                yield return null;
            }

            but.image.color = color;


            graphicRaycaster.enabled = true;

        while (tutorialSteps < tutorial_but_sprites.Length)
        {
            // Pausar juego.
            Time.timeScale = 0f;

            // Preparar sprite.
            but.image.sprite = tutorial_but_sprites[tutorialSteps];       

            color.a = 1f;

            but.image.color = color;

            but.interactable = true;


            canContinue = true;

            // Esperar pulsación o Skip.
            yield return new WaitUntil(() => !canContinue);

            but.interactable = false;

            color.a = 0f;

               but.image.color = color;
           //   skip_text.color = color;
           //   skip_but.image.color = color;
        }

        // Finalizar tutorial.
        Time.timeScale = 1f;
        
        StartCoroutine(FinalFadeButtonTutorial());

    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }
}