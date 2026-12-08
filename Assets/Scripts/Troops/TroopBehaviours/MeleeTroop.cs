using UnityEngine;
using UnityEngine.AI;

public class MeleeTroop : MonoBehaviour, ITroop, ICombatState
{
    private ATroop troop;
    public TroopType Type => TroopType.MELEE_ATTACKER;

    [Header("Combate")]
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float enemyAttackPriorityDelay = 0.2f; // PRIORIDAD DE ATAQUE A ALIADOS.

    public bool IsInCombat => CombatSystem.IsValidEnemy(troop, enemyToAttack);

    [Header("Detección")]
    [SerializeField] private float targetUpdateInterval = 0.2f;

    private ATroop enemyToAttack;

    private bool isAttacking;
    private ATroop attackTarget;

    private BaseSystem baseToAttack;
    private BaseSystem baseAttackTarget;

    private float nextAttackTime = 0f;
    private float enemyStartTime;
    private float nextTargetUpdateTime;
    private float nextThreatCheckTime;

    private bool returningToBase;

    private Animator _animator;
    private string attackAnimation;

    private SpriteRenderer spr;
    private NavMeshAgent nvm;

    private void Awake()
    {
        troop = GetComponent<ATroop>();
        _animator = GetComponent<Animator>();
        spr = GetComponent<SpriteRenderer>();
        nvm = GetComponent<NavMeshAgent>();
    }

    #region ESTABLECER OBJETIVO

    private void Update()
    {
        UpdateSpriteVisuals();

        if (troop == null || troop.GetDefinition() == null)
            return;

        if (baseToAttack != null)
        {
            if (baseToAttack.IsDestroyed())
            {
                baseToAttack = null;
                baseAttackTarget = null;
                returningToBase = false;
                isAttacking = false;

                AttackAnimation(false);
                troop.SetMovementStopped(false);
            }
            else if (CombatSystem.CloseEnoughToAttack(troop, baseToAttack))
            {
                HandleBaseAttack();
                return;
            }
        }

        if (Time.time >= nextThreatCheckTime)
        {
            nextThreatCheckTime = Time.time + targetUpdateInterval;

            ATroop nearbyEnemy = CombatSystem.FindClosestEnemy(troop, troop.GetDefinition().attackReach);
            bool targetingBoss  = false;

            if(enemyToAttack != null)
            {
                TroopDefinition bossDefinition = enemyToAttack.GetDefinition();
                targetingBoss = enemyToAttack != null && bossDefinition != null && bossDefinition.type == TroopType.SPRING_MINIBOSS;
            }

            if (nearbyEnemy != null && (enemyToAttack == null || targetingBoss || baseAttackTarget != null))
            {
                baseAttackTarget = null;
                isAttacking = false;

                AttackAnimation(false);

                SetCombatTarget(nearbyEnemy, true);
            }
        }

        // Comprobar si el objetivo actual sigue siendo válido.
        if (!HasValidTarget())
        {
            enemyToAttack = null;
            troop.SetMovementStopped(false);

            // Buscar un nuevo enemigo.
            ATroop closestEnemy = CombatSystem.FindClosestEnemy(troop, troop.GetDefinition().attackReach);

            if (closestEnemy != null)
            {
                SetCombatTarget(closestEnemy, true);
            }
            else
            {
                AttackAnimation(false);
                ReturnToEnemyBase();
                return;
            }
        }

        if (enemyToAttack == null)
            return;

        // Comprobar si el enemigo está dentro del alcance.
        if (CombatSystem.CloseEnoughToAttack(troop, enemyToAttack))
        {
            // IMPORTANTE: detener completamente la navegación.
            troop.SetMovementStopped(true);

            // Atacar cuando corresponda.
            if (Time.time >= nextAttackTime && CanAttackNow() && !isAttacking)
            {
                Attack(enemyToAttack);
            }
        }
        else
        {
            // El enemigo todavía está fuera del alcance.
            troop.SetMovementStopped(false);

            // Actualizar periódicamente su posición como destino.
            if (Time.time >= nextTargetUpdateTime)
            {
                troop.SetTarget(enemyToAttack.transform);
                nextTargetUpdateTime = Time.time + targetUpdateInterval;
            }
        }
    }

    private bool CanAttackNow() => 
        (troop.GetFaction() == Faction.ENEMY && Time.time < enemyStartTime + enemyAttackPriorityDelay) ? false : true;

    private void SetAttackAnimation() => attackAnimation = troop.GetDefinition().type == TroopType.TANK ? "tank_attacking" : "melee_attacking";

    public void InitializeBehaviour()
    {
        if (troop == null)
            troop = GetComponent<ATroop>();

        if (troop == null)
            return;

        enemyStartTime = Time.time;

        baseToAttack = null;
        baseAttackTarget = null;

        enemyToAttack = null;
        nextAttackTime = 0f;
        nextTargetUpdateTime = 0f;
        nextThreatCheckTime = 0f;
        returningToBase = false;

        isAttacking = false;
        attackTarget = null;

        SetAttackAnimation();
        _animator.SetBool(attackAnimation, false);

        troop.SetMovementStopped(false);

        ReturnToEnemyBase();
    }

    public void ResetBehaviour()
    {
        baseToAttack = null;
        baseAttackTarget = null;

        enemyToAttack = null;
        nextAttackTime = 0f;
        nextThreatCheckTime = 0f;
        enemyStartTime = 0f;

        isAttacking = false;
        attackTarget = null;

        returningToBase = false;

        if (_animator != null)
            _animator.SetBool(attackAnimation, false);

        attackAnimation = "";

        if (troop != null)
            troop.SetMovementStopped(false);
    }

