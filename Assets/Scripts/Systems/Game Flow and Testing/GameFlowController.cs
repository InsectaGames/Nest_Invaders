using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowController : ASubject<GameEvent<string>>
{
    [Header("Estado de juego")]
    [SerializeField] private GameObject pauseMenu;
    private bool gamePaused = false;
    public bool GamePaused => gamePaused;

    [Header("Escenas")]
    [SerializeField] private string levelSelectionScene = "SubLevelsScene";
    [SerializeField] private string gameplayScene = "Main_arena";
  //[SerializeField] private string victoryScene = "VictoryScene";
  //[SerializeField] private string defeatScene = "DefeatScene";
    [SerializeField] private string creditsScene = "Credits";
    [SerializeField] private string settingsScene = "Settings";
    [SerializeField] private string shopScene = "Shop";

    private string _TransSceneSetted;

    [Header("Transicion entre escenas")]
    [SerializeField] private Animator transition;

    [Header("Victoria_derrota")]
    [SerializeField] private Animator vic_anim;
    [SerializeField] private Animator def_anim;

    private void Awake()
    {
        transition = this.GetComponent<Animator>();
    }

    private void Update()
    {
        // Debug.Log("Estoy activo : " + this.isActiveAndEnabled);
        /*
        if(SceneManager.GetActiveScene().name != gameplayScene && !GameTestMode.IsBehaviourTestScene)
            return;
        */
        string currentScene = SceneManager.GetActiveScene().name;

       // if (currentScene != "Menu" && !GameTestMode.IsBehaviourTestScene)
         //   return;

        if (Utils.KeyPressed(UnityEngine.InputSystem.Key.Escape))
        {
            if(gamePaused)
                ResumeGame();
            else
                PauseGame();
        }

    #if UNITY_EDITOR || DEVELOPMENT_BUILD

        if (Utils.KeyPressed(UnityEngine.InputSystem.Key.V))
        {
            DeleteShopBoughtInfo();
        }

        if (Utils.KeyPressed(UnityEngine.InputSystem.Key.F1))
        {
            SetSceneChange("BlackScreen"); // Video only , to watch mush animation
        }

        if (Utils.KeyPressed(UnityEngine.InputSystem.Key.F2))
        {
            ReturnToMenu();
        }

    #endif
    }

    #region MENU

    public void StartGame()
    {
        LevelSession.ClearSelection();
        ReturnToLevelSelection();
    }

    public void ShopScene() => SetSceneChange(shopScene);
    
    public void GoToSettings()
    {
        Debug.Log("--- SETTINGS ---");
        Debug.Log("Instance ID: " + GetInstanceID());
        Debug.Log("Active In Hierarchy: " + gameObject.activeInHierarchy);
        Debug.Log("Enabled: " + isActiveAndEnabled);

        SetSceneChange(settingsScene);
    }

    public void ExitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
        #endif

        Application.Quit();
    }

    #endregion

    #region NIVELES

    public void LoadSelectedLevel(LevelDefinition level)
    {
        if (level == null)
        {
            Debug.LogError("No se ha asignado una definición de nivel.");
            return;
        }

        if (string.IsNullOrEmpty(gameplayScene))
        {
            Debug.LogError("No se ha configurado la escena de Gameplay.");
            return;
        }

        LevelSession.SelectLevel(level);

        Time.timeScale = 1f;
        gamePaused = false;

        Debug.Log($"Cargando nivel: {level.Name} (ID: {level.ID})");

        SetSceneChange(gameplayScene);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        gamePaused = false;

        if (GameTestMode.IsBehaviourTestScene)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (LevelSession.SelectedLevel == null)
        {
            Debug.LogWarning("No hay ningún nivel seleccionado para reiniciar.");
            ReturnToLevelSelection();
            return;
        }
        
        SetSceneChange(gameplayScene);
    }

    public void ReturnToLevelSelection()
    {
        Time.timeScale = 1f;
        gamePaused = false;
        SetSceneChange(levelSelectionScene);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        gamePaused = false;

        GameObject[] objects = Array.ConvertAll(FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None), t => t.gameObject);
        
        pauseMenu = Array.Find(objects, obj => obj.CompareTag("Pause"));

        if(pauseMenu != null)
            Debug.Log($"Elementos del menú de pausa encontrados: {pauseMenu.name}");
    }

    /*
    private IEnumerator ChangeSceneTrans(string SceneName)
    {
        Debug.Log("6. Dentro de la corrutina");

        animatorTrans.ResetTrigger("change");
        animatorTrans.SetTrigger("change");

        Debug.Log("7. Trigger enviado");

        yield return new WaitForSeconds(1.5f);

        Debug.Log("8. Cambio de escena");

        SceneManager.LoadScene(SceneName);
    }
    */

    #endregion

    #region PAUSA

    public void PauseGame()
    {
        if(!gamePaused)
        {
            gamePaused = true;
            pauseMenu.SetActive(true);
            Time.timeScale = 0;
        }
    }

    public void ResumeGame()
    {
        if (!gamePaused)
            return;

        gamePaused = false;
        pauseMenu.SetActive(false);

        Tutorial_canvas tutorial = FindFirstObjectByType<Tutorial_canvas>(FindObjectsInactive.Include);
        EnemyTutorialCanvas enemyTutorial = FindFirstObjectByType<EnemyTutorialCanvas>(FindObjectsInactive.Include);

        bool tutorialHoldingTime = (tutorial != null && tutorial.IsHoldingGame) || (enemyTutorial != null && enemyTutorial.IsTutorialRunning);

        Time.timeScale = tutorialHoldingTime ? 0f : 1f;
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        gamePaused = false;
        
        if(SceneManager.GetActiveScene().name == "Main_arena")
            AudioManager.Instance?.StopBackgroundMusic();

        SetSceneChange("Menu");
    }  

    #endregion

    #region VICTORIA Y DERROTA

    public void TriggerVictory()
    {
        // En la arena de pruebas no se cambia de escena.
        if (GameTestMode.IsBehaviourTestScene)
        {
            Debug.Log("Victoria detectada en modo de pruebas. Permanecemos en la escena.");
            return;
        }

        Debug.Log("¡Nivel completado!");

        LevelDefinition completedLevel = LevelSession.SelectedLevel;

        if (completedLevel == null)
        {
            Debug.LogError("No se puede registrar la victoria: no hay ningún nivel seleccionado.");
            ReturnToLevelSelection();
            return;
        }

        bool nextLevelUnlocked = LevelProgression.CompleteLevel(completedLevel);

        if (nextLevelUnlocked)
        {
            Debug.Log($"¡Nuevo nivel desbloqueado! {completedLevel.nextLevel.Name}");
        }
        else if (completedLevel.nextLevel != null)
        {
            Debug.Log($"El siguiente nivel ya estaba desbloqueado: {completedLevel.nextLevel.Name}");
        }

        // SceneManager.LoadScene(victoryScene, LoadSceneMode.Additive);
        // ReturnToLevelSelection();
        Time.timeScale = 0f;
        gamePaused = true;

        vic_anim.gameObject.SetActive(true);

        bool isTutorial = completedLevel._tutorial;

        Transform panel = vic_anim.transform.Find("Panel");
        if (panel != null)
        {
            Transform nextButton = panel.Find("Nxt_lvl");
            Transform menuButton = panel.Find("Menu");

            if (nextButton != null)
                nextButton.gameObject.SetActive(!isTutorial);

            if (isTutorial && menuButton is RectTransform menuRect)
            {
                Vector2 buttonSize = menuRect.rect.size;

                menuRect.anchorMin = new Vector2(0.5f, 0.5f);
                menuRect.anchorMax = new Vector2(0.5f, 0.5f);
                menuRect.sizeDelta = buttonSize;
                menuRect.anchoredPosition = Vector2.zero;
            }
        }

        UpdateObservers(new GameEvent<string>(LogicEvent.TRIGGER_VICTORY, "VICTORY"));
        // vic_anim.SetTrigger("trigger_victory");
    }

    public void TriggerDefeat()
    {
        if (GameTestMode.IsBehaviourTestScene)
        {
            Debug.Log("Derrota detectada en modo de pruebas. Permanecemos en la escena.");
            return;
        }

        Time.timeScale = 0f;
        gamePaused = true;

        // SceneManager.LoadScene(defeatScene, LoadSceneMode.Additive);
        def_anim.gameObject.SetActive(true);
        UpdateObservers(new GameEvent<string>(LogicEvent.TRIGGER_DEFEAT, "DEFEAT"));
        //def_anim.SetTrigger("trigger_defeat");
    }

    #endregion

    #region CREDITOS

    public void GoToCredits() => SetSceneChange(creditsScene);

    #endregion

    public void DeleteShopBoughtInfo()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD

        PlayerPrefs.DeleteKey(Character.GATHERER_SKIN.ToString());
        PlayerPrefs.DeleteKey(Character.MELEE_SKIN.ToString());
        PlayerPrefs.DeleteKey(Character.RANGED_SKIN.ToString());
        PlayerPrefs.DeleteKey(Character.TANK_SKIN.ToString());

        PlayerPrefs.DeleteKey("LastShopDate");
        PlayerPrefs.DeleteKey("DailyShopSlot_0");
        PlayerPrefs.DeleteKey("DailyShopSlot_1");
        PlayerPrefs.DeleteKey("DailyShopSlot_2");


        PlayerPrefs.DeleteKey("0_gatherer_miner_hat");
        PlayerPrefs.DeleteKey("1_party_hat_ranged");
        PlayerPrefs.DeleteKey("2_nerdy_golem_glasses");
        PlayerPrefs.DeleteKey("3_moustache_ant");


        PlayerPrefs.Save();

        Debug.Log("<color=yellow>[DEBUG SHOP]</color> Información de compras eliminada.");

#else

    Debug.LogWarning("Esta función solo está disponible en builds de desarrollo.");

#endif
    }

    #region TRANSICIONES

    private void SetSceneChange(string scene)
    {
        transition.SetTrigger("in");
        _TransSceneSetted = scene;
    } 

    public void TransitionEnded() => SceneManager.LoadScene(_TransSceneSetted);

    #endregion
}