using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public struct TowerSummon
{
    public TroopDefinition towerInfo;
    public Key key;
}



public class AllyBase : BaseSystem 
{
    [Header("Recursos")]
    [SerializeField] private ResourceSlot[] resources;
    [SerializeField] private int[] maxResources;
    private Coroutine passiveResourceGeneration;

    [Header("Recursos necesarios para cada mejora y nivel")]
    private const int AttackLv1 = 1;
    private const int AttackLv2 = 3;
    private const int AttackLv3 = 5;
    private const int HealthLv1 = 1;
    private const int HealthLv2 = 3;
    private const int HealthLv3 = 5;
    private const int GatherLv1 = 1;
    private const int GatherLv2 = 3;
    private const int GatherLv3 = 5;

    // Esto tiene que ser público, no me lo toqueis.
    public int HealthLevelUpgrade = 0;
    public int GatheringLevelUpgrade = 0;
    public int AttackLevelUpgrade = 0;
    private const int MAX_UPGRADE_LEVEL = 3;

    [Header("Invocación aliada")]
    [SerializeField] private List<TowerSummon> towerSummons;
    public ButtonCooldown[] buttons;

    private readonly System.Threading.Mutex spawnerMutex = new();
    private readonly List<IObserver<GameEvent<bool>>> observers = new();


    protected override void Awake()
    {
        base.Awake();

        if (!GameTestMode.IsBehaviourTestScene)
            ApplyInitialResources();
    }

    protected override int GetInitialHealth(LevelDefinition level) => level != null ? level.allyBaseHealth : 100;

    protected override void InitializeFaction(LevelDefinition level)
    {
        buttons = FindObjectsByType<ButtonCooldown>(FindObjectsSortMode.InstanceID);
        Array.Sort(buttons, (a, b) => a.ButtonID.CompareTo(b.ButtonID));

        for (int i = 0; i < buttons.Length && i < towerSummons.Count; i++)
        {
            buttons[i]?.Configure(towerSummons[i].towerInfo, troopPoolManager);
        }

        UITroopsGenerator generator = FindFirstObjectByType<UITroopsGenerator>();
        generator?.AddObserver(this);

        UITroopsUpgrade upgrades = FindFirstObjectByType<UITroopsUpgrade>();
        upgrades?.AddObserver(this);
        Debug.Log("Me suscribi a las mejoras : " + upgrades.name);

            
        passiveResourceGeneration = StartCoroutine(GenerateResourcesPassively());
    }

    private int GetResourceAmount(Resource resource)
    {
        int index = GetResourceIndex(resource);
        return index < 0 ? 0 : resources[index].cantidad;
    }

    public override int GetLeaves() => GetResourceAmount(Resource.FUNGUS);
    public override int GetSpiderwebs() => GetResourceAmount(Resource.SPIDERWEBS);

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

            int maximum = maxResources != null && index < maxResources.Length ? maxResources[index] : int.MaxValue;

