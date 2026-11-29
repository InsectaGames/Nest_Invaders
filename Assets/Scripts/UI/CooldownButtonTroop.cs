using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class ButtonCooldown : MonoBehaviour, IObserver<GameEvent<int>> , ISubject<GameEvent<int>>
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

    private Animator _anim;

    private List<IObserver<GameEvent<int>>> _observers = new List<IObserver<GameEvent<int>>>();

    private Coroutine notEnoughCoroutine;
    private Coroutine cooldownCoroutine;

    private void Start()
    {
        _anim = GetComponent<Animator>();
        button = this.GetComponent<Button>();

        GameObject.Find("UI_Controller").GetComponent<UITroopsGenerator>().AddObserver(this);

        if (LevelSession.SelectedLevel._tutorial)
            AddObserver(GameObject.FindGameObjectWithTag("tutorial").GetComponent<Tutorial_canvas>());

        GameObject[] _go = GameObject.FindGameObjectsWithTag("Base");

        foreach (var go in _go)
        {
           if(go.GetComponent<BaseSystem>().GetFaction() == Faction.ALLY)
            {
                go.GetComponent<BaseSystem>().AddObserver(this);
                Debug.Log("Me suscribi a: " + go.name);
            }
        }

        cooldownImage.fillAmount = 0f;
        cooldownImage.gameObject.SetActive(false);
    }

    public void OnButtonPressed()
    {
        Debug.Log("ANIMATION EVENT EJECUTADO");

        if (isOnCooldown)
        {
            Debug.Log("BLOQUEADO POR COOLDOWN");
            return;
        }

        StartCoroutine(CooldownCoroutine());
    }

    private IEnumerator CooldownCoroutine()
    {

        Debug.Log("INICIO COOLDOWN");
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
        button.interactable = true;

        _anim.SetBool("pressed", false);

        Debug.Log("FIN COOLDOWN");
    }



    private IEnumerator NotEnoughButtonAnim()
    {
        Color textColor = new Color(1f, 155f / 255f, 155f / 255f);

        troopImg.color = Color.red;
        button.image.color = Color.red;
        cost_text.color = textColor;

        float duration = 0.5f;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);

            troopImg.color = Color.Lerp(Color.red, Color.white, t);
            button.image.color = Color.Lerp(Color.red, Color.white, t);
            cost_text.color = Color.Lerp(textColor, Color.white, t);

            yield return null;
        }

        troopImg.color = Color.white;
        button.image.color = Color.white;
        cost_text.color = Color.white;

        notEnoughCoroutine = null;
    }


    public void PlayPressedAnimation()
    {
        if (isOnCooldown)
            return;

        _anim.SetBool("pressed", true);
    }


    public void StartNotEnough()
    {
        // Evitamos que el estado pressed interfiera con el feedback rojo.
        if (_anim != null)
            _anim.SetBool("pressed", false);

        // Si ya existe una animación roja, la reiniciamos.
        if (notEnoughCoroutine != null)
            StopCoroutine(notEnoughCoroutine);

        notEnoughCoroutine = StartCoroutine(NotEnoughButtonAnim());
    }


    private void StartCooldown()
    {
        if (isOnCooldown)
            return;

        cooldownCoroutine = StartCoroutine(CooldownCoroutine());
    }

    public void UpdateObserver(GameEvent<int> data)
    {
        Debug.Log("EVENTO RECIBIDO: " + data.logicEvent);

        if (data.data != buttonID)
            return;

        // CASO 1: NO HAY RECURSOS
        if (data.logicEvent == LogicEvent.NOT_ENOUGH_RESOURCES)
        {
            Debug.Log("RECURSOS INSUFICIENTES");

            cooldownImage.fillAmount = 0f;

            // Feedback visual rojo.
            StartNotEnough();

            return;
        }

        // CASO 2: TROPA CREADA CORRECTAMENTE
        if (data.logicEvent == LogicEvent.TROOP_PLACED)
        {
            // Tutorial: solo avanzar si la tropa se ha creado.
            if (LevelSession.SelectedLevel._tutorial && data.data == 1)
            {
                UpdateObservers(
                    new GameEvent<int>(LogicEvent.TUTORIAL_INCREMENT, 0)
                );
            }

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

            // Animación de pulsación correcta.
            PlayPressedAnimation();

            // Cooldown únicamente tras crear la tropa.
            StartCooldown();
        }
    }


    #region OBSERVER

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
}