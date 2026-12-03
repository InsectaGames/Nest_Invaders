using UnityEngine;


public enum Character
{
    NONE,
    GATHERER_SKIN,
    MELEE_SKIN,
    RANGED_SKIN,
    TANK_SKIN
}

[CreateAssetMenu(fileName = "Shop", menuName = "Scriptable Objects/Shop_item")]

public class Shop_item : ScriptableObject
{       
    [SerializeField] public string tagItemID;
    [SerializeField] public Character character;
    [SerializeField] public Sprite shop_skin_img;
    [SerializeField] public string skin_name;
    [SerializeField] public float price;



}