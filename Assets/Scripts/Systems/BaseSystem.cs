using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System;

[System.Serializable]
public struct TowerSummon
{
    public TroopDefinition towerInfo;
    public Key key;
}

public struct TroopInstance
{
    public GameObject go;
    public int id;
}

[System.Serializable]
public class DebugTroopEntry
{
    public TroopDefinition definition;
    public ATroop prefab;
}

public class BaseSystem : ASubject<GameEvent<ResourceSlot>>, ISubject<GameEvent<int>>, IObserver<GameEvent<int>>, IObserver<GameEvent<ResourceSlot>>
{
    [Header("Configuración")]
    [SerializeField] private Faction faction;

    [Header("Configuración independiente de nivel (testing)")]
    [SerializeField] private int standaloneBaseHealth = 100;
    private HealthComponent health;

    [Header("Sprite Renderers")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private SpriteRenderer effectRenderer;

    [Header("Apariencia de bases enemigas")]
    [SerializeField] private Sprite normalBaseSprite;
    [SerializeField] private Sprite specialBaseSprite;

    [SerializeField] private Color normalFallbackTint = Color.white;
    [SerializeField] private Color specialFallbackTint = new Color(1f, 0.5f, 0.2f);

    private Sprite defaultBaseSprite;

    [Header("Recursos")]
    [SerializeField] private ResourceSlot[] resources;
    [SerializeField] private int[] maxResources;
    private Coroutine passiveResourceGeneration;

    // Mejoras de tropas.
    [Header("Recursos necesarios para cada mejora y nivel")]
    [SerializeField] private int AttackLv1 = 1;
    [SerializeField] private int AttackLv2 = 3;
    [SerializeField] private int AttackLv3 = 5;
    [SerializeField] private int HealthLv1 = 1;
    [SerializeField] private int HealthLv2 = 3;
    [SerializeField] private int HealthLv3 = 5;
    [SerializeField] private int GatherLv1 = 1;
    [SerializeField] private int GatherLv2 = 3;
    [SerializeField] private int GatherLv3 = 5;

    // Esto tiene que ser público, no me lo toqueis.
    public int HealthLevelUpgrade = 0;
    public int GatheringLevelUpgrade = 0;
    public int AttackLevelUpgrade = 0;
    private const int MAX_UPGRADE_LEVEL = 3;


    [Header("Lógica de Spawner")]
    [SerializeField] private TroopPoolManager troopPoolManager;

    // Las invocaciones manuales son exclusivamente para aliados.
    [SerializeField] private List<TowerSummon> towerSummons;
    public ButtonCooldown[] buttons;

    private Mutex spawnerMutex = new Mutex();

    // Configuración de generación enemiga.
    private List<EnemySummons> enemyTroops = new List<EnemySummons>();

    private float enemySpawnInterval;
    private Coroutine enemySpawnCoroutine;

    private bool destructionHandled = false;

    [Header("Producción bajo ataque")]
    [SerializeField, Min(1f)] private float attackProductionMultiplier = 2f;
    [SerializeField, Min(0.1f)] private float attackedRecoveryDuration = 3f;

    private float attackedTimer;

    private bool IsUnderAttack => attackedTimer > 0f;

    private float ProductionMultiplier => IsUnderAttack ? attackProductionMultiplier : 1f;

    [Header("Debug - Invocación de tropas")]
    [SerializeField] private bool enableDebugTroopSpawning = true;
    [SerializeField] private Key debugSpawnKey = Key.T;
    [SerializeField] private List<DebugTroopEntry> debugTroops = new List<DebugTroopEntry>();

    [SerializeField] private Transform debugSpawnPoint;
    [SerializeField] private float debugSpawnRadius = 2f;

    private List<IObserver<GameEvent<int>>> _observers = new List<IObserver<GameEvent<int>>>();

    public Faction GetFaction() => faction;
    public HealthComponent GetHealth() => health;

    public int GetLeaves() => GetResourceAmount(Resource.FUNGUS);
    public int GetSpiderwebs() => GetResourceAmount(Resource.SPIDERWEBS);

    private EnemyBaseDefinition enemyBaseDefinition;
    private ATroop guardian;

    public void ConfigureEnemyBase(EnemyBaseDefinition definition) => enemyBaseDefinition = definition;

    public event Action<BaseSystem> OnBaseDestroyed;

    private int GetResourceAmount(Resource resource)
    {
        int index = GetResourceIndex(resource);

        if (index < 0)
            return 0;

        return resources[index].cantidad;
    }

    public bool IsDestroyed() => health != null && health.IsDead();

    private void Awake()
    {
        if (spriteRenderer != null)
            defaultBaseSprite = spriteRenderer.sprite;

        if (faction == Faction.ALLY && !GameTestMode.IsBehaviourTestScene)
            ApplyInitialResources();
    }

    private void Start()
    {
        if (troopPoolManager == null)
        {
            troopPoolManager = FindFirstObjectByType<TroopPoolManager>();
        }

        health = GetComponent<HealthComponent>();

        if (health != null)
            health.OnDamageTaken += HandleDamageTaken;

        LevelDefinition level = GameTestMode.IsBehaviourTestScene ? null : LevelSession.SelectedLevel;

        ConfigureBaseAppearance();

        if (health != null)
        {
            int initialHealth = standaloneBaseHealth;

            if (level != null)
            {
                if (faction == Faction.ALLY)
                    initialHealth = level.allyBaseHealth;
                else if (enemyBaseDefinition != null)
                    initialHealth = enemyBaseDefinition.health;
                else
                    initialHealth = 10;

                bool shouldFaceRight = transform.position.x < 0f;

                if (GetFaction() == Faction.ALLY)
                {
                    if (spriteRenderer != null) spriteRenderer.flipX = !shouldFaceRight;

                    if (effectRenderer != null) effectRenderer.flipX = !shouldFaceRight;

                    if (!shouldFaceRight) effectRenderer.gameObject.GetComponent<Transform>().localPosition = new Vector3(0.247f, -0.584f, -9.53f);
                }
                else if (GetFaction() == Faction.ENEMY)
                {
                    if (spriteRenderer != null) spriteRenderer.flipX = shouldFaceRight;

                    if (effectRenderer != null) effectRenderer.flipX = shouldFaceRight;
                }
            }

            health.Initialize(GetFaction(), initialHealth);
        }
        else
        {
            Debug.LogError("BaseSystem: No se ha encontrado HealthComponent.", this);
        }

        switch (faction)
        {
            case Faction.ALLY:
                buttons = FindObjectsByType<ButtonCooldown>(FindObjectsSortMode.InstanceID);
                Array.Sort(buttons, (a, b) => a.ButtonID.CompareTo(b.ButtonID));

                UITroopsGenerator generator = FindFirstObjectByType<UITroopsGenerator>();
                generator?.AddObserver(this);

                UITroopsUpgrade upgrades = FindFirstObjectByType<UITroopsUpgrade>();
                upgrades?.AddObserver(this);

                passiveResourceGeneration = StartCoroutine(GenerateResourcesPassively());
                break;

            case Faction.ENEMY:
                if (level != null)
                    ConfigureEnemySpawner();
                break;
        }
    }

    private void ConfigureBaseAppearance()
    {
        if (faction != Faction.ENEMY || enemyBaseDefinition == null || spriteRenderer == null)
            return;

        Sprite selectedSprite = enemyBaseDefinition.type switch
        {
            EnemyBaseType.NORMAL => normalBaseSprite,
            EnemyBaseType.SPECIAL => specialBaseSprite,
            _ => null
        };

        if (selectedSprite != null)
        {
            spriteRenderer.sprite = selectedSprite;
            spriteRenderer.color = Color.white;
        }
        else
        {
            spriteRenderer.sprite = defaultBaseSprite;
            spriteRenderer.color = enemyBaseDefinition.type == EnemyBaseType.SPECIAL ? specialFallbackTint : normalFallbackTint;
        }
    }

    #region RECURSOS

    private void ApplyInitialResources()
    {
        LevelDefinition level = LevelSession.SelectedLevel;

        if (level == null)
        {
            Debug.LogError("BaseSystem: No hay ningún nivel seleccionado.", this);
            return;
        }

        if (level.initialResources == null || resources == null)
        {
            Debug.LogWarning("BaseSystem: No se han configurado los recursos iniciales.", this);
            return;
        }

        foreach (ResourceSlot initialResource in level.initialResources)
        {
            int index = GetResourceIndex(initialResource.res);

            if (index < 0)
            {
                Debug.LogWarning($"No se encuentra el recurso {initialResource.res}.");
                continue;
            }

            int maximum = (maxResources != null && index < maxResources.Length) ? maxResources[index] : int.MaxValue;

            resources[index].cantidad = Mathf.Clamp(initialResource.cantidad, 0, maximum);
        }
    }

    private int GetResourceIndex(Resource resource)
    {
        if (resources == null)
            return -1;

        for (int i = 0; i < resources.Length; i++)
        {
            if (resources[i].res == resource)
                return i;
        }

        return -1;
    }

    private IEnumerator GenerateResourcesPassively()
    {
        int leavesIndex = GetResourceIndex(Resource.FUNGUS);

        while (true)
        {
            float elapsedTime = 0f;
            float cooldown = LevelSession.SelectedLevel.passiveCooldown;

            while (elapsedTime < cooldown)
            {
                elapsedTime += Time.deltaTime * ProductionMultiplier;
                yield return null;
            }

            resources[leavesIndex].cantidad += LevelSession.SelectedLevel.passiveAmount;

            UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHER_1, new ResourceSlot(Resource.FUNGUS, resources[leavesIndex].cantidad)));

            UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHERED_1, new ResourceSlot(Resource.FUNGUS, LevelSession.SelectedLevel.passiveAmount)));
        }
    }

    #endregion

    #region GENERACIÓN DE ENEMIGOS

    private void ConfigureEnemySpawner()
    {
        LevelDefinition level = LevelSession.SelectedLevel;

        if (level == null)
        {
            Debug.LogError("BaseSystem: No hay ningún nivel seleccionado para generar enemigos.", this);
            return;
        }

        if (enemyBaseDefinition == null)
        {
            Debug.LogError("BaseSystem: No se ha asignado la configuración de esta base enemiga.", this);
            return;
        }

        if (enemyBaseDefinition.spawnInterval <= 0f || enemyBaseDefinition.minSpawnAmount < 1 || enemyBaseDefinition.maxSpawnAmount < enemyBaseDefinition.minSpawnAmount)
        {
            Debug.LogError("BaseSystem: La configuración de generación de tropas no es válida.", this);
            return;
        }

        if (level.enemyTroops == null || level.enemyTroops.Length == 0)
        {
            Debug.LogWarning($"BaseSystem: El nivel {level.Name} no tiene tropas enemigas configuradas.", this);
            return;
        }

        enemySpawnInterval = enemyBaseDefinition.spawnInterval;

        enemyTroops.Clear();

        foreach (EnemySummons troop in level.enemyTroops)
        {
            if (troop.enemyTroop != null && troop.chance >= 0 && troop.chance <= 100)
                enemyTroops.Add(troop);
        }

        if (enemyTroops.Count == 0)
        {
            Debug.LogWarning($"BaseSystem: La lista de enemigos de {level.Name} no contiene definiciones válidas.", this);
            return;
        }

        Debug.Log(
            $"Spawner enemigo configurado. " +
            $"Nivel: {level.Name} | " +
            $"Tropas disponibles: {enemyTroops.Count} | " +
            $"Intervalo: {enemySpawnInterval}s"
        );

        enemySpawnCoroutine = StartCoroutine(SpawnCoroutine());
    }

    private IEnumerator SpawnCoroutine()
    {
        while (true)
        {
            float elapsedTime = 0f;

            while (elapsedTime < enemySpawnInterval)
            {
                if (IsDestroyed())
                    yield break;

                elapsedTime += Time.deltaTime * ProductionMultiplier;
                yield return null;
            }

            if (IsDestroyed())
                yield break;

            SpawnEnemyUnit();
        }
    }

    private void SpawnEnemyUnit()
    {
        if (faction != Faction.ENEMY || enemyTroops.Count == 0)
            return;

        int minAmount = enemyBaseDefinition.minSpawnAmount;
        int maxAmount = enemyBaseDefinition.maxSpawnAmount;
        int targetAmount = Utils.GetRandom(minAmount, maxAmount + 1);

        for (int i = 0; i < targetAmount; i++)
        {
            TroopDefinition definition = GetUnitToSpawn();

            if (definition == null)
                continue;

            SpawnConfiguredTroop(definition, false);

            if (i >= minAmount - 1)
            {
                float roll = Utils.GetRandom(0, 100);

                if (roll > LevelSession.SelectedLevel.chanceToSpawnMore)
                    break;
            }
        }
    }

    private TroopDefinition GetUnitToSpawn()
    {
        float totalProbability = 0f;

        foreach (var entry in enemyTroops)
        {
            if (entry.enemyTroop != null)
                totalProbability += entry.chance;
        }

        if (totalProbability > 100f)
        {
            Debug.LogWarning($"[BaseSystem] La suma de probabilidades es {totalProbability} (>100).");
        }

        float roll = Utils.GetRandomFloat(0f, 100f);
        float cumulative = 0f;

        foreach (var entry in enemyTroops)
        {
            if (entry.enemyTroop == null) continue;

            cumulative += entry.chance;

            if (roll <= cumulative)
                return entry.enemyTroop;
        }

        // Si no entra en ninguna probabilidad, se emplea el barril por defecto.
        return LevelSession.SelectedLevel.defaultTroop;
    }

    private void StopEnemySpawner()
    {
        if (enemySpawnCoroutine != null)
        {
            StopCoroutine(enemySpawnCoroutine);
            enemySpawnCoroutine = null;
        }
    }

    #endregion

    #region MINIBOSS

    public void ConfigureGuardian(ATroop miniBoss) =>  guardian = miniBoss;

    public ATroop GetLivingGuardian()
    {
        if (guardian == null || !guardian.gameObject.activeInHierarchy)
            return null;

        HealthComponent guardianHealth = guardian.GetHealth();

        if (guardianHealth == null || guardianHealth.IsDead())
            return null;

        return guardian;
    }

    public bool IsProtected() => GetLivingGuardian() != null;

    #endregion

    #region DEBUG Y TESTING

    private ATroop SpawnConfiguredTroop(TroopDefinition definition, Vector3? spawnPosition = null)
    {
        if (definition == null)
        {
            Debug.LogWarning("No se puede invocar una tropa sin definición.", this);
            return null;
        }

        if (!GameTestMode.IsBehaviourTestScene)
        {
            Debug.LogWarning("SpawnConfiguredTroop está utilizando la implementación de debug fuera de la escena de pruebas.", this);
            return null;
        }

        // Buscar el prefab asociado a la definición.
        DebugTroopEntry entry = debugTroops.Find(troop => troop != null && troop.definition == definition);

        if (entry == null || entry.prefab == null)
        {
            Debug.LogWarning($"No existe un prefab configurado para la tropa {definition.name}.", this);
            return null;
        }

        Vector3 position = spawnPosition ?? transform.position;

        // Instanciar directamente el prefab, sin utilizar el pool.
        ATroop troop = Instantiate(entry.prefab, position, entry.prefab.transform.rotation);

        if (troop == null)
        {
            Debug.LogError($"No se pudo instanciar la tropa {definition.name}.", this);
            return null;
        }

        // Inicializar la tropa como unidad independiente.
        EnemyBaseType baseType = enemyBaseDefinition != null ? enemyBaseDefinition.type : EnemyBaseType.NORMAL;

        troop.Initialize(definition, faction, null, baseType);

        return troop;
    }

    private void SpawnAllDebugTroops()
    {
        if (faction != Faction.ENEMY)
            return;

        if (debugTroops == null || debugTroops.Count == 0)
        {
            Debug.LogWarning("No hay tropas configuradas en la lista de debug.", this);
            return;
        }

        Vector3 origin = debugSpawnPoint != null ? debugSpawnPoint.position : transform.position;

        int spawnedCount = 0;

        for (int i = 0; i < debugTroops.Count; i++)
        {
            DebugTroopEntry entry = debugTroops[i];

            if (entry == null || entry.definition == null || entry.prefab == null)
            {
                Debug.LogWarning($"La entrada {i} de la lista de debug está incompleta.", this);
                continue;
            }

            // Distribuir las tropas alrededor del punto de aparición.
            float angle = i * Mathf.PI * 2f / debugTroops.Count;

            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * debugSpawnRadius;

            Vector3 desiredPosition = origin + offset;

            // Buscar una posición válida sobre el NavMesh.
            if (!NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"No se encontró una posición válida para {entry.definition.name}.", this);
                continue;
            }

            ATroop troop = SpawnConfiguredTroop(entry.definition, hit.position);

            if (troop != null)
                spawnedCount++;
        }

        Debug.Log($"Invocación de debug completada: {spawnedCount}/{debugTroops.Count} tropas creadas.", this);
    }

    #endregion

    #region GENERACIÓN Y MEJORA DE TROPAS 

    public void UpgradeUnit(int id = 0)
    {
        int spiderwebIndex = GetResourceIndex(Resource.SPIDERWEBS);
        int spiderwebsAmount = GetSpiderwebs();
        switch (id)
        {
            case 0:
                switch (HealthLevelUpgrade)
                {
                    case 0:
                        if (spiderwebsAmount < HealthLv1)
                            return;
                        resources[spiderwebIndex].cantidad -= HealthLv1;
                        HealthLevelUpgrade += 1;
                        Debug.Log("Vida nivel 1");
                        break;
                    case 1:
                        if (spiderwebsAmount < HealthLv2)
                            return;
                        resources[spiderwebIndex].cantidad -= HealthLv2;
                        HealthLevelUpgrade += 1;
                        Debug.Log("Vida nivel 2");
                        break;

                    case 2:
                        if (spiderwebsAmount < HealthLv3)
                            return;
                        resources[spiderwebIndex].cantidad -= HealthLv3;
                        HealthLevelUpgrade += 1;
                        Debug.Log("Vida nivel 3");
                        break;
                    case MAX_UPGRADE_LEVEL:
                        Debug.Log("No hay mas mejoras de vida disponibles");
                        break;
                }
                break;
            case 1:
                switch (AttackLevelUpgrade)
                {
                    case 0:
                        if (spiderwebsAmount < AttackLv1)
                            return;
                        resources[spiderwebIndex].cantidad -= AttackLv1;
                        AttackLevelUpgrade += 1;
                        Debug.Log("Ataque nivel 1");
                        break;
                    case 1:
                        if (spiderwebsAmount < AttackLv2)
                            return;
                        resources[spiderwebIndex].cantidad -= AttackLv2;
                        AttackLevelUpgrade += 1;
                        Debug.Log("Ataque nivel 2");
                        break;

                    case 2:
                        if (spiderwebsAmount < AttackLv3)
                            return;
                        resources[spiderwebIndex].cantidad -= AttackLv3;
                        AttackLevelUpgrade += 1;
                        Debug.Log("Ataque nivel 3");
                        break;
                    case MAX_UPGRADE_LEVEL:
                        Debug.Log("No hay mas mejoras de ataque disponibles");
                        break;
                }
                break;

            case 2:
                switch (GatheringLevelUpgrade)
                {
                    case 0:
                        if (spiderwebsAmount < GatherLv1)
                            return;
                        resources[spiderwebIndex].cantidad -= GatherLv1;
                        GatheringLevelUpgrade += 1;
                        Debug.Log("Gathering nivel 1");
                        break;
                    case 1:
                        if (spiderwebsAmount < GatherLv2)
                            return;
                        resources[spiderwebIndex].cantidad -= GatherLv2;
                        GatheringLevelUpgrade += 1;
                        Debug.Log("Gathering nivel 2");
                        break;

                    case 2:
                        if (spiderwebsAmount < GatherLv3)
                            return;
                        resources[spiderwebIndex].cantidad -= GatherLv3;
                        GatheringLevelUpgrade += 1;
                        Debug.Log("Gathering nivel 3");
                        break;
                    case MAX_UPGRADE_LEVEL:
                        Debug.Log("No hay mas mejoras de ataque disponibles");
                        break;
                }
                break;
        }
    }
    // Aumenta las características de las tropas.
    public void AdjustTroopUpgrades(TroopDefinition definition)
    {
        if(definition.type == TroopType.GATHERER)
        {
            switch(GatheringLevelUpgrade)
            {
                case 0:
                    Debug.Log("No hay mejora de recoleccion");
                    break;
                case 1:
                    Debug.Log("Mejora de recoleccion 1");
                    definition.GatheringLevel += 1;
                    break;
                case 2:
                    Debug.Log("Mejora de recoleccion 2");
                    definition.GatheringLevel += 1;
                    break;
                case 3:
                    Debug.Log("Mejora de recoleccion 3");
                    definition.GatheringLevel += 1;
                    break;
            }
        }
        // Mejora de vida.
        if (definition.type == TroopType.TANK)
        {
            switch (HealthLevelUpgrade)
            {
                case 0:
                    Debug.Log("No hay mejora de vida");
                    break;
                case 1:
                    Debug.Log("Mejora de vida de 50");
                    definition.maxHealth += 50;
                    break;
                case 2:
                    Debug.Log("Mejora de vida de 100");
                    definition.maxHealth += 100;
                    break;
                case 3:
                    Debug.Log("Mejora de vida de 150");
                    definition.maxHealth += 150;
                    break;
            }
        }
        else
        {
            switch (HealthLevelUpgrade)
            {
                case 0:
                    Debug.Log("No hay mejora de vida");
                    break;
                case 1:
                    Debug.Log("Mejora de vida de 20");
                    definition.maxHealth += 20;
                    break;
                case 2:
                    Debug.Log("Mejora de vida de 50");
                    definition.maxHealth += 50;
                    break;
                case 3:
                    Debug.Log("Mejora de vida de 80");
                    definition.maxHealth += 80;
                    break;
            }
        }

        // Mejora de ataque.
        switch (AttackLevelUpgrade)
        {
            case 0:
                Debug.Log("No hay ataque de vida");
                break;
            case 1:
                Debug.Log("Mejora de ataque de 50");
                definition.strength += 10;
                break;
            case 2:
                Debug.Log("Mejora de ataque de 100");
                definition.strength += 25;
                break;
            case 3:
                Debug.Log("Mejora de ataque de 150");
                definition.strength += 40;
                break;
        }
    }

    // Este método sigue siendo el punto de entrada para las invocaciones manuales de las tropas aliadas.
    public void SpawnUnit(int id = 0)
    {
        if (faction != Faction.ALLY)
            return;

        // buttons[id].OnButtonPressed();

        if (towerSummons == null || id < 0 || id >= towerSummons.Count)
        {
            Debug.LogWarning("ID fuera de los límites de la lista.");
            return;
        }

        if (buttons[id].OnCoolDown)
            return;

        TroopDefinition definition = towerSummons[id].towerInfo;

        if (definition == null)
        {
            Debug.LogWarning($"No hay una definición asignada para la tropa {id}.");
            return;
        }

        SpawnConfiguredTroop(definition, true);
    }

    // Método común para invocar tropas de cualquiera de las facciones.
    private ATroop SpawnConfiguredTroop(TroopDefinition definition, bool consumeLeaves)
    {
        spawnerMutex.WaitOne();

        try
        {
            if (definition == null)
            {
                Debug.LogWarning("La definición de tropa es nula.");
                return null;
            }

            if (troopPoolManager == null)
                troopPoolManager = FindFirstObjectByType<TroopPoolManager>();

            if (troopPoolManager == null)
            {
                Debug.LogError("No se ha encontrado TroopPoolManager.");
                return null;
            }

            int leavesIndex = -1;

            // Solo las tropas aliadas consumen recursos.
            if (consumeLeaves)
            {
                leavesIndex = GetResourceIndex(Resource.FUNGUS);

                if (leavesIndex < 0 || resources[leavesIndex].cantidad < definition.recursos[0].cantidad)
                {
                    Debug.LogWarning($"No se puede crear {definition.Name}: no hay suficientes hojas.");

                    //UpdateObservers(new GameEvent<int>(LogicEvent.NOT_ENOUGH_RESOURCES,definition.ID));

                    buttons[definition.ID].StartNotEnough();
                    return null;
                }
            }

            EnemyBaseType baseType = faction == Faction.ENEMY && enemyBaseDefinition != null ? enemyBaseDefinition.type : EnemyBaseType.NORMAL;

            if (faction == Faction.ALLY)
                AdjustTroopUpgrades(definition);

            ATroop troop = troopPoolManager.Spawn(definition, faction, transform.position, baseType);

            if (troop == null)
            {
                Debug.LogWarning("No se ha podido invocar la tropa. Comprueba que el pool tenga objetos disponibles o que la tropa no supere el límite permitido.");
                return null;
            }

            if (consumeLeaves)
            {
                resources[leavesIndex].cantidad -= definition.recursos[0].cantidad;

                UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHER_1, new ResourceSlot(Resource.FUNGUS, resources[leavesIndex].cantidad)));

                UpdateObservers(new GameEvent<int>(LogicEvent.TROOP_PLACED, definition.ID));

                buttons[definition.ID].PressSucess();

                Debug.Log($"Tropa aliada creada: {definition.Name}. Hojas restantes: {resources[leavesIndex].cantidad}");
            }
            else
            {
                Debug.Log($"Tropa enemiga creada: {definition.Name}");
            }

            return troop;
        }
        finally
        {
            spawnerMutex.ReleaseMutex();
        }
    }

    public void SpawnBossReinforcements(int amount)
    {
        if (faction != Faction.ENEMY || amount <= 0 || IsDestroyed())
            return;

        if (enemyTroops == null || enemyTroops.Count == 0)
        {
            Debug.LogWarning("No hay tropas enemigas configuradas para los refuerzos del jefe.", this);
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            TroopDefinition definition = GetUnitToSpawn();

            if (definition == null)
                continue;

            SpawnConfiguredTroop(definition, false);
        }
    }

    #endregion

    #region UPDATE Y DESTRUCCIÓN

    private void Update()
    {
        // 1. La destrucción de la base debe comprobarse en TODAS las escenas.
        if (IsDestroyed() && !destructionHandled)
        {
            HandleDestruction();
            return;
        }

        if (attackedTimer > 0f)
            attackedTimer = Mathf.Max(0f, attackedTimer - Time.deltaTime);

        // 2. Invocación múltiple de tropas: EXCLUSIVA de la escena de testing.
        if (GameTestMode.IsBehaviourTestScene && faction == Faction.ENEMY && enableDebugTroopSpawning && Utils.KeyPressed(debugSpawnKey))
        {
            SpawnAllDebugTroops();
        }

        // 3. Invocaciones manuales de la base aliada.
        // Se mantienen disponibles también durante las partidas normales.
        /*
        if (faction == Faction.ALLY && towerSummons != null)
        {
            for (int i = 0; i < towerSummons.Count; i++)
            {
                if (Utils.KeyPressed(towerSummons[i].key))
                    SpawnUnit(i);
            }
        }
        */
    }

    private void HandleDamageTaken(int damage)
    {
        if (IsDestroyed())
            return;

        attackedTimer = attackedRecoveryDuration;
    }

    private void HandleDestruction()
    {
        if (destructionHandled)
            return;

        destructionHandled = true;
        StopEnemySpawner();

        if (faction == Faction.ENEMY)
            OnBaseDestroyed?.Invoke(this);

        else if (faction == Faction.ALLY)
        {
            GameObject controllerObject = GameObject.FindGameObjectWithTag("GameFlowController");
            GameFlowController gfc = controllerObject != null ? controllerObject.GetComponent<GameFlowController>() : null;
            Debug.Log("GameFlow encontrado :" + gfc != null);

            gfc?.TriggerDefeat();
        }

        health.Die();
    }

    private void OnDestroy()
    {
        if (health != null)
            health.OnDamageTaken -= HandleDamageTaken;
    }

    #endregion

    #region PATRÓN OBSERVER

    public void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent == LogicEvent.SPAWN_TROOP_REQUEST && faction == Faction.ALLY)
            SpawnUnit(data.data);


        if (data.logicEvent == LogicEvent.UPGRADE_TROOP_REQUEST)
            UpgradeUnit(data.data);

    }

    public void UpdateObserver(GameEvent<ResourceSlot> data)
    {
        if (faction != Faction.ALLY)
            return;

        if (data.logicEvent != LogicEvent.RESOURCE_GATHER_1 && data.logicEvent != LogicEvent.RESOURCE_GATHER_2)
            return;

        if (data.logicEvent == LogicEvent.UPGRADE_TROOP_REQUEST)
            return;

        int index = GetResourceIndex(data.data.res);

        if (index < 0)
            return;

        int maximum = (maxResources != null && index < maxResources.Length) ? maxResources[index] : int.MaxValue;

        resources[index].cantidad = Utils.Clamp(resources[index].cantidad + data.data.cantidad, 0, maximum);

        UpdateObservers(new GameEvent<ResourceSlot>(data.logicEvent, new ResourceSlot(data.data.res, resources[index].cantidad)));


        switch (data.data.res)
        {
            case Resource.FUNGUS: 
                UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHERED_1, new ResourceSlot(Resource.FUNGUS, data.data.cantidad)));
            break;

            case Resource.SPIDERWEBS:
                UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHERED_2, new ResourceSlot(Resource.SPIDERWEBS, data.data.cantidad)));
            break;
        }

        Debug.Log($"Ahora tengo {resources[index].cantidad} del recurso " + resources[index].res);
    }

    public void UpdateObservers(GameEvent<int> data)
    {
        foreach (IObserver<GameEvent<int>> obs in _observers)
        {
            obs?.UpdateObserver(data);
        }
    }
    public void AddObserver(IObserver<GameEvent<int>> obs) => _observers.Add(obs);
    public void RemoveObserver(IObserver<GameEvent<int>> obs) => _observers.Remove(obs);

    #endregion
}