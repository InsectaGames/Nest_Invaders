using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using System;
using System.Collections;

public class LevelGameplayInitializer : MonoBehaviour
{
    [Header("Puntos de aparición")]
    [SerializeField] private Transform allyBaseSpawnPoint;
    [SerializeField] private Transform enemyBaseSpawnPoint;
    [SerializeField] private Transform resourceAreaSpawnPoint;

    public GameObject AllyBaseInstance { get; private set; }
    public GameObject EnemyBaseInstance { get; private set; }
    public List<GameObject> EnemyBaseInstances { get; private set; } = new List<GameObject>();
    public GameObject ResourceAreaInstance { get; private set; }

    private readonly HashSet<BaseSystem> destroyedEnemyBases = new();
    private GameFlowController gameFlowController;
    private readonly List<BaseSystem> enemyBaseSystems = new();

    private EnemyTutorialCanvas tutorialCanvas;

    private void Awake()
    {
        if (GameTestMode.IsBehaviourTestScene)
        {
            Debug.Log("Arena de pruebas: las bases se configuran manualmente desde el Editor.");
            return;
        }

        LevelDefinition level = LevelSession.SelectedLevel;

        if (level == null)
        {
            Debug.LogError("LevelGameplayInitializer: No hay ningún nivel seleccionado.", this);
            return;
        }

        tutorialCanvas = FindFirstObjectByType<EnemyTutorialCanvas>(FindObjectsInactive.Include);

        GameObject controllerObject = GameObject.FindGameObjectWithTag("GameFlowController");
        gameFlowController = FindFirstObjectByType<GameFlowController>();

        if (gameFlowController == null)
            Debug.LogError("LevelGameplayInitializer: No se ha encontrado GameFlowController.", this);

        Vector2 allyPosition = level.AllyBaseLocation;
        Vector2 resourceAreaPosition = level.GatherPointLocation;

        EnemyBaseDefinition[] enemyDefinitions = GetEnemyBaseDefinitions(level);

        AllyBaseInstance = SpawnBase(level.allyBase, allyPosition, "aliada");

        foreach (EnemyBaseDefinition definition in enemyDefinitions)
        {
            GameObject instance = SpawnBase(level.enemyBase, definition.position, definition.type.ToString());

            if (instance == null)
                continue;

            BaseSystem baseSystem = instance.GetComponent<BaseSystem>();

            if (baseSystem == null)
            {
                Debug.LogError("El prefab de la base enemiga necesita un componente BaseSystem.", instance);
                Destroy(instance);
                continue;
            }

            baseSystem.ConfigureEnemyBase(definition);
            baseSystem.OnBaseDestroyed += HandleEnemyBaseDestroyed;

            EnemyBaseInstances.Add(instance);
            enemyBaseSystems.Add(baseSystem);
        }

        EnemyBaseInstance = EnemyBaseInstances.Count > 0 ? EnemyBaseInstances[0] : null;

        if (level.IsMidBossStage)
        {
            foreach (BaseSystem enemyBase in enemyBaseSystems)
            {
                SpawnMidBoss(level, enemyBase, allyPosition);
            }
        }

        ResourceAreaInstance = SpawnBase(level.resourceArea, resourceAreaPosition, "recursos");

        Debug.Log($"Gameplay inicializado para: {level.Name}. Bases enemigas: {EnemyBaseInstances.Count}");
    }

    private EnemyBaseDefinition[] GetEnemyBaseDefinitions(LevelDefinition level) => level.enemyBases;

    private void HandleEnemyBaseDestroyed(BaseSystem destroyedBase)
    {
        if (destroyedBase == null || !enemyBaseSystems.Contains(destroyedBase))
            return;

        if (!destroyedEnemyBases.Add(destroyedBase))
            return;

        Debug.Log($"Base enemiga destruida: {destroyedEnemyBases.Count}/{enemyBaseSystems.Count}");

        if (destroyedEnemyBases.Count >= enemyBaseSystems.Count)
        {
            if (gameFlowController == null)
            {
                Debug.LogError("No se puede activar la victoria: GameFlowController es null.");
                return;
            }

            Debug.Log("Todas las bases enemigas han sido destruidas. Activando victoria.");
            gameFlowController.TriggerVictory();
        }
    }

    private GameObject SpawnBase(GameObject prefab, Vector2 position, string baseName)
    {
        if (prefab == null)
        {
            Debug.LogError($"No se ha asignado el prefab de la base {baseName}.", this);
            return null;
        }

        GameObject instance = Instantiate(prefab, position, Quaternion.identity);

        return instance;
    }

    private void SpawnMidBoss(LevelDefinition level, BaseSystem protectedBase, Vector2 allyPosition)
    {
        if (level.bossPrefab == null)
        {
            Debug.LogError($"El nivel {level.Name} tiene IsMidBossStage activo, pero no tiene bossPrefab asignado.", this);
            return;
        }

        if (protectedBase == null)
            return;

        Vector2 enemyPosition = protectedBase.transform.position;

        // Dirección desde la base enemiga hacia la base aliada.
        Vector2 direction = (allyPosition - enemyPosition).normalized;

        if (direction.sqrMagnitude < 0.01f)
            direction = Vector2.left;

        Vector3 desiredPosition = (Vector3) enemyPosition + (Vector3) (direction * level.midBossSpawnDistance);

        if (!NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, 5f, NavMesh.AllAreas))
        {
            Debug.LogError($"No se ha encontrado una posición válida en el NavMesh para el mini jefe de {protectedBase.name}.", this);
            return;
        }

        GameObject bossObject = Instantiate(level.bossPrefab, hit.position, Quaternion.identity);

        ATroop bossTroop = bossObject.GetComponent<ATroop>();
        SpringMiniBossTroop miniBoss = bossObject.GetComponent<SpringMiniBossTroop>();

        if (bossTroop == null || miniBoss == null)
        {
            Debug.LogError("El prefab del mini jefe necesita ATroop y SpringMiniBossTroop en su objeto raíz.", bossObject);
            Destroy(bossObject);
            return;
        }

        TroopDefinition definition = bossTroop.GetDefinition();

        if (definition == null || definition.type != TroopType.SPRING_MINIBOSS)
        {
            Debug.LogError("El prefab del mini jefe necesita una TroopDefinition de tipo SPRING_MINIBOSS.", bossObject);
            Destroy(bossObject);
            return;
        }

        // Asignar la base que debe proteger antes de inicializar su comportamiento.
        miniBoss.ConfigureProtectedBase(protectedBase);
        protectedBase.ConfigureGuardian(bossTroop);

        // Obtener la variante de la base protegida.
        EnemyBase enemyBase = protectedBase.GetComponent<EnemyBase>();
        EnemyBaseType baseType = enemyBase != null ? enemyBase.GetEnemyBaseType() : EnemyBaseType.NORMAL;

        // Inicializar el ciempiés con la variante correspondiente.
        bool bossInitialized = bossTroop.Initialize(definition, Faction.ENEMY, null, baseType);
        LevelDefinition currentLevel = LevelSession.SelectedLevel;
        if (bossInitialized && currentLevel != null && currentLevel.ID != 5)
        {
            StartCoroutine(BossTutorialCoroutine(definition));
        }
    }

    private IEnumerator BossTutorialCoroutine(TroopDefinition definition)
    {
        yield return new WaitForSeconds(0.5f);

        tutorialCanvas?.TriggerEnemyTutorial(definition);
    }
}