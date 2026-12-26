using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using Unity.VisualScripting;

public class ATroop : ASubject<GameEvent<ResourceSlot>>, IPoolable
{
    // Tipo de tropa.
    [SerializeField] private TroopDefinition definition;

    // Facción utilizada cuando la tropa se coloca directamente en una escena.
    [SerializeField] private Faction sceneFaction = Faction.None;

    private TroopPoolManager poolManager;
    private bool returningToPool = true;

    // Componentes de la tropa, generales.
    private NavMeshAgent agent;
    private HealthComponent health;
    private SpriteRenderer spriteRenderer;
    private Collider2D troopCollider;
    private TroopFlocking troopFlocking;
    private UpdateVisuals updVis;

    // Componentes para el comportamiento de las tropas.
    [Header("Comportamientos disponibles")]
    [SerializeField] private MonoBehaviour[] availableBehaviours;

    private ITroop troopBehaviour;
    private MonoBehaviour troopBehaviourComponent;

    private BaseSystem[] bases;
    private BaseSystem observedAllyBase;

    private Transform allyBaseTransform;

    [SerializeField] private ParticleSystem ps;

    // [SerializeField] private GameObject infection;

    public TroopDefinition GetDefinition() => definition;
    public Faction GetFaction() => sceneFaction;
    public HealthComponent GetHealth() => health;
    public NavMeshAgent GetAgent() => agent;
    public SpriteRenderer GetSpriteRenderer() => spriteRenderer;
    public Collider2D GetTroopCollider() => troopCollider;
    public Transform GetAllyBaseTransform() => allyBaseTransform;

    #region INIT

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<HealthComponent>();
        troopFlocking = GetComponent<TroopFlocking>();
        ps = this.GetComponentInChildren<ParticleSystem>();

        spriteRenderer = GetComponent<SpriteRenderer>();
        troopCollider = GetComponent<Collider2D>();
        updVis = GetComponent<UpdateVisuals>();

        if (troopBehaviourComponent != null)
            troopBehaviourComponent.enabled = false;
    }

    private IEnumerator Start()
    {
        if (!returningToPool || definition == null)
            yield break;

        TroopType behaviour = definition.behaviourType != TroopType.NONE ? definition.behaviourType : definition.type;

        if (behaviour != TroopType.GATHERER)
        {
            if (agent != null && !agent.enabled)
                agent.enabled = true;

            while (agent != null && agent.enabled && !agent.isOnNavMesh)
                yield return null;
        }

        if (!returningToPool)
            yield break;

        Initialize(definition, sceneFaction, null);
    }

    private void ActivateTroopBehaviour(TroopType type)
    {
        troopBehaviour = null;
        troopBehaviourComponent = null;

        // Buscar el comportamiento que corresponda al tipo de tropa.
        foreach (MonoBehaviour component in availableBehaviours)
        {
            if (component == null || !(component is ITroop behaviour))
                continue;

            // Desactivar todos los comportamientos encontrados.
            component.enabled = false;
            

            // Seleccionar únicamente el que corresponda.
            if (troopBehaviour == null && behaviour.Type == type)
            {
                troopBehaviour = behaviour;
                troopBehaviourComponent = component;
            }
        }

        if (troopBehaviour == null)
        {
            Debug.LogError($"{name}: no se ha encontrado un comportamiento para el tipo {type}.");
            return;
        }

        troopBehaviourComponent.enabled = true;
        troopBehaviour.InitializeBehaviour();
    }

    public bool Initialize(TroopDefinition troopDefinition, Faction f, TroopPoolManager owner, EnemyBaseType enemyBaseType = EnemyBaseType.NORMAL)
    {
        if (troopDefinition == null)
            return false;

        definition = troopDefinition;
        sceneFaction = f;
        poolManager = owner;

        returningToPool = false;

        updVis?.InitializeVisuals(definition.type);

        // Restablecer la vida para esta nueva utilización.
        if (health != null)
            health.Initialize(sceneFaction, definition.maxHealth);

        RefreshBaseReferences();

        // Inicializar la selección de animación.
        AnimationSelector animationSelector = GetComponent<AnimationSelector>();

        if (animationSelector != null)
            animationSelector.Initialize(definition, enemyBaseType);

        CentipedeBodyFollow bodyFollow = GetComponent<CentipedeBodyFollow>();

        if (bodyFollow != null)
            bodyFollow.SetSpecialVariant(enemyBaseType == EnemyBaseType.SPECIAL);

        if (troopCollider != null)
            troopCollider.enabled = true;

        ParticleSystem ps = GetComponentInChildren<ParticleSystem>();

        if (f == Faction.ALLY) ps.Play();

        TroopType behaviour = definition.behaviourType != TroopType.NONE ? definition.behaviourType : definition.type;

        // Configuración de navegación según el comportamiento.
        if (agent != null)
        {
            if (behaviour == TroopType.GATHERER)
            {
                agent.enabled = false;
            }
            else
            {
                if (!agent.enabled)
                    agent.enabled = true;

                agent.speed = definition.speed;
                agent.isStopped = false;
                agent.updateUpAxis = false;
                agent.updateRotation = false;

                if (!agent.isOnNavMesh)
                {
                    Debug.LogWarning($"{name}: el agente no está situado sobre el NavMesh.");
                    return false;
                }

                agent.ResetPath();
            }
        }

        allyBaseTransform = FindBaseTransform(f);

        // Inicializar el comportamiento correspondiente al tipo de tropa, con excepciones.
        ActivateTroopBehaviour(behaviour);

        troopFlocking?.Initialize();

        return true;
    }

    #endregion

    #region NAVMESH

    private void RefreshBaseReferences()
    {
        // Actualizar las bases existentes en la escena actual.
        bases = FindObjectsByType<BaseSystem>(FindObjectsSortMode.None);

        BaseSystem currentAllyBase = null;

        foreach (BaseSystem baseSystem in bases)
        {
            if (baseSystem == null)
                continue;

            if (baseSystem.GetFaction() == Faction.ALLY)
            {
                currentAllyBase = baseSystem;
                break;
            }
        }

        // Registrar el observer solo si ha cambiado la base aliada.
        if (observedAllyBase != currentAllyBase)
        {
            if (observedAllyBase != null)
                RemoveObserver(observedAllyBase);

            observedAllyBase = currentAllyBase;

            if (observedAllyBase != null)
                AddObserver(observedAllyBase);
        }
    }

    // Busca una base perteneciente a la facción indicada.
    public Transform FindBaseTransform(Faction f)
    {
        if (bases == null)
            return null;

        foreach (BaseSystem baseSystem in bases)
        {
            if (baseSystem == null)
                continue;

            if (baseSystem.GetFaction() == f)
                return baseSystem.transform;
        }

        return null;
    }

    public BaseSystem FindBaseSystem(Faction f)
    {
        // Actualizar las referencias para incluir los cambios de la escena.
        bases = FindObjectsByType<BaseSystem>(FindObjectsSortMode.None);

        BaseSystem closestBase = null;
        float closestDistance = Mathf.Infinity;

        foreach (BaseSystem baseSystem in bases)
        {
            if (baseSystem == null || baseSystem.IsDestroyed())
                continue;

            if (baseSystem.GetFaction() != f)
                continue;

            float distance = Vector2.Distance(transform.position, baseSystem.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestBase = baseSystem;
            }
        }

        return closestBase;
    }

    public void SetTarget(Transform target)
    {
        if (target == null || agent == null || !agent.enabled)
            return;

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning($"{name}: el agente no está situado sobre el NavMesh.");
            return;
        }

        // Buscar un punto válido del NavMesh cerca del objetivo.
        if (NavMesh.SamplePosition(target.position, out NavMeshHit hit, 10f, agent.areaMask))
        {
            agent.isStopped = false;
            agent.SetDestination(hit.position);
        }
        else
        {
            Debug.LogWarning($"{name}: no se ha encontrado un punto válido del NavMesh cerca de {target.name}.");
        }
    }

    public bool SetGathererTarget(Transform target, out Vector3 destination)
    {
        destination = Vector3.zero;

        if (target == null || agent == null || !agent.enabled || !agent.isOnNavMesh)
            return false;

        if (!NavMesh.SamplePosition(target.position, out NavMeshHit hit, 3f, agent.areaMask))
            return false;

        destination = hit.position;
        agent.isStopped = false;
        return agent.SetDestination(destination);
    }

    // Paralizar o reanudar el movimiento del agente, para el combate.
    public void SetMovementStopped(bool stopped)
    {
        if (definition != null && definition.type == TroopType.GATHERER)
            return;

        if (agent == null || !agent.enabled || !agent.isOnNavMesh)
            return;

        agent.isStopped = stopped;

        // Al detenerse, eliminar el camino anterior.
        if (stopped)
        {
            agent.ResetPath();
        }
    }

    #endregion

    #region TRIGGER Y EVENTOS

    // Cuando entra en el trigger de una base. Es un comportamiento común a todas las tropas.
    /*
    private void OnTriggerEnter2D(Collider2D col)
    {
        if(sceneFaction == Faction.NEUTRAL)
            return;

        if (!col.CompareTag("Base"))
            return;

        GameObject baseObj = col.gameObject;

        BaseSystem baseCol = baseObj.GetComponent<BaseSystem>();
        HealthComponent baseHealth = baseObj.GetComponent<HealthComponent>();

        if (baseCol == null || baseHealth == null)
            return;

        // Si llega a una base enemiga, le hace daño y vuelve al pool.
        if (baseCol.GetFaction() != sceneFaction)
        {
            if (CombatSystem.HasLivingSpringMiniBoss(baseCol.GetFaction()))
                return;
        
            baseHealth.TakeDamage();
            Debug.Log($"Base dañada! Vida restante: { baseHealth.Health }");
            ReturnToPool();
        }
    }
    */

    // Comunicar recursos a los observadores de la tropa.
    public void SendResourceEvent(LogicEvent logicEvent, ResourceSlot resourceSlot) =>
        UpdateObservers(new GameEvent<ResourceSlot>(logicEvent, resourceSlot));

    // Método para conseguir palos. De momento, simplemente será una tirada aleatoria en todos los enemigos.
    // En el futuro, solo se debe aplicar a los bichos que suelten palos.
    public void GambleForSpiderWebs(TroopDefinition def)
    {
        if(!def.canDropCobwebs)
            return;
        
        int randomNumber = Utils.GetRandomInclusive(1, 2);
        SendResourceEvent(LogicEvent.RESOURCE_GATHER_2, new ResourceSlot(Resource.SPIDERWEBS, randomNumber));
    }

    #endregion

    #region OBJECT POOL

    public void OnSpawn()
    {
        // El objeto permanece inactivo hasta que TroopPoolManager lo coloque y lo inicialice.
        returningToPool = true;

        spriteRenderer.transform.rotation = Quaternion.identity;
        spriteRenderer.flipX = false;    
    }

    public void OnDespawn()
    {
        this.sceneFaction = Faction.None;
        spriteRenderer.transform.rotation = Quaternion.identity;
        spriteRenderer.flipX = false;
        spriteRenderer.color = Color.white;
        gameObject.SetActive(false);
        ps.Stop();
    }

    public void ResetState()
    {
        // Restaurar los comportamientos específicos.
        // Restablecer el comportamiento específico.
        if (troopBehaviour != null)
            troopBehaviour.ResetBehaviour();

        if (troopBehaviourComponent != null)
            troopBehaviourComponent.enabled = false;


        troopFlocking?.ResetFlocking();

        returningToPool = true;

        // Restaurar el NavMeshAgent por si la tropa fue devuelta mientras estaba recolectando.
        if (agent != null)
        {
            TroopType behaviour = definition != null ? (definition.behaviourType != TroopType.NONE  ? definition.behaviourType : definition.type) : TroopType.NONE;

            if (behaviour == TroopType.GATHERER)
            {
                agent.enabled = false;
            }
            else
            {
                if (!agent.enabled)
                    agent.enabled = true;

                agent.isStopped = false;

                if (agent.isOnNavMesh)
                    agent.ResetPath();
            }
        }

        GetComponent<AnimationSelector>()?.ResetVisuals();
        updVis?.ResetVisuals();

        if (troopCollider != null)
            troopCollider.enabled = true;

        allyBaseTransform = null;
        definition = null;
    }

    public void ReturnToPool()
    {
        // Impedir que la misma tropa se devuelva varias veces.
        if (returningToPool)
            return;

        returningToPool = true;

        spriteRenderer.transform.rotation = Quaternion.identity;   
        spriteRenderer.flipX = false;   

        if (poolManager != null)
        {
            poolManager.Despawn(this);
        }
        else
        {
            // Respaldo por si la tropa no tiene gestor asignado.
            Destroy(gameObject);
        }
    }

    #endregion
}