    // Establecer un nuevo objetivo de combate.
    private void SetCombatTarget(ATroop target, bool requestReciprocal)
    {
        if (!CombatSystem.IsValidEnemy(troop, target))
            return;

        enemyToAttack = target;
        returningToBase = false;

        nextTargetUpdateTime = Time.time + targetUpdateInterval;

        // Cambiar el destino de movimiento hacia el enemigo.
        troop.SetMovementStopped(false);
        troop.SetTarget(target.transform);

        // Solicitar que el enemigo también nos ataque.
        if (requestReciprocal)
        {
            MeleeTroop enemyBehaviour = target.GetComponent<MeleeTroop>();

            if (enemyBehaviour != null)
            {
                enemyBehaviour.TryAcceptAttacker(troop);
            }
        }
    }

    // Aceptar a una tropa que nos ha seleccionado como objetivo.
    public void TryAcceptAttacker(ATroop attacker)
    {
        if (!CombatSystem.IsValidEnemy(troop, attacker))
            return;

        // No realizar otra solicitud recíproca: evita llamadas circulares entre las dos tropas.
        SetCombatTarget(attacker, false);
    }

    // Comprobar si podemos mantener nuestro objetivo actual.
    private bool HasValidTarget() =>  (enemyToAttack == null) ? false : IsInCombat;

    // Volver a dirigirnos hacia la base enemiga.
    private void ReturnToEnemyBase()
    {
        if (troop == null || returningToBase)
            return;

        Faction enemyFaction = troop.GetFaction() == Faction.ALLY ? Faction.ENEMY : Faction.ALLY;

        if (baseToAttack == null || baseToAttack.IsDestroyed())
            baseToAttack = troop.FindBaseSystem(enemyFaction);

        if (baseToAttack == null)
        {
            Debug.LogWarning($"{name}: no se ha encontrado una base enemiga.");
            return;
        }

        ATroop guardian = baseToAttack.GetLivingGuardian();

        if (CombatSystem.IsValidEnemy(troop, guardian))
        {
            SetCombatTarget(guardian, true);
            return;
        }

        returningToBase = true;
        troop.SetMovementStopped(false);
        troop.SetTarget(baseToAttack.transform);

        nextTargetUpdateTime = Time.time + targetUpdateInterval;
    }

    private void HandleBaseAttack()
    {
        if (baseToAttack == null || baseToAttack.IsDestroyed())
            return;

        troop.SetMovementStopped(true);

        if (Time.time >= nextAttackTime && !isAttacking)
            AttackBase();
    }

    #endregion

    #region ATAQUE

    private void Attack(ATroop target)
    {
        if (isAttacking || !CombatSystem.IsValidEnemy(troop, target))
            return;

        isAttacking = true;
        attackTarget = target;

        nextAttackTime = Time.time + attackCooldown;

        troop.SetMovementStopped(true);
        _animator.SetBool(attackAnimation, true);
    }

    private void AttackBase()
    {
        if (isAttacking || baseToAttack == null || baseToAttack.IsDestroyed())
            return;

        isAttacking = true;
        baseAttackTarget = baseToAttack;

        nextAttackTime = Time.time + attackCooldown;

        troop.SetMovementStopped(true);
        _animator.SetBool(attackAnimation, true);
    }

    public void ApplyAttackDamage()
    {
        if (!isAttacking)
            return;

        // Ataque a una base.
        if (baseAttackTarget != null)
        {
            if (baseAttackTarget.IsDestroyed() || !CombatSystem.CloseEnoughToAttack(troop, baseAttackTarget))
                return;

            CombatSystem.PerformAttack(troop, baseAttackTarget);
            return;
        }

        // Ataque a otra tropa.
        if (!CombatSystem.IsValidEnemy(troop, attackTarget))
            return;

        if (!CombatSystem.CloseEnoughToAttack(troop, attackTarget))
            return;

        CombatSystem.PerformAttack(troop, attackTarget);

        HealthComponent targetHealth = attackTarget.GetHealth();

        if (targetHealth != null && targetHealth.IsDead())
        {
            if (attackTarget.GetFaction() != Faction.ALLY)
                troop.GambleForSpiderWebs(attackTarget.GetDefinition());

            targetHealth.Die();
            enemyToAttack = null;
        }
    }

    public void FinishAttackAnimation()
    {
        bool wasAttackingBase = baseAttackTarget != null;

        isAttacking = false;
        attackTarget = null;
        baseAttackTarget = null;

        if (_animator != null)
        {
            AttackAnimation(false);
        }

        if (wasAttackingBase)
            return;

        if (!HasValidTarget())
        {
            enemyToAttack = null;
            troop.SetMovementStopped(false);
            returningToBase = false;
        }
    }

    private void AttackAnimation(bool performed)
    {
        if(attackAnimation != "tank_attacking" || attackAnimation != "melee_attacking")
            SetAttackAnimation();
        
        _animator.SetBool(attackAnimation, performed);
    }

    #endregion

    #region ATAQUE TANQUE ENEMIGO

    public void ApplyTankAttackDamage() => ApplyAttackDamage();

    public void FinishTankAttackAnimation() => FinishAttackAnimation();

    #endregion

    public void UpdateSpriteVisuals()
    {
        spr.flipX = (nvm.velocity.x < 0);
        //spr.flipY = (nvm.velocity.y > 0);
    }
}