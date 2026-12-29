using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public struct EnemyTutorial
{
    public TroopDefinition enemyTroop;
    public Sprite tutorialSprite;
}

public class Tutorial_canvas : MonoBehaviour
{
    [Header("Tutorial")]
    [SerializeField] public Sprite[] tutorial_but_sprites;
    [SerializeField] public EnemyTutorial[] enemyTutorials;
    [SerializeField] public Button but;

    [Header("Canvas")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;

    [Header("Timing")]
    [SerializeField] private float initialDelay = 2.5f;
    [SerializeField] private float fadeDuration = 0.5f;

    private int tutorialSteps;
    private bool canContinue;

    private bool normalTutorialRunning;
    private bool enemyTutorialRunning;

    private readonly HashSet<TroopDefinition> shownEnemyTutorials = new();

    private void Start()
    {
        Color color = but.image.color;
        color.a = 0f;

        but.image.color = color;
        but.interactable = false;

        graphicRaycaster.enabled = false;

        // El tutorial normal y el de enemigos son independientes.
        if (LevelSession.SelectedLevel != null && LevelSession.SelectedLevel._tutorial)
        {
            StartCoroutine(TutorialRoutine());
        }
    }

    public void OnTutorialButtonPressed()
    {
        if (!canContinue)
            return;

        canContinue = false;

        if(!enemyTutorialRunning)
            tutorialSteps++;
    }

    #region ENEMY TUTORIAL

    public void TriggerEnemyTutorial(TroopDefinition troop)
    {
        if (troop == null || enemyTutorialRunning || normalTutorialRunning)
            return;

        // Evitar mostrar varias veces el tutorial del mismo enemigo.
        if (shownEnemyTutorials.Contains(troop))
            return;

        foreach(EnemyTutorial et in enemyTutorials)
        {
            if (et.enemyTroop != troop || et.tutorialSprite == null)
                continue;

            // Mostrar sprite para et.tutorialSprite.
            Debug.Log($"Mostrando tutorial de { troop }");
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
        yield return FadeButton(0f, 1f);

        Time.timeScale = 0f;

        but.interactable = true;
        canContinue = true;

        // Esperar a que el jugador cierre el tutorial.
        yield return new WaitUntil(() => !canContinue);

        but.interactable = false;

        // Ocultar el tutorial.
        yield return FadeButton(1f, 0f);

        graphicRaycaster.enabled = false;

        // Restaurar el tiempo anterior.
        Time.timeScale = previousTimeScale;

        enemyTutorialRunning = false;
    }

    #endregion

    #region NORMAL TUTORIAL

   private IEnumerator TutorialRoutine()
    {
        normalTutorialRunning = true;

        if (tutorial_but_sprites == null || tutorial_but_sprites.Length == 0)
        {
            normalTutorialRunning = false;
            yield break;
        }

        yield return new WaitForSecondsRealtime(initialDelay);

        graphicRaycaster.enabled = true;

        but.image.sprite = tutorial_but_sprites[tutorialSteps];

        yield return FadeButton(0f, 1f);

        while (tutorialSteps < tutorial_but_sprites.Length)
        {
            Time.timeScale = 0f;

            but.image.sprite = tutorial_but_sprites[tutorialSteps];

            SetButtonAlpha(1f);
            but.interactable = true;

            canContinue = true;

            yield return new WaitUntil(() => !canContinue);

            but.interactable = false;

            yield return FadeButton(1f, 0f);
        }

        Time.timeScale = 1f;

        graphicRaycaster.enabled = false;

        normalTutorialRunning = false;
    }

    #endregion

    #region VISUALS

    private IEnumerator FadeButton(float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
            SetButtonAlpha(alpha);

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

    private void OnDisable()
    {
        Time.timeScale = 1f;
    }

    #endregion
}