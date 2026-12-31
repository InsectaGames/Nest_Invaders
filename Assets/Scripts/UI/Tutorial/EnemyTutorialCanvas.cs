using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public struct EnemyTutorial
{
    public TroopDefinition enemyTroop;
    public Sprite tutorialSprite;
    public EnemyTextData enemyTextData;


    

    public void SetInfo(EnemyTextData info)
    {
        enemyTextData = info;
    }
}

public class EnemyTutorialCanvas : MonoBehaviour
{


    Animator _anim;
    [SerializeField] public Button but_continue;
    [SerializeField] public Image enemy_sprite;

    [SerializeField] public EnemyParser eP;
    [SerializeField] public EnemyTutorial[] enemyTutorials;

    private bool normalTutorialRunning;
    private bool enemyTutorialRunning;
    private bool canContinue;

    public bool IsTutorialRunning => enemyTutorialRunning;

    [Header("Canvas")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;

    private readonly HashSet<TroopDefinition> shownEnemyTutorials = new();


    void Start()
    {
        _anim = GetComponent<Animator>();
        eP = GetComponent<EnemyParser>();
        graphicRaycaster.enabled = false;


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

            EnemyTextData etd = eP.GetEnemy(troop.name);

            et.SetInfo(etd);

            enemyTutorialRunning = true;

            StartCoroutine(EnemyTutorialRoutine(et.tutorialSprite));
            return;
        }
    }

    private IEnumerator EnemyTutorialRoutine(Sprite tutorialSprite)
    {
        float previousTimeScale = Time.timeScale;

        // Preparar el único sprite del enemigo.
        enemy_sprite.sprite = tutorialSprite;
        but_continue.interactable = false;
        canContinue = false;

        graphicRaycaster.enabled = true;

        // Mostrar el tutorial. CON ANIMACION
        // SetButtonAlpha(1f);

        Time.timeScale = 0f;

        but_continue.interactable = true;
        canContinue = true;

        // Esperar a que el jugador cierre el tutorial.
        yield return new WaitUntil(() => !canContinue);

        but_continue.interactable = false;

        // Ocultar el tutorial.
        // yield return FadeButton(0f);

        graphicRaycaster.enabled = false;

        // Restaurar el tiempo anterior.
        Time.timeScale = previousTimeScale;

        enemyTutorialRunning = false;
    }

    #endregion
}