            resources[index].cantidad = Mathf.Clamp(initialResource.cantidad, 0, maximum);
        }
    }

    private int GetResourceIndex(Resource resource)
    {
        if (resources == null)
            return -1;

        for (int i = 0; i < resources.Length; i++)
            if (resources[i].res == resource)
                return i;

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

    public override void UpgradeUnit(int id = 0)
    {
        int spiderwebIndex = GetResourceIndex(Resource.SPIDERWEBS);
        int spiderwebsAmount = GetSpiderwebs();

        //0 = Vida
        //1 = ataque
        //2 = gathering

        switch (id)
        {
            case 0:
                switch (HealthLevelUpgrade)
                {
                    case 0:
                        if (spiderwebsAmount < HealthLv1) return;
                        resources[spiderwebIndex].cantidad -= HealthLv1;
                        HealthLevelUpgrade++;
                        Debug.Log("Vida nivel 1");
                        break;
                    case 1:
                        if (spiderwebsAmount < HealthLv2) return;
                        resources[spiderwebIndex].cantidad -= HealthLv2;
                        HealthLevelUpgrade++;
                        Debug.Log("Vida nivel 2");
                        break;
                    case 2:
                        if (spiderwebsAmount < HealthLv3) return;
                        resources[spiderwebIndex].cantidad -= HealthLv3;
                        HealthLevelUpgrade++;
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
                        if (spiderwebsAmount < AttackLv1) return;
                        resources[spiderwebIndex].cantidad -= AttackLv1;
                        AttackLevelUpgrade++;
                        Debug.Log("Ataque nivel 1");
                        break;
                    case 1:
                        if (spiderwebsAmount < AttackLv2) return;
                        resources[spiderwebIndex].cantidad -= AttackLv2;
                        AttackLevelUpgrade++;
                        Debug.Log("Ataque nivel 2");
                        break;
                    case 2:
                        if (spiderwebsAmount < AttackLv3) return;
                        resources[spiderwebIndex].cantidad -= AttackLv3;
                        AttackLevelUpgrade++;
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
                        if (spiderwebsAmount < GatherLv1) return;
                        resources[spiderwebIndex].cantidad -= GatherLv1;
                        GatheringLevelUpgrade++;
                        Debug.Log("Gathering nivel 1");
                        break;
                    case 1:
                        if (spiderwebsAmount < GatherLv2) return;
                        resources[spiderwebIndex].cantidad -= GatherLv2;
                        GatheringLevelUpgrade++;
                        Debug.Log("Gathering nivel 2");
                        break;
                    case 2:
                        if (spiderwebsAmount < GatherLv3) return;
                        resources[spiderwebIndex].cantidad -= GatherLv3;
                        GatheringLevelUpgrade++;
                        Debug.Log("Gathering nivel 3");
                        break;
                    case MAX_UPGRADE_LEVEL:
                        Debug.Log("No hay mas mejoras de ataque disponibles");
                        break;
                }
                break;
        }

        UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHER_2, new ResourceSlot(Resource.SPIDERWEBS, resources[1].cantidad)));


    }


    public bool[] CheckAvailabilityUpgrades()
    {
        bool[] availables = { false, false, false };

        int spiderwebsAmount = GetSpiderwebs();

        // 0 = Vida
        int healthCost = HealthLevelUpgrade switch
        {
            0 => HealthLv1,
            1 => HealthLv2,
            2 => HealthLv3,
            _ => -1
        };

        if (healthCost == -1 || spiderwebsAmount < healthCost)
            availables[0] = false;
        else
            availables[0] = true;


        // 1 = Ataque
        int attackCost = AttackLevelUpgrade switch
        {
            0 => AttackLv1,
            1 => AttackLv2,
            2 => AttackLv3,
            _ => -1
        };

        if (attackCost == -1 || spiderwebsAmount < attackCost)
            availables[1] = false;
        else
            availables[1] = true;


        // 2 = Gathering
        int gatheringCost = GatheringLevelUpgrade switch
        {
            0 => GatherLv1,
            1 => GatherLv2,
            2 => GatherLv3,
            _ => -1
        };

        if (gatheringCost == -1 || spiderwebsAmount < gatheringCost)
            availables[2] = false;
        else
            availables[2] = true;


        return availables;

    }

    public override void AdjustTroopUpgrades(TroopDefinition definition)
    {
        if (definition == null) return;

        if (definition.type == TroopType.GATHERER)
        {
            switch (GatheringLevelUpgrade)
            {
                case 0: Debug.Log("No hay mejora de recoleccion"); break;
                case 1: Debug.Log("Mejora de recoleccion 1"); definition.GatheringLevel += 1; break;
                case 2: Debug.Log("Mejora de recoleccion 2"); definition.GatheringLevel += 2; break;
                case 3: Debug.Log("Mejora de recoleccion 3"); definition.GatheringLevel += 3; break;
            }
        }

        if (definition.type == TroopType.TANK)
        {
            switch (HealthLevelUpgrade)
            {
                case 0: Debug.Log("No hay mejora de vida"); break;
                case 1: Debug.Log("Mejora de vida de 50"); definition.maxHealth += 50; break;
                case 2: Debug.Log("Mejora de vida de 100"); definition.maxHealth += 100; break;
                case 3: Debug.Log("Mejora de vida de 150"); definition.maxHealth += 150; break;
            }
        }
        else
        {
            switch (HealthLevelUpgrade)
            {
                case 0: Debug.Log("No hay mejora de vida"); break;
                case 1: Debug.Log("Mejora de vida de 20"); definition.maxHealth += 20; break;
                case 2: Debug.Log("Mejora de vida de 50"); definition.maxHealth += 50; break;
                case 3: Debug.Log("Mejora de vida de 80"); definition.maxHealth += 80; break;
            }
        }

        switch (AttackLevelUpgrade)
        {
            case 0: Debug.Log("No hay ataque de vida"); break;
            case 1: Debug.Log("Mejora de ataque de 50"); definition.strength += 10; break;
            case 2: Debug.Log("Mejora de ataque de 100"); definition.strength += 25; break;
            case 3: Debug.Log("Mejora de ataque de 150"); definition.strength += 40; break;
        }
    }

    public override void SpawnUnit(int id = 0)
    {
        if (faction != Faction.ALLY)
            return;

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

            int leavesIndex = -1;

            if (consumeLeaves)
            {
                // Comprobar primero el límite de población.
                if (troopPoolManager != null && !troopPoolManager.CanSpawn(definition, faction))
                {
                    buttons[definition.ID].StartNotEnough();
                    return null;
                }

                leavesIndex = GetResourceIndex(Resource.FUNGUS);

                if (leavesIndex < 0 || resources[leavesIndex].cantidad < definition.recursos[0].cantidad)
                {
                    Debug.LogWarning($"No se puede crear {definition.NameTroop}: no hay suficientes hojas.");
                    buttons[definition.ID].StartNotEnough();
                    return null;
                }
            }

            TroopDefinition runtimeDefinition = Instantiate(definition);

            AdjustTroopUpgrades(runtimeDefinition);
            ATroop troop = SpawnTroopFromPool(runtimeDefinition, EnemyBaseType.NORMAL);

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

                Debug.Log($"Tropa aliada creada: {definition.NameTroop}. Hojas restantes: {resources[leavesIndex].cantidad}");
            }

            return troop;
        }
        finally
        {
            spawnerMutex.ReleaseMutex();
        }
    }

    public override void UpdateObserver(GameEvent<int> data)
    {
        if (data.logicEvent == LogicEvent.SPAWN_TROOP_REQUEST && faction == Faction.ALLY)
            SpawnUnit(data.data);

        if (data.logicEvent == LogicEvent.UPGRADE_TROOP_REQUEST)
        {


            bool[] ok = CheckAvailabilityUpgrades();


            if (ok[data.data])
            {
                Debug.Log("Recibido , te mejoro :" + data.data);
               UpgradeUnit(data.data);
               UpdateObservers(data);
            }
            else
            {
                Debug.Log("No puedes mejorar");
                UpdateObservers(new GameEvent<int>(LogicEvent.NOT_ENOUGH_RESOURCES_UPGRADE, data.data));

            }
             
        }

    }

    // AQUI LA LOGICA DE MEJORAS TOCAR los debidos parametros

    public override void UpdateObserver(GameEvent<ResourceSlot> data)
    {
        if (faction != Faction.ALLY)
            return;

        if (data.logicEvent != LogicEvent.RESOURCE_GATHER_1 &&  data.logicEvent != LogicEvent.RESOURCE_GATHER_2)
            return;

        int index = GetResourceIndex(data.data.res);
        if (index < 0)
            return;

        int maximum = maxResources != null && index < maxResources.Length ? maxResources[index] : int.MaxValue;

        resources[index].cantidad = Utils.Clamp(resources[index].cantidad + data.data.cantidad, 0, maximum);

        UpdateObservers(new GameEvent<ResourceSlot>(
            data.logicEvent,
            new ResourceSlot(data.data.res, resources[index].cantidad)));

        switch (data.data.res)
        {
            case Resource.FUNGUS:
                UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHERED_1, new ResourceSlot(Resource.FUNGUS, data.data.cantidad)));
                break;

            case Resource.SPIDERWEBS:
                UpdateObservers(new GameEvent<ResourceSlot>(LogicEvent.RESOURCE_GATHERED_2, new ResourceSlot(Resource.SPIDERWEBS, data.data.cantidad)));
                break;
        }

        Debug.Log($"Ahora tengo {resources[index].cantidad} del recurso {resources[index].res}");
    }



}