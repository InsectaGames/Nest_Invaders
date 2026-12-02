using UnityEngine;

public class AnimationSelector : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Animator m_Animator;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Distinción para enemigos normales y especiales")]
    [SerializeField] private Color normalFallbackTint = Color.white;
    [SerializeField] private Color specialFallbackTint = new Color(1f, 0.5f, 0.2f);

    private int troopParameterHash;

    private void Awake()
    {
        if (m_Animator == null)
            m_Animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        troopParameterHash = Animator.StringToHash("Troop");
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

        m_Animator.enabled = true;
        m_Animator.Rebind();

        m_Animator.SetInteger(troopParameterHash, definition.ID + 1);
        m_Animator.Update(0f);

        if (spriteRenderer != null)
        {
            spriteRenderer.flipX = false;
            spriteRenderer.enabled = true;
            spriteRenderer.color = enemyBaseType == EnemyBaseType.SPECIAL ? specialFallbackTint : normalFallbackTint;
        }
    }
}