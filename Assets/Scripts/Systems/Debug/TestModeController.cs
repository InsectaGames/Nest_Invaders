using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

public class TestModeController : ASubject<GameEvent<int>>
{
#if UNITY_EDITOR
    [Header("Activación del modo TEST")]
    [SerializeField] private string enableSequence = "TEST";

    [Header("Nivel para las pruebas")]
    [SerializeField] private LevelDefinition testLevel;

    [Header("Escena donde se permite escribir la secuencia")]
    [SerializeField] private string menuSceneName = "Menu";

    private GameFlowController gameFlow;
    private string inputBuffer = string.Empty;

    private void Awake() => gameFlow = FindFirstObjectByType<GameFlowController>();

    private void Update()
    {
    #if UNITY_EDITOR
        if (SceneManager.GetActiveScene().name != menuSceneName)
        {
            inputBuffer = string.Empty;
            return;
        }

        if (Keyboard.current == null)
            return;

        foreach (KeyControl key in Keyboard.current.allKeys)
        {
            if (!key.wasPressedThisFrame)
                continue;

            if (key.keyCode == Key.Backspace)
            {
                ProcessCharacter('\b');
                continue;
            }

            char character = Utils.GetCharacterFromKey(key);

            if (character != '\0')
                ProcessCharacter(character);
        }
    #endif
    }

    private void ProcessCharacter(char character)
    {
        if (character == '\b')
        {
            if (inputBuffer.Length > 0)
                inputBuffer = inputBuffer.Substring(0, inputBuffer.Length - 1);

            return;
        }

        if (char.IsControl(character))
            return;

        inputBuffer += char.ToUpperInvariant(character);

        string enableCode = enableSequence.ToUpperInvariant();

        if (inputBuffer.EndsWith(enableCode))
        {
            ActivateTestMode();
            inputBuffer = string.Empty;
            return;
        }

        // Conserva únicamente el sufijo que todavía podría formar parte de alguna de la secuencia.
        if (inputBuffer.Length > enableCode.Length)
            inputBuffer = inputBuffer.Substring(inputBuffer.Length - enableCode.Length);

        while (inputBuffer.Length > 0 && !enableCode.StartsWith(inputBuffer) && !enableCode.EndsWith(inputBuffer))
        {
            inputBuffer = inputBuffer.Substring(1);
        }
    }

    private void ActivateTestMode() => gameFlow?.LoadSelectedLevel(testLevel);
    
#endif
}