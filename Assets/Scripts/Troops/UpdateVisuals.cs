using UnityEngine;
using UnityEngine.AI;

public class UpdateVisuals : MonoBehaviour
{
    private TroopType def;

    private SpriteRenderer spr;
    private NavMeshAgent nvm;

    [SerializeField] private Canvas lifeCanvas;

    private Quaternion initialCanvasRotation;
    private Quaternion initialSpriteRotation;

    private Vector3 offset = new Vector3(-0.041f, 0.752f, 0f);

    [SerializeField] private float flipThreshold = 0.1f;

    private bool initialized;
    private bool combatFacingLocked;

    private void Awake()
    {
        spr = GetComponent<SpriteRenderer>();
        nvm = GetComponent<NavMeshAgent>();

        if (lifeCanvas != null)
            initialCanvasRotation = lifeCanvas.transform.rotation;

        if (spr != null)
            initialSpriteRotation = spr.transform.rotation;
    }

    /// <summary>
    /// Se llama cada vez que la tropa se inicializa, incluso cuando procede del Object Pool.
    /// </summary>
    public void InitializeVisuals(TroopType type)
    {
        def = type;
        initialized = true;

        ResetVisuals();
    }

    private void Update()
    {
        if (!initialized)
            return;

        LifeCanvasOffset();

        if (nvm == null || spr == null)
            return;

        switch (def)
        {
            case TroopType.GATHERER:
                FlipSprite34();
                break;

            case TroopType.ENEMY_MELEE:
            case TroopType.MELEE_ATTACKER:
                if (!combatFacingLocked)
                    RotateSprite();
                else
                    ConserveLifeRotation();
                break;

            case TroopType.TANK:
                FlipSprite34();
                break;

            case TroopType.RANGED_ATTACKER:
                FlipSprite34();
                break;

            case TroopType.THIEF:
                RotateSprite(-90f);
                break;

            case TroopType.ENEMY_TANK:
                RotateSprite();
                break;

            case TroopType.NIGHT_CREATURE:
                RotateSprite(-180f);
                break;
        }
    }

    private void FlipSprite34()
    {
        // Usar velocity.x refleja hacia dónde se mueve realmente el personaje en ese frame
        float horizontalMovement = nvm.velocity.x;

        // Solo cambia la orientación si supera el umbral; si está dentro de [-0.1, 0.1], conserva el valor anterior
        if (horizontalMovement > flipThreshold)
        {
            spr.flipX = false;
        }
        else if (horizontalMovement < -flipThreshold)
        {
            spr.flipX = true;
        }
    }

    private void RotateSprite(float rotationOffset = 0f)
    {
        ConserveLifeRotation();

        Vector3 velocity = nvm.velocity;

        // Si está parado, conserva la última orientación.
        if (velocity.sqrMagnitude < 0.01f)
            return;

        // Calcular el ángulo de movimiento en XY.
        float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;

        // Aplicar corrección de orientación.
        angle += rotationOffset;

        spr.transform.rotation = initialSpriteRotation * Quaternion.Euler(0f, 0f, angle);
    }

    private void ConserveLifeRotation()
    {
        if (lifeCanvas != null)
            lifeCanvas.transform.rotation = initialCanvasRotation;
    }

    #region COMBAT

    public void FaceCombatTarget(Transform target)
    {
        if (target == null || spr == null)
            return;

        combatFacingLocked = true;

        Vector3 direction = target.position - transform.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        spr.transform.rotation = initialSpriteRotation * Quaternion.Euler(0f, 0f, angle);
    }

    public void ReleaseCombatFacing()
    {
        combatFacingLocked = false;
    }

    #endregion

    private void LifeCanvasOffset()
    {
        if (lifeCanvas == null)
            return;

        lifeCanvas.transform.position = transform.position + offset;
    }

    /// <summary>
    /// Restablece las visuales antes de reutilizar la tropa.
    /// </summary>
    public void ResetVisuals()
    {
        combatFacingLocked = false;

        if (spr != null)
        {
            spr.transform.rotation = initialSpriteRotation;
            spr.flipX = false;
        }

        if (lifeCanvas != null)
        {
            lifeCanvas.transform.rotation = initialCanvasRotation;
            lifeCanvas.transform.position = transform.position + offset;
        }
    }
}