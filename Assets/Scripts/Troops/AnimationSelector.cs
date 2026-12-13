using System.Collections.Generic;
using UnityEngine;

public class AnimationSelector : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Animator m_Animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Distinción para enemigos normales y especiales")]
    [SerializeField] private Color normalFallbackTint = Color.white;
    [SerializeField] private Color specialFallbackTint = new Color(1f, 0.5f, 0.2f);

    [SerializeField] private SkinDatabase skinDatabase;
    [SerializeField] private int Gath_skin_num;
    [SerializeField] private int Melee_skin_num;
    [SerializeField] private int Ranged_skin_num;
    [SerializeField] private int Tank_skin_num;



    private int troopParameterHash;
    private int gathererHash;
    private int rangedHash;
    private int tankHash;
    private int meleeHash;

    private void Awake()
    {
        if (m_Animator == null)
            m_Animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        troopParameterHash = Animator.StringToHash("Troop");
        gathererHash = Animator.StringToHash("Gath_skin");
        rangedHash = Animator.StringToHash("Ranged_skin");
        tankHash = Animator.StringToHash("Tank_skin");
        meleeHash = Animator.StringToHash("Melee_skin");



       

    
    }

    private void Start()
    {
         skinDatabase = GameObject.FindFirstObjectByType<SkinDatabase>(FindObjectsInactive.Include);

        Gath_skin_num = skinDatabase.GetSkinID(PlayerPrefs.GetString(Character.GATHERER_SKIN.ToString()));
        Ranged_skin_num = skinDatabase.GetSkinID(PlayerPrefs.GetString(Character.RANGED_SKIN.ToString()));
        Tank_skin_num = skinDatabase.GetSkinID(PlayerPrefs.GetString(Character.TANK_SKIN.ToString()));
        Melee_skin_num = skinDatabase.GetSkinID(PlayerPrefs.GetString(Character.MELEE_SKIN.ToString()));
        Debug.Log("Skin del gatherer: "+ Gath_skin_num);
        Debug.Log("Skin del ranged: " + Ranged_skin_num);
        Debug.Log("Skin del tank " + Tank_skin_num);
        Debug.Log("Skin del melee " + Melee_skin_num);
    }


    public void ResetVisuals()
    {
        if (m_Animator != null)
        {
            m_Animator.enabled = false;
            m_Animator.Rebind();
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
            spriteRenderer.flipX = false;
        }
    }


    public void Initialize(TroopDefinition definition, EnemyBaseType enemyBaseType = EnemyBaseType.NORMAL)
    {
        if (definition == null || m_Animator == null)
        {
            Debug.LogError($"{name}: no se puede inicializar la animación.");
            return;
        }

        if (skinDatabase == null)
        {
            skinDatabase = FindFirstObjectByType<SkinDatabase>(
                FindObjectsInactive.Include
            );
        }

        if (skinDatabase == null)
        {
            Debug.LogError("SkinDatabase no encontrada.");
            return;
        }

        // Actualizar ID desde PlayerPrefs
        RefreshSkinIDs();

        m_Animator.enabled = true;
        m_Animator.Rebind();

        // Asignar parámetros DESPUÉS de Rebind
        m_Animator.SetInteger(gathererHash, Gath_skin_num);
        m_Animator.SetInteger(rangedHash, Ranged_skin_num);
        m_Animator.SetInteger(tankHash, Tank_skin_num);
        Debug.Log("Te he puesto " + Tank_skin_num);
        m_Animator.SetInteger(meleeHash, Melee_skin_num);
        m_Animator.SetInteger(troopParameterHash, definition.ID + 1);

        Debug.Log("Animator Gath_skin: " + m_Animator.GetInteger(gathererHash));
        Debug.Log("Animator rang_skin: " + m_Animator.GetInteger(rangedHash));
        Debug.Log("Animator Tank_skin: " + m_Animator.GetInteger(tankHash));
        Debug.Log("Animator Melee_skin: " + m_Animator.GetInteger(meleeHash));



        m_Animator.Update(0f);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = false;
            spriteRenderer.enabled = true;
            spriteRenderer.color = enemyBaseType == EnemyBaseType.SPECIAL
                ? specialFallbackTint
                : normalFallbackTint;
        }
    }

    private void RefreshSkinIDs()
    {
        string savedGathererSkin = PlayerPrefs.GetString(Character.GATHERER_SKIN.ToString(), "none");
        string savedRangedSkin = PlayerPrefs.GetString(Character.RANGED_SKIN.ToString(), "none");
        string savedTankSkin = PlayerPrefs.GetString(Character.TANK_SKIN.ToString(), "none");
        string savedMeleeSkin = PlayerPrefs.GetString(Character.MELEE_SKIN.ToString(), "none");

        Gath_skin_num = skinDatabase.GetSkinID(savedGathererSkin);
        Ranged_skin_num = skinDatabase.GetSkinID(savedRangedSkin);
        Tank_skin_num = skinDatabase.GetSkinID(savedTankSkin);
        Melee_skin_num = skinDatabase.GetSkinID(savedMeleeSkin);

        if (Gath_skin_num == -1)
            Gath_skin_num = 0;

        if (Ranged_skin_num == -1)
            Ranged_skin_num = 0;


        if (Tank_skin_num == -1)
            Tank_skin_num = 0;

        if (Melee_skin_num == -1)
            Melee_skin_num = 0;


        Debug.Log($"Gatherer Skin: {savedGathererSkin} | ID: {Gath_skin_num}");
        Debug.Log($"Gatherer Skin: {savedRangedSkin} | ID: {Ranged_skin_num}");
        Debug.Log($"Gatherer Skin: {savedTankSkin}  | ID:  {Tank_skin_num}");
        Debug.Log($"Gatherer Skin: {savedMeleeSkin} | ID: {Melee_skin_num}");
    }

}