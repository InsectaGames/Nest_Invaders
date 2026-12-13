using UnityEngine;

public enum ProySkin
{
    None,
    PARTY_HAT
}

public class ProyectileSkin : MonoBehaviour
{

    private SpriteRenderer spr;
   [SerializeField] private Sprite[] sprites;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        spr = this.GetComponent<SpriteRenderer>();

        int select = 0;

        switch (PlayerPrefs.GetString(Character.RANGED_SKIN.ToString())) {

            case "1_party_hat_ranged":
                select = 1;
                break;

            default:
                select = 0;
                break;
        
        
        }


        

        spr.sprite = sprites[select];
    }

  
}
