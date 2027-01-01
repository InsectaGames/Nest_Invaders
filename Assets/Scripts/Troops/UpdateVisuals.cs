using UnityEngine;
using UnityEngine.AI;

public class UpdateVisuals : MonoBehaviour
{
    private TroopType def;

    private SpriteRenderer spr;
    private NavMeshAgent nvm;

    [SerializeField] private Canvas lifeCanvas;

    private Quaternion initialSpriteRotation;
    private Vector3 offset = new Vector3(-0.041f, 0.752f, 0f);

    [SerializeField] private float flipThreshold = 0.1f;

    private bool initialized;

    private bool combatFacingLocked;
    private Transform combatTarget;

    private void Awake()
    {
        spr = GetComponent<SpriteRenderer>();
        nvm = GetComponent<NavMeshAgent>();

        if (spr != null)
            initialSpriteRotation = spr.transform.rotation;
    }

    /// <summary>
    /// Se llama cada vez que la tropa se inicializa,
    /// incluso cuando procede del Object Pool.
    /// </summary>
    public void InitializeVisuals(TroopType type)
    {
        def = type;
        initialized = true;

        ResetVisuals();
    }

    private void Update()
    {
        if (!initialized || nvm == null || spr == null)
            return;

        switch (def)
        {
            case TroopType.GATHERER:
            case TroopType.TANK:
            case TroopType.RANGED_ATTACKER:
                FlipSprite34();
            break;

            case TroopType.MELEE_ATTACKER:
            case TroopType.ENEMY_MELEE:
            case TroopType.ENEMY_TANK:
                if (combatFacingLocked && combatTarget != null)
                    RotateTowardsTarget(combatTarget);
                else
                    RotateSprite();
            break;

            case TroopType.THIEF:
                RotateSprite(-90f);
            break;

            case TroopType.NIGHT_CREATURE:
            if (combatFacingLocked && combatTarget != null)
                    RotateTowardsTarget(combatTarget);
                else
                    RotateSprite(/*-180f*/);
            break;
        }
    }

    /// <summary>
    /// Actualiza la barra después de las rotaciones del personaje.
    /// La barra mantiene su posición relativa y su rotación global.
    /// </summary>
    private void LateUpdate()
    {
        if (!initialized || lifeCanvas == null)
            return;

        LifeCanvasOffset();
    }

    private void FlipSprite34()
    {
        float horizontalMovement = nvm.velocity.x;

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

    private void RotateTowardsTarget(Transform target)
    {
        if (target == null)
            return;

        Vector3 direction = target.position - transform.position;

        if (direction.sqrMagnitude < 0.001f)
            return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        float rotationOffset = def == TroopType.THIEF ? -90f : 0f;

        spr.transform.rotation = initialSpriteRotation * Quaternion.Euler(0f, 0f, angle + rotationOffset);
    }

    #region COMBAT

    public void FaceCombatTarget(Transform target)
    {
        if (target == null)
            return;

        combatFacingLocked = true;
        combatTarget = target;

        RotateTowardsTarget(target);
    }

    public void ReleaseCombatFacing()
    {
        combatFacingLocked = false;
        combatTarget = null;
    }

    #endregion

    /// <summary>
    /// Mantiene la barra encima del personaje,
    /// independientemente de la rotación de su padre.
    /// </summary>
    private void LifeCanvasOffset()
    {
        if (lifeCanvas == null)
            return;

        // Posición global relativa al personaje.
        lifeCanvas.transform.position = transform.position + offset;

        // Ignorar la rotación heredada del padre.
        lifeCanvas.transform.rotation = Quaternion.identity;
    }

    /// <summary>
    /// Restablece las visuales antes de reutilizar la tropa.
    /// </summary>
    public void ResetVisuals()
    {
        combatFacingLocked = false;
        combatTarget = null;

        if (spr != null)
        {
            spr.transform.rotation = initialSpriteRotation;
            spr.flipX = false;
        }

        if (lifeCanvas != null)
        {
            LifeCanvasOffset();
        }
    }
}