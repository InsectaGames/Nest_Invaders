using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BehaviourAPI.Core;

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
    private Animator _anim;

    [Header("UI References")]
    [SerializeField] public Button but_continue;
    [SerializeField] public Image enemy_sprite;
    [SerializeField] private TMP_Text enemy_name;
    [SerializeField] private TMP_Text enemy_description;
    [SerializeField] private TMP_Text ned_text;

    [Header("Parser")]
    [SerializeField] public EnemyParser eP;

    [Header("Enemy Tutorials")]
    [SerializeField] public EnemyTutorial[] enemyTutorials;

    private bool normalTutorialRunning;
    private bool enemyTutorialRunning;

    private bool animationFinished;
    private bool continueRequested;
    public bool IsTutorialRunning => enemyTutorialRunning;

    [Header("Canvas")]
    [SerializeField] private GraphicRaycaster graphicRaycaster;

    private readonly HashSet<TroopDefinition> shownEnemyTutorials = new();

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        eP = GetComponent<EnemyParser>();

        if (_anim == null)
            Debug.LogError("No se encuentra Animator.");

        if (eP == null)
            Debug.LogError("No se encuentra EnemyParser.");

        if (graphicRaycaster != null)
            graphicRaycaster.enabled = false;
    }

    private void Start()
    {
        _anim.updateMode = AnimatorUpdateMode.UnscaledTime;

        but_continue.onClick.AddListener(ContinueTutorial);
        but_continue.interactable = false;
    }

    #region ENEMY TUTORIAL

    public void TriggerEnemyTutorial(TroopDefinition troop)
    {
        if(LevelSession.SelectedLevel._debug)
            return;
        
        if (troop == null || enemyTutorialRunning || normalTutorialRunning)
            return;

        if (shownEnemyTutorials.Contains(troop))
            return;

        for (int i = 0; i < enemyTutorials.Length; i++)
        {
            EnemyTutorial et = enemyTutorials[i];

            if (et.enemyTroop != troop || et.tutorialSprite == null)
                continue;

            Debug.Log($"Mostrando tutorial de {troop}");

            // Obtener información del parser.
            EnemyTextData etd = eP.GetEnemy(troop.NameTroop);

            Debug.Log($"[EnemyTutorial] Nombre: {etd.nameTroop} | IsBoss: {etd.isBoss} | Tropa: {troop.NameTroop}");

            // Actualizar el elemento original del array.
            enemyTutorials[i].SetInfo(etd);

            shownEnemyTutorials.Add(troop);

            // Preparar la información visual.
            enemy_sprite.sprite = et.tutorialSprite;
            enemy_name.text = etd.nameTroop;
            enemy_description.text = etd.description;

            enemyTutorialRunning = true;

            StartCoroutine(EnemyTutorialRoutine(etd.isBoss));

            return;
        }
    }

    private IEnumerator EnemyTutorialRoutine(bool isBoss)
    {
        if (!isBoss)
            yield return new WaitForSeconds(1f);

        float previousTimeScale = Time.timeScale;

        animationFinished = false;
        continueRequested = false;

        but_continue.interactable = false;
        graphicRaycaster.enabled = true;

        Time.timeScale = 0f;

        Debug.Log($"[EnemyTutorial] Lanzando animación. Boss: {isBoss}");

        // Limpiar el trigger contrario para evitar conflictos.
        _anim.ResetTrigger("enemy_shown");
        _anim.ResetTrigger("boss_shown");

        if (isBoss)
            _anim.SetTrigger("boss_shown");
        else
            _anim.SetTrigger("enemy_shown");

        yield return new WaitUntil(() => animationFinished);

        yield return new WaitUntil(() => continueRequested);

        but_continue.interactable = false;
        graphicRaycaster.enabled = false;

        Time.timeScale = previousTimeScale;

        enemyTutorialRunning = false;

        // Desactivar visuales 
        but_continue.gameObject.SetActive(false);
        enemy_sprite.gameObject.SetActive(false);
        enemy_name.gameObject.SetActive(false);
        enemy_description.gameObject.SetActive(false);
        ned_text.gameObject.SetActive(false);
    }

    public void ContinueTutorial()
    {
        if (!animationFinished || continueRequested)
            return;

        continueRequested = true;
        but_continue.interactable = false;
    }

    public void OnTutorialAnimationFinished()
    {
        animationFinished = true;
        but_continue.interactable = true;
    }

    #endregion
}