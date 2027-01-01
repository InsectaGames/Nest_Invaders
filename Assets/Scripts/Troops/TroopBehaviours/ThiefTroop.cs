using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.AI;

public class ThiefTroop : MonoBehaviour, ITroop, ICombatState
{
    private ATroop troop;
    private NavMeshAgent agent;
    private UpdateVisuals updateVisuals;

    public TroopType Type => TroopType.THIEF;

    public bool IsInCombat => CombatSystem.IsValidEnemy(troop, currentTarget);

    [Header("Detección")]
    [SerializeField, Min(1f)] private float detectionRadius = 8f;
    [SerializeField, Min(0.05f)] private float targetUpdateInterval = 0.25f;

    [Header("Combate")]
    [SerializeField, Min(0.1f)] private float attackCooldown = 1.5f;

    [Header("Merodeo")]
    [SerializeField, Min(1f)] private float wanderRadius = 5f;
    [SerializeField, Min(0.1f)] private float wanderInterval = 3f;
    [SerializeField, Min(0.1f)] private float navMeshSampleDistance = 3f;

    [SerializeField, Min(0.1f)] private float MaxWaitingTime = 20f;

    private float WaitedTime = 0f;

    private BaseSystem baseToAttack;
    private bool attackingBase;

    private Transform gatherPoint;
    private ATroop currentTarget;

    private float nextTargetUpdateTime;
    private float nextAttackTime;
    private float nextWanderTime;

    private Animator animator;
    private bool attackAnimationActive;
    private ATroop attackTarget;
    private BaseSystem baseAttackTarget;

    private void Awake()
    {
        troop = GetComponent<ATroop>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        updateVisuals = GetComponent<UpdateVisuals>();
    }

    private void Update()
    {
        if (troop == null || troop.GetDefinition() == null)
            return;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        if (gatherPoint == null)
            FindGatherPoint();

        if (attackingBase)
        {
            AttackBase();
            return;
        }

        // Buscar objetivos periódicamente.
        if (Time.time >= nextTargetUpdateTime)
        {
            nextTargetUpdateTime = Time.time + targetUpdateInterval;

            ATroop bestTarget = FindBestTarget();

            currentTarget = (bestTarget != null) ? bestTarget : null;
        }

        if (IsInCombat)
        {
            WaitedTime = 0f;
            HandleCombat();
        }
        else
        {
            currentTarget = null;
            HandleWandering();
        }
    }

    #region INITIALIZATION

    public void InitializeBehaviour()
    {
        if (troop == null)
            troop = GetComponent<ATroop>();

        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        currentTarget = null;
        baseToAttack = null;

        nextTargetUpdateTime = 0f;
        nextAttackTime = 0f;
        WaitedTime = 0f;
        nextWanderTime = 0f;

        attackAnimationActive = false;
        attackTarget = null;
        baseAttackTarget = null;

        if (animator != null)
            animator.SetBool("thief_attacking", false);

        FindGatherPoint();

        FindEnemyBase();
        attackingBase = false;

        if (troop != null)
            troop.SetMovementStopped(false);
    }

    public void ResetBehaviour()
    {
        currentTarget = null;
        gatherPoint = null;

        nextTargetUpdateTime = 0f;
        nextAttackTime = 0f;
        WaitedTime = 0f;
        nextWanderTime = 0f;

        baseToAttack = null;
        attackingBase = false;

        if (troop != null)
            troop.SetMovementStopped(false);
    }

    private void FindGatherPoint()
    {
        GameObject obj = GameObject.FindGameObjectWithTag("GatherPoint");

        if (obj != null)
            gatherPoint = obj.transform;
    }

    private void FindEnemyBase()
    {
        Faction enemyFaction = troop.GetFaction() == Faction.ALLY ? Faction.ENEMY : Faction.ALLY;
        baseToAttack = troop.FindBaseSystem(enemyFaction);
    }

    #endregion

    #region TARGET DETECTION

    private ATroop FindBestTarget()
    {
        Collider2D[] detectedObjects = Physics2D.OverlapCircleAll(transform.position, detectionRadius);

        ATroop closestGatherer = null;
        ATroop closestEnemy = null;

        float gathererDistance = Mathf.Infinity;
        float enemyDistance = Mathf.Infinity;

        foreach (Collider2D col in detectedObjects)
        {
            if (col == null)
                continue;

            ATroop candidate = col.GetComponentInParent<ATroop>();

            if (!CombatSystem.IsValidEnemy(troop, candidate))
                continue;

            float distance = (candidate.transform.position - transform.position).sqrMagnitude;

            if (candidate.GetDefinition().type == TroopType.GATHERER)
            {
                if (distance < gathererDistance)
                {
                    gathererDistance = distance;
                    closestGatherer = candidate;
                }
            }
            else if (distance < enemyDistance)
            {
                enemyDistance = distance;
                closestEnemy = candidate;
            }
        }

        // Los Gatherers siempre tienen prioridad.
        return closestGatherer != null ? closestGatherer : closestEnemy;
    }

