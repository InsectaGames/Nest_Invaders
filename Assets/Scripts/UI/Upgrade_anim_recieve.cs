using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Upgrade_anim_recieve : MonoBehaviour , IObserver <GameEvent<int>>
{


    Animator _anim;


    [SerializeField] private Button but;
    [SerializeField] private int ButtonID;
    [SerializeField] private int localLevel = 0;

    [SerializeField] private Image but_cost_img;
    [SerializeField] private Sprite[] costs_img;
    [SerializeField] private TMP_Text lvl_text;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _anim = GetComponent<Animator>();


        AllyBase[] bases = FindObjectsByType<AllyBase>(FindObjectsSortMode.InstanceID);
        but = this.GetComponent<Button>();

        foreach(AllyBase aB in bases)
            aB.AddObserver(this);
    }


    public void UpdateUIValors()
    {

        if (localLevel >= 3)
        {
            lvl_text.text = "Level " + localLevel;
            but_cost_img.gameObject.SetActive(false);
            but.interactable = false;


        }
        else
        {
            Debug.Log("but_cost_img: " + but_cost_img);
            Debug.Log("costs_img: " + costs_img);
            Debug.Log("localLevel: " + localLevel);
            Debug.Log("Array length: " + costs_img.Length);

            Debug.Log("Sprite seleccionado: " + costs_img[localLevel]);
            but_cost_img.sprite = costs_img[localLevel];
            lvl_text.text = "Level " + localLevel;

        }

    }


    public void OnButtonUIUpgradeCallback()
    {


        UpdateUIValors();

    }
    


    public void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent != LogicEvent.NOT_ENOUGH_RESOURCES_UPGRADE && data.logicEvent != LogicEvent.UPGRADE_TROOP_REQUEST)
            return;

        if (data.data != ButtonID)
            return;


        if(data.logicEvent == LogicEvent.UPGRADE_TROOP_REQUEST)
        {

            localLevel++;
            _anim.SetTrigger("upgrade");

        }
        else if(data.logicEvent == LogicEvent.NOT_ENOUGH_RESOURCES_UPGRADE)
        {

            _anim.SetTrigger("not");


        }


    }

}
