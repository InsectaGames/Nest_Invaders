
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Shop_slot : ASubject<GameEvent<Shop_item>>
{
    [Header("UI References")]
    [SerializeField] private Button buy_button;
    [SerializeField] private Button use_button;

    [SerializeField] private Image skin;
    [SerializeField] private TMP_Text Skin_name;

    [SerializeField] private TMP_Text price_text;
    [SerializeField] private TMP_Text apply_text;
    [SerializeField] private Decorative_shop_overlay overlay;

    private Animator _anim;
    private Shop_item current_item;

    private void Awake() =>  _anim = this.GetComponent<Animator>();

    public void InitializeSlot(Shop_item item)
    {
        current_item = item;

        if (current_item == null)
        {
            Debug.LogError($"[{gameObject.name}] Shop_item is NULL!");
            return;
        }

        if (skin == null || Skin_name == null || price_text == null)
        {
            Debug.LogError($"[{gameObject.name}] Missing UI references!");
            return;
        }

        Debug.Log($"[{gameObject.name}] Initializing: {item.name}");

        skin.sprite = item.shop_skin_img;
        Skin_name.text = item.skin_name;
        price_text.text = "€ " + item.price.ToString();

        if (PlayerPrefs.GetInt(item.tagItemID) == 1)
            _anim.SetBool("already", true);
        else
            _anim.SetBool("already", false);

        if (PlayerPrefs.GetString(item.character.ToString()) == current_item.tagItemID &&
            current_item.character != Character.NONE)
        {
            _anim.SetBool("already", true);
            apply_text.text = "Unequip";
            apply_text.color = Color.green;
        }
        else
        {
            apply_text.text = "Equip";
            apply_text.color = Color.white;
        }
    }

    public void BuyItem()
    {
        if (current_item == null)
            return;

        Debug.Log("Buying item: " + current_item.tagItemID);

        PlayerPrefs.SetInt(current_item.tagItemID, 1);
        PlayerPrefs.Save();

        overlay.CallOverlay(current_item, this);
    }

    public void CallBoughtAnimation()
    {
        Debug.Log("Ya se ha comprado");
        _anim.SetBool("bought", true);
    }

    //public void OverlaySyncButton() { }

    public void ToggleEquipSkin()
    {
        if(PlayerPrefs.GetString(current_item.character.ToString()) == current_item.tagItemID)
        {
            PlayerPrefs.SetString(current_item.character.ToString(), "none");
            PlayerPrefs.Save();
            Debug.Log("Desequipada");
            apply_text.text = "Equip";
            apply_text.color = Color.white;
        }
        else
        {
            PlayerPrefs.SetString(current_item.character.ToString(), current_item.tagItemID);
            PlayerPrefs.Save();
            Debug.Log("Equipada");
            apply_text.text = "Unequip";
            apply_text.color = Color.green;
        }
    }
}