    #endregion

    #region COMBAT

    private void HandleCombat()
    {
        if (!IsInCombat)
        {
            currentTarget = null;
            attackAnimationActive = false;
            attackTarget = null;

            if (animator != null)
                animator.SetBool("thief_attacking", false);

            troop.SetMovementStopped(false);
            return;
        }

        if (CombatSystem.CloseEnoughToAttack(troop, currentTarget))
        {
            troop.SetMovementStopped(true);
            
            updateVisuals?.FaceCombatTarget(currentTarget.transform);

            if (!attackAnimationActive && Time.time >= nextAttackTime)
                StartAttackAnimation(currentTarget);
        }
        else
        {
            attackAnimationActive = false;
            attackTarget = null;

            updateVisuals?.ReleaseCombatFacing();

            if (animator != null)
                animator.SetBool("thief_attacking", false);

            troop.SetMovementStopped(false);
            troop.SetTarget(currentTarget.transform);
        }
    }

    private void StartAttackAnimation(ATroop target)
    {
        if (!CombatSystem.IsValidEnemy(troop, target))
            return;

        attackAnimationActive = true;
        attackTarget = target;
        baseAttackTarget = null;

        nextAttackTime = Time.time + attackCooldown;

        if (animator != null)
            animator.SetBool("thief_attacking", true);
    }

    public void ApplyThiefAttackDamage()
    {
        if (!attackAnimationActive)
            return;

        // Ataque a una tropa.
        if (attackTarget != null)
        {
            if (!CombatSystem.IsValidEnemy(troop, attackTarget))
                return;

            if (!CombatSystem.CloseEnoughToAttack(troop, attackTarget))
                return;

            CombatSystem.PerformAttack(troop, attackTarget);

            HealthComponent targetHealth = attackTarget.GetHealth();

            if (targetHealth != null && targetHealth.IsDead())
            {
                targetHealth.Die();
                currentTarget = null;
            }

            return;
        }

        // Ataque a una base.
        if (baseAttackTarget != null)
        {
            if (baseAttackTarget.IsDestroyed() || !CombatSystem.CloseEnoughToAttack(troop, baseAttackTarget))
                return;

            CombatSystem.PerformAttack(troop, baseAttackTarget);
        }
    }

    public void FinishThiefAttackAnimation()
    {
        attackAnimationActive = false;
        attackTarget = null;
        baseAttackTarget = null;

        if (animator != null)
            animator.SetBool("thief_attacking", false);
    }

    #endregion

    #region WANDERING

    private void HandleWandering()
    {
        if (gatherPoint == null)
            return;

        // Acumular tiempo real sin objetivos.
        WaitedTime += Time.deltaTime;

        if (WaitedTime >= MaxWaitingTime)
        {
            attackingBase = true;
            AttackBase();
            return;
        }

        if (agent.pathPending)
            return;

        if (agent.hasPath && agent.pathStatus != NavMeshPathStatus.PathInvalid && agent.remainingDistance > agent.stoppingDistance + 0.2f)
        {
            return;
        }

        if (Time.time < nextWanderTime)
            return;

        nextWanderTime = Time.time + wanderInterval;
        SetRandomWanderPosition();
    }

    private void SetRandomWanderPosition()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 offset = Random.insideUnitCircle * wanderRadius;

            Vector3 candidate = gatherPoint.position + new Vector3(offset.x, offset.y, 0f);

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, navMeshSampleDistance, agent.areaMask))
            {
                troop.SetMovementStopped(false);
                agent.SetDestination(hit.position);
                return;
            }
        }
    }

    private void AttackBase()
    {
        if (baseToAttack == null || baseToAttack.IsDestroyed())
        {
            baseToAttack = null;
            attackingBase = false;
            FindEnemyBase();

            if (baseToAttack == null)
                return;
        }

        if (CombatSystem.CloseEnoughToAttack(troop, baseToAttack))
        {
            troop.SetMovementStopped(true);

            if (!attackAnimationActive && Time.time >= nextAttackTime)
            {
                attackAnimationActive = true;
                baseAttackTarget = baseToAttack;
                attackTarget = null;

                nextAttackTime = Time.time + attackCooldown;

                if (animator != null)
                    animator.SetBool("thief_attacking", true);
            }
        }
        else
        {
            troop.SetMovementStopped(false);

            if (!agent.hasPath || (agent.destination - baseToAttack.transform.position).sqrMagnitude > 0.1f)
            {
                troop.SetTarget(baseToAttack.transform);
            }
        }
    }

    #endregion

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        if (gatherPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(gatherPoint.position, wanderRadius);
        }
    }
}