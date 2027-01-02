using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class ButtonCooldown : MonoBehaviour, IObserver<GameEvent<int>>, IObserver<GameEvent<ATroop>>, ISubject<GameEvent<int>>
{
    [Header("Configuración")]
    [SerializeField] private Button button;
    [SerializeField] private Image cooldownImage;

    [SerializeField] private Image troopImg;
    [SerializeField] private TMP_Text cost_text;

    [SerializeField] private float cooldownTime = 3f;
    [SerializeField] private int buttonID;

    private bool isOnCooldown = false;
    public bool OnCoolDown => isOnCooldown;
    public int ButtonID => buttonID;

    private TroopDefinition troopDefinition;
    private TroopPoolManager troopPoolManager;
    private string originalCost;

    private float originalCostFontSize;
    private bool costFontSizeCached = false;

    private Animator _anim;

    private List<IObserver<GameEvent<int>>> _observers = new List<IObserver<GameEvent<int>>>();

    private Coroutine cooldownCoroutine;
    private Coroutine notEnoughCoroutine;

    private TutorialEvent tutorialEvent;



    private void Start()
    {
        _anim = this.GetComponent<Animator>();
        button = this.GetComponent<Button>();
        tutorialEvent = GetComponent<TutorialEvent>();

        // GameObject.Find("UI_Controller").GetComponent<UITroopsGenerator>().AddObserver(this);

        GameObject[] _go = GameObject.FindGameObjectsWithTag("Base");

        foreach (var go in _go)
        {
            if (go.GetComponent<BaseSystem>().GetFaction() == Faction.ALLY)
            {
                go.GetComponent<BaseSystem>().AddObserver(this);
                Debug.Log("Me suscribi a: " + go.name);
            }
        }

        cooldownImage.fillAmount = 0f;
        cooldownImage.gameObject.SetActive(false);
    }

    public void Configure(TroopDefinition definition, TroopPoolManager poolManager)
    {
        if (troopPoolManager != null)
            troopPoolManager.RemoveObserver(this);

        troopDefinition = definition;
        troopPoolManager = poolManager;

        if (troopDefinition == null)
            return;

        originalCost = troopDefinition.recursos != null && troopDefinition.recursos.Length > 0 ? troopDefinition.recursos[0].cantidad.ToString() : "0";

        if (cost_text != null && !costFontSizeCached)
        {
            originalCostFontSize = cost_text.fontSize;
            costFontSizeCached = true;
        }

        if (troopPoolManager != null)
            troopPoolManager.AddObserver(this);

        RefreshPopulationState();
    }

    private void RefreshPopulationState()
    {
        if (troopDefinition == null || cost_text == null)
            return;

        bool isMax = troopPoolManager != null && troopPoolManager.GetTroopCount(troopDefinition.type, Faction.ALLY) >= troopDefinition.MaxActiveTroops;

        cost_text.text = isMax ? "MAX" : originalCost;
    }

    public void OnButtonPressed()
    {
        Debug.Log("ANIMATION EVENT EJECUTADO");

        if (isOnCooldown)
            return;

        cooldownCoroutine = StartCoroutine(CooldownCoroutine());
    }

    private IEnumerator CooldownCoroutine()
    {
        isOnCooldown = true;
        button.interactable = false;

        cooldownImage.gameObject.SetActive(true);

        float elapsedTime = 0f;

        while (elapsedTime < cooldownTime)
        {
            elapsedTime += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsedTime / cooldownTime);

            cooldownImage.fillAmount = 1f - progress;

            yield return null;
        }

        cooldownImage.fillAmount = 0f;
        cooldownImage.gameObject.SetActive(false);

        isOnCooldown = false;

        RefreshButtonState();


        _anim.SetBool("pressed", false);

        cooldownCoroutine = null;

        Debug.Log("FIN COOLDOWN");
    }

    public void StartCooldown()
    {
        if (isOnCooldown)
            return;

        if (cooldownCoroutine != null)
            StopCoroutine(cooldownCoroutine);

        cooldownCoroutine = StartCoroutine(CooldownCoroutine());
    }

    private IEnumerator NotEnoughButtonAnim()
    {
        Color text_color = new Color(1f, (float)(155f / 255f), (float)(155f / 255f));

        troopImg.color = Color.red;
        button.image.color = Color.red;
        cost_text.color = text_color;

        float duration = 0.5f;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            troopImg.color = Color.Lerp(Color.red, Color.white, elapsedTime / duration);
            button.image.color = Color.Lerp(Color.red, Color.white, elapsedTime / duration);
            cost_text.color = Color.Lerp(text_color, Color.white, elapsedTime / duration);

            yield return null;
        }

        troopImg.color = Color.white;
        button.image.color = Color.white;
        cost_text.color = Color.white;
        RefreshButtonState();
        yield return null;
        notEnoughCoroutine = null;
    }

    public void RefreshButtonState()
    {
        if (button == null)
            return;

        // Si el tutorial está realmente en marcha,
        // tiene prioridad sobre el cooldown.
        if (tutorialEvent != null && tutorialEvent.IsTutorialControlled)
        {
            button.interactable =
                tutorialEvent.CanInteractDuringTutorial && !isOnCooldown;

            return;
        }

        // Gameplay normal o tutorial finalizado.
        button.interactable = !isOnCooldown;
    }

    public void StartNotEnough()
    {
        _anim.SetBool("pressed", false);

        if (notEnoughCoroutine != null)
            StopCoroutine(notEnoughCoroutine);

        notEnoughCoroutine = StartCoroutine(NotEnoughButtonAnim());
    }

    public void PressSucess()
    {
        PlayPressedAnimation();
        StartCooldown();
    }

    private void PlayPressedAnimation()
    {
        if (_anim == null)
            _anim = GetComponent<Animator>();

        if (_anim != null)
        {
            Debug.Log("ACTIVANDO ANIMACIÓN PRESSED");
            _anim.SetBool("pressed", true);
        }
        else
        {
            Debug.LogError("No se encuentra el Animator en el botón", this);
        }
    }


    private void OnDisable()
    {
        if (cooldownCoroutine != null)
        {
            StopCoroutine(cooldownCoroutine);
            cooldownCoroutine = null;
        }

        isOnCooldown = false;

        if (cooldownImage != null)
        {
            cooldownImage.fillAmount = 0f;
            cooldownImage.gameObject.SetActive(false);
        }

        if (troopPoolManager != null)
            troopPoolManager.RemoveObserver(this);

        if (button != null)
            button.interactable = true;
    }

    private void OnDestroy()
    {
        if (troopPoolManager != null)
            troopPoolManager.RemoveObserver(this);
    }

    /*
        if (data.logicEvent == LogicEvent.NOT_ENOUGH_RESOURCES)
        {
            Debug.Log("Error");
            cooldownImage.fillAmount = 0f;

            // StartNotEnough();
            return;
        }

        if (data.logicEvent == LogicEvent.TROOP_PLACED)
        {
            switch (data.data)
            {
                case 0:
                    cooldownTime = 2f;
                    break;

                case 1:
                    cooldownTime = 3.5f;
                    break;

                case 2:
                    cooldownTime = 2.5f;
                    break;

                case 3:
                    cooldownTime = 4f;
                    break;
            }

            //_anim.ResetTrigger("not_enough_resources");
            PlayPressedAnimation();
        }
    }
    */

    #region OBSERVER - SUJETO

    public void AddObserver(IObserver<GameEvent<int>> obs)
    {
        _observers.Add(obs);
    }

    public void RemoveObserver(IObserver<GameEvent<int>> obs)
    {
        _observers.Remove(obs);
    }

    public void UpdateObservers(GameEvent<int> data)
    {
        foreach (var obs in _observers)
        {
            obs.UpdateObserver(data);
        }
    }

    #endregion

    #region OBSERVER - OBSERVADOR

    public void UpdateObserver(GameEvent<int> data)
    {
        Debug.Log("EVENTO RECIBIDO: " + data.logicEvent);

        // Solo se reacciona si el ID coincide con el botón.
        if (data.data != buttonID)
            return;
    }

    public void UpdateObserver(GameEvent<ATroop> data)
    {
        if (data.data == null || troopDefinition == null)
            return;

        if (data.data.GetDefinition() == null || data.data.GetDefinition().type != troopDefinition.type || data.data.GetFaction() != Faction.ALLY)
            return;

        RefreshPopulationState();
    }

    #endregion
}