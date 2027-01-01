using BehaviourAPI.UnityToolkit;
using UnityEngine;

[CreateAssetMenu(fileName = "TroopDefinition", menuName = "Scriptable Objects/TroopDefinition")]
public class TroopDefinition : ScriptableObject
{
    [Header("General")]
    public int ID;
    public string NameTroop;
    public TroopType type;
    
    [Tooltip("Comportamiento que ejecutará la tropa. Si es none, utilizará su propio tipo.")]
    public TroopType behaviourType = TroopType.NONE;

    [Header("Stats")]
    public int maxHealth;
    public float speed;
    public int strength;
    public int attackReach;

    [Header("Cobwebs")]
    public bool canDropCobwebs = false;
    public int chanceToDropWebs = 0;
    public int chanceToDropMore = 0;

    [Header("Recursos")]
    public ResourceSlot[] recursos;  // <Resource, int>  ==== ResourceInventory   Cost[] cost;
    public ResourceSlot[] capacity;  // <Resource, int>
    public int GatheringLevel = 0;
    [Header("Límite de tropas")]
    [SerializeField] private int maxActiveTroops = 10;

    public int MaxActiveTroops => maxActiveTroops;

    [Header("First appears")]
    [SerializeField] private LevelDefinition lvl_appears;
}