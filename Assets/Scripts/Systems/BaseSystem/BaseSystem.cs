using System;
using System.Collections.Generic;
using UnityEngine;

public class BaseSystem : ASubject<GameEvent<ResourceSlot>>, ISubject<GameEvent<int>>, IObserver<GameEvent<int>>, IObserver<GameEvent<ResourceSlot>>
{
    [Header("Configuración")]
    [SerializeField] protected Faction faction;

    [Header("Configuración independiente de nivel (testing)")]
    [SerializeField] private int standaloneBaseHealth = 100;
    protected HealthComponent health;

    [Header("Sprite Renderers")]
    [SerializeField] protected SpriteRenderer spriteRenderer;
    [SerializeField] protected SpriteRenderer effectRenderer;

    [Header("Producción bajo ataque")]
    [SerializeField, Min(1f)] private float attackProductionMultiplier = 2f;
    [SerializeField, Min(0.1f)] private float attackedRecoveryDuration = 3f;

    [Header("Lógica de Spawner")]
    [SerializeField] protected TroopPoolManager troopPoolManager;

    private float attackedTimer;
    private bool destructionHandled;
    private readonly List<IObserver<GameEvent<int>>> observers = new();

    public event Action<BaseSystem> OnBaseDestroyed;

    public Faction GetFaction() => faction;
    public HealthComponent GetHealth() => health;
    public bool IsDestroyed() => health != null && health.IsDead();

    protected bool IsUnderAttack => attackedTimer > 0f;
    protected float ProductionMultiplier => IsUnderAttack ? attackProductionMultiplier : 1f;

    protected virtual void Awake() { }

    protected virtual void Start()
    {
        if (troopPoolManager == null)
            troopPoolManager = FindFirstObjectByType<TroopPoolManager>();

        health = GetComponent<HealthComponent>();

        if (health != null)
        {
            health.OnDamageTaken += HandleDamageTaken;
            health.OnDeath += HandleDestruction;
        }
        else
            Debug.LogError("BaseSystem: No se ha encontrado HealthComponent.", this);

        LevelDefinition level = GameTestMode.IsBehaviourTestScene ? null : LevelSession.SelectedLevel;

        int initialHealth = GetInitialHealth(level);
        ConfigureBaseOrientation(level);

        if (health != null)
            health.Initialize(GetFaction(), initialHealth);

        InitializeFaction(level);
    }

    protected virtual int GetInitialHealth(LevelDefinition level) => level != null ? standaloneBaseHealth : standaloneBaseHealth;

    protected virtual void ConfigureBaseOrientation(LevelDefinition level)
    {
        if (level == null)
            return;

        bool shouldFaceRight = transform.position.x < 0f;

        if (faction == Faction.ALLY)
        {
            if (spriteRenderer != null) spriteRenderer.flipX = !shouldFaceRight;
            if (effectRenderer != null)
            {
                effectRenderer.flipX = !shouldFaceRight;
                if (!shouldFaceRight)
                    effectRenderer.transform.localPosition = new Vector3(0.247f, -0.584f, -9.53f);
            }
        }
        else if (faction == Faction.ENEMY)
        {
            if (spriteRenderer != null) spriteRenderer.flipX = shouldFaceRight;
            if (effectRenderer != null) effectRenderer.flipX = shouldFaceRight;
        }
    }

    protected virtual void InitializeFaction(LevelDefinition level) { }
    protected virtual void UpdateFaction() { }
    protected virtual void StopFactionSystems() { }

    protected virtual void Update()
    {
        if (IsDestroyed() && !destructionHandled)
        {
            HandleDestruction();
            return;
        }

        if (attackedTimer > 0f)
            attackedTimer = Mathf.Max(0f, attackedTimer - Time.deltaTime);

        UpdateFaction();
    }

    private void HandleDamageTaken(int damage)
    {
        if (!IsDestroyed())
            attackedTimer = attackedRecoveryDuration;
    }

    private void HandleDestruction()
    {
        if (destructionHandled)
            return;

        destructionHandled = true;
        StopFactionSystems();

        if (faction == Faction.ENEMY)
            OnBaseDestroyed?.Invoke(this);
        else if (faction == Faction.ALLY)
        {
            GameObject controllerObject = GameObject.FindGameObjectWithTag("GameFlowController");
            GameFlowController gfc = controllerObject != null ? controllerObject.GetComponent<GameFlowController>() : null;

            Debug.Log("GameFlow encontrado :" + (gfc != null));
            gfc?.TriggerDefeat();
        }

        health.Die();
    }

    protected virtual void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamageTaken -= HandleDamageTaken;
            health.OnDeath -= HandleDestruction;
        }
    }

    protected ATroop SpawnTroopFromPool(TroopDefinition definition, EnemyBaseType baseType)
    {
        if (definition == null)
            return null;

        if (troopPoolManager == null)
            troopPoolManager = FindFirstObjectByType<TroopPoolManager>();

        if (troopPoolManager == null)
        {
            Debug.LogError("No se ha encontrado TroopPoolManager.", this);
            return null;
        }

        return troopPoolManager.Spawn(definition, faction, transform.position, baseType);
    }

    // API compartida para los sistemas que todavía trabajan con BaseSystem.
    public virtual int GetLeaves() => 0;
    public virtual int GetSpiderwebs() => 0;
    public virtual void SpawnUnit(int id = 0) { }
    public virtual void UpgradeUnit(int id = 0) { }
    public virtual void AdjustTroopUpgrades(TroopDefinition definition) { }

    // API de las bases enemigas. Se sobrescribe en EnemyBase.
    public virtual void ConfigureEnemyBase(EnemyBaseDefinition definition) { }
    public virtual void ConfigureGuardian(ATroop miniBoss) { }
    public virtual ATroop GetLivingGuardian() => null;
    public virtual bool IsProtected() => false;
    public virtual void SpawnBossReinforcements(int amount) { }

    // Observer de eventos int que recibe la base aliada desde la interfaz.
    public virtual void UpdateObserver(GameEvent<int> data) { }

    // Observer de recursos; la implementación real está en AllyBase.
    public virtual void UpdateObserver(GameEvent<ResourceSlot> data) { }

    public void UpdateObservers(GameEvent<int> data)
    {
        foreach (IObserver<GameEvent<int>> observer in observers)
            observer?.UpdateObserver(data);
    }

    public void AddObserver(IObserver<GameEvent<int>> observer)
    {
        if (observer != null && !observers.Contains(observer))
            observers.Add(observer);
    }

    public bool ContainsObserver(IObserver<GameEvent<int>> observer) => observers.Contains(observer);

    public void RemoveObserver(IObserver<GameEvent<int>> observer) => observers.Remove(observer);
}