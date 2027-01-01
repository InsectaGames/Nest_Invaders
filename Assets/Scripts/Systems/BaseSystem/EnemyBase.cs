using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

[System.Serializable]
public class DebugTroopEntry
{
    public TroopDefinition definition;
    public ATroop prefab;
}

public class EnemyBase : BaseSystem
{
    [Header("Apariencia de bases enemigas")]
    [SerializeField] private Sprite normalBaseSprite;
    [SerializeField] private Sprite specialBaseSprite;
    [SerializeField] private Color normalFallbackTint = Color.white;
    [SerializeField] private Color specialFallbackTint = new(1f, 0.5f, 0.2f);

    [Header("Debug - Invocación de tropas")]
    [SerializeField] private bool enableDebugTroopSpawning = true;
    [SerializeField] private Key debugSpawnKey = Key.T;
    [SerializeField] private List<DebugTroopEntry> debugTroops = new();
    [SerializeField] private Transform debugSpawnPoint;
    [SerializeField] private float debugSpawnRadius = 2f;

    private Sprite defaultBaseSprite;
    private EnemyBaseDefinition enemyBaseDefinition;
    private ATroop guardian;
    private readonly List<EnemySummons> enemyTroops = new();
    private float enemySpawnInterval;
    private Coroutine enemySpawnCoroutine;

    public EnemyBaseType GetEnemyBaseType() => (enemyBaseDefinition != null) ? enemyBaseDefinition.type : EnemyBaseType.NORMAL;

    private bool forcedSummon;

    private Tutorial_canvas tutorialCanvas;
    private EnemyTutorialCanvas enemyTutorialCanvas;

    public bool IsTutorialInvulnerable
    {
        get
        {
            if (LevelSession.SelectedLevel == null || !LevelSession.SelectedLevel._tutorial)
                return false;

            return (tutorialCanvas != null && !tutorialCanvas.IsTutorialCompleted) ||
                (enemyTutorialCanvas != null && enemyTutorialCanvas.IsTutorialRunning);
        }
    }

    protected override void Awake()
    {
        base.Awake();

        forcedSummon = IsFirstTroopForced();
        
        tutorialCanvas = FindFirstObjectByType<Tutorial_canvas>(FindObjectsInactive.Include);
        enemyTutorialCanvas = FindFirstObjectByType<EnemyTutorialCanvas>(FindObjectsInactive.Include);

        if (spriteRenderer != null)
            defaultBaseSprite = spriteRenderer.sprite;
    }

    public override void ConfigureEnemyBase(EnemyBaseDefinition definition)
    {
        enemyBaseDefinition = definition;
    }

    protected override int GetInitialHealth(LevelDefinition level)
    {
        if (level == null)
            return 100;

        return enemyBaseDefinition != null ? enemyBaseDefinition.health : 10;
    }

    protected override void InitializeFaction(LevelDefinition level)
    {
        ConfigureBaseAppearance();

        if (level != null)
            ConfigureEnemySpawner();
    }

    private bool IsFirstTroopForced()
    {
        LevelDefinition level = LevelSession.SelectedLevel;
        return level != null ? level.forcedFirstTroop != null : false;
    }

    private void ConfigureBaseAppearance()
    {
        if (enemyBaseDefinition == null || spriteRenderer == null)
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

    #region SPAWNER

    private void ConfigureEnemySpawner()
    {
        LevelDefinition level = LevelSession.SelectedLevel;

        if (level == null)
        {
            Debug.LogError("BaseSystem: No se ha asignado un nivel para generar enemigos.", this);
            return;
        }

        if (enemyBaseDefinition == null)
        {
            Debug.LogError("BaseSystem: No se ha asignado la configuración de esta base enemiga.", this);
            return;
        }

        if (enemyBaseDefinition.spawnInterval <= 0f || enemyBaseDefinition.minSpawnAmount < 1)// ||
            //enemyBaseDefinition.maxSpawnAmount < enemyBaseDefinition.minSpawnAmount)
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

        Debug.Log($"Spawner enemigo configurado. Nivel: {level.Name} | Tropas disponibles: {enemyTroops.Count} | Intervalo: {enemySpawnInterval}s");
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
        if (faction != Faction.ENEMY)
            return;

        // PRIMERO: gestionar la tropa forzada.
        // No comprobamos enemyTroops.Count porque un boss puede no estar en esa lista.
        if (forcedSummon)
        {
            TroopDefinition forcedTroop = LevelSession.SelectedLevel.forcedFirstTroop;

            if (forcedTroop == null)
            {
                Debug.LogWarning("No hay una tropa forzada configurada.");
                forcedSummon = false;
                return;
            }

            if (enemyTutorialCanvas == null || enemyTutorialCanvas.eP == null)
            {
                Debug.LogError("EnemyTutorialCanvas o EnemyParser no están asignados.");
                return;
            }

            EnemyTextData enemyData =
                enemyTutorialCanvas.eP.GetEnemy(forcedTroop.NameTroop);

            if (enemyData.nameTroop == null)
            {
                Debug.LogWarning($"No se encontraron datos para: {forcedTroop.NameTroop}");
                forcedSummon = false;
                return;
            }

            // CASO ESPECIAL: BOSS.
            if (enemyData.isBoss)
            {
                Debug.Log($"Boss detectado: {enemyData.nameTroop}. No se realizará Spawn.");

                forcedSummon = false;

                // Lanzar directamente el tutorial.
                enemyTutorialCanvas.TriggerEnemyTutorial(forcedTroop);

                return;
            }

            // CASO NORMAL: enemigo que sí debe aparecer mediante la base.
            Debug.Log($"Generando enemigo forzado: {forcedTroop.NameTroop}");

            SpawnConfiguredTroop(forcedTroop);

            enemyTutorialCanvas.TriggerEnemyTutorial(forcedTroop);

            forcedSummon = false;

            return;
        }

        // A partir de aquí, spawns normales.
        if (enemyTroops.Count == 0)
            return;

        int minAmount = enemyBaseDefinition.minSpawnAmount;
        int maxAmount = enemyBaseDefinition.maxSpawnAmount;
        int targetAmount = Utils.GetRandom(minAmount, maxAmount + 1);

        for (int i = 0; i < targetAmount; i++)
        {
            TroopDefinition definition = GetUnitToSpawn();

            if (definition == null)
                continue;

            SpawnConfiguredTroop(definition);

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
        
        foreach (EnemySummons entry in enemyTroops)
            if (entry.enemyTroop != null)
                totalProbability += entry.chance;

        if (totalProbability > 100f)
            Debug.LogWarning($"[EnemyBase] La suma de probabilidades es {totalProbability} (>100).");

        float roll = Utils.GetRandomFloat(0f, 100f);
        float cumulative = 0f;

        foreach (EnemySummons entry in enemyTroops)
        {
            if (entry.enemyTroop == null)
                continue;

            cumulative += entry.chance;
            if (roll <= cumulative)
                return entry.enemyTroop;
        }

        return LevelSession.SelectedLevel.defaultTroop;
    }

    private void SpawnConfiguredTroop(TroopDefinition definition)
    {
        if (definition == null)
        {
            Debug.LogWarning("La definición de tropa enemiga es nula.", this);
            return;
        }

        EnemyBaseType baseType = enemyBaseDefinition != null ? enemyBaseDefinition.type : EnemyBaseType.NORMAL;

         if (baseType == EnemyBaseType.SPECIAL)
        {
            definition = GetSpecialTroopDefinition(definition);

            if (definition == null)
                return;
        }

        ATroop troop = SpawnTroopFromPool(definition, baseType);

        if (troop == null)
            Debug.LogWarning("No se ha podido invocar la tropa enemiga.", this);
        else
            Debug.Log($"Tropa enemiga creada: {definition.NameTroop}");
    }

    protected override void UpdateFaction()
    {
        if (GameTestMode.IsBehaviourTestScene && enableDebugTroopSpawning && Utils.KeyPressed(debugSpawnKey))
        {
            SpawnAllDebugTroops();
        }
    }

    protected override void StopFactionSystems()
    {
        if (enemySpawnCoroutine != null)
        {
            StopCoroutine(enemySpawnCoroutine);
            enemySpawnCoroutine = null;
        }
    }

    private TroopDefinition GetSpecialTroopDefinition(TroopDefinition normalDefinition)
    {
        if (normalDefinition == null)
            return null;

        TroopDefinition[] specialTroops = LevelSession.SelectedLevel.specialEnemyTroops;

        if (specialTroops == null)
            return null;

        int specialID = normalDefinition.ID - 100;

        foreach (TroopDefinition specialTroop in specialTroops)
        {
            if (specialTroop != null && specialTroop.ID == specialID)
                return specialTroop;
        }

        Debug.LogError($"[EnemyBase] No se ha encontrado la variante especial de {normalDefinition.NameTroop}. ID esperado: {specialID}.", this);

        return null;
    }

    #endregion

    #region BOSS

    public override void ConfigureGuardian(ATroop miniBoss) => guardian = miniBoss;

    public override ATroop GetLivingGuardian()
    {
        if (guardian == null || !guardian.gameObject.activeInHierarchy)
            return null;

        HealthComponent guardianHealth = guardian.GetHealth();

        if (guardianHealth == null || guardianHealth.IsDead())
            return null;

        return guardian;
    }

    public override bool IsProtected() => GetLivingGuardian() != null;

    public override void SpawnBossReinforcements(int amount)
    {
        if (faction != Faction.ENEMY || amount <= 0 || IsDestroyed())
            return;

        if (enemyTroops.Count == 0)
        {
            Debug.LogWarning("No hay tropas enemigas configuradas para los refuerzos del jefe.", this);
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            TroopDefinition definition = GetUnitToSpawn();

            if (definition != null)
                SpawnConfiguredTroop(definition);
        }
    }

    #endregion

    #region DEBUG

    private ATroop SpawnDebugTroop(TroopDefinition definition, Vector3? spawnPosition = null)
    {
        if (definition == null)
        {
            Debug.LogWarning("No se puede invocar una tropa sin definición.", this);
            return null;
        }

        if (!GameTestMode.IsBehaviourTestScene)
        {
            Debug.LogWarning("La invocación directa solo está disponible en escenas de pruebas.", this);
            return null;
        }

        DebugTroopEntry entry = debugTroops.Find(t => t != null && t.definition == definition);

        if (entry == null || entry.prefab == null)
        {
            Debug.LogWarning($"No existe un prefab configurado para la tropa {definition.name}.", this);
            return null;
        }

        Vector3 position = spawnPosition ?? transform.position;
        ATroop troop = Instantiate(entry.prefab, position, entry.prefab.transform.rotation);

        if (troop == null)
        {
            Debug.LogError($"No se pudo instanciar la tropa {definition.name}.", this);
            return null;
        }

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

            float angle = i * Mathf.PI * 2f / debugTroops.Count;
            Vector3 offset = new(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            Vector3 desiredPosition = origin + offset * debugSpawnRadius;

            if (!NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"No se encontró una posición válida para {entry.definition.name}.", this);
                continue;
            }

            if (SpawnDebugTroop(entry.definition, hit.position) != null)
                spawnedCount++;
        }

        Debug.Log($"Invocación de debug completada: {spawnedCount}/{debugTroops.Count} tropas creadas.", this);
    }

    #endregion
}