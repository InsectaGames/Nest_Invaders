using UnityEngine;
using UnityEngine.UI;

public class Decorative_shop_overlay : MonoBehaviour
{ 


    [SerializeField] private Image skin_highlight;

    [SerializeField] private Animator _anim;

    private Shop_slot current_slot;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _anim = this.GetComponent<Animator>();
   
    }

    public void CallOverlay(Shop_item data, Shop_slot slot)
    {
        if (data == null || data.tagItemID == null)
        {
            Debug.LogError("[OVERLAY] Data es null");
            return;
        }

        current_slot = slot;

        Debug.Log("[OVERLAY] Slot recibido: " + current_slot.name);

        skin_highlight.sprite = data.shop_skin_img;

        _anim.ResetTrigger("back");
        _anim.SetBool("item_bought", true);
    }

    public void ConfirmBought()
    {
        Debug.Log("[OVERLAY] Se ha pulsado ConfirmBought");

        if (current_slot == null)
        {
            Debug.LogError("[OVERLAY] current_slot es NULL");
            return;
        }

        Debug.Log("[OVERLAY] Enviando animación a: " + current_slot.name);


        HideOverlay();

        current_slot.CallBoughtAnimation();
    }

  

    public void HideOverlay()
    {


        _anim.SetBool("item_bought", false);
        _anim.SetTrigger("back");
        
    }

}
