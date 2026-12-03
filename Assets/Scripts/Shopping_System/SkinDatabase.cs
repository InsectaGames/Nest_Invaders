
using System.Collections.Generic;
using UnityEngine;

public class SkinDatabase : MonoBehaviour
{
    [Header("Base de datos")]
    [SerializeField] private TextAsset skinDatabaseFile;

    private Dictionary<int, string> skinsByID =
        new Dictionary<int, string>();

    private Dictionary<string, int> skinsByName =
        new Dictionary<string, int>();

    private void Awake()
    {
        LoadDatabase();
    }

    // -------------------------------------
    // PARSER
    // -------------------------------------

    public void LoadDatabase()
    {
        skinsByID.Clear();
        skinsByName.Clear();

        if (skinDatabaseFile == null)
        {
            Debug.LogError("SkinDatabase: TXT no asignado.");
            return;
        }

        string[] lines = skinDatabaseFile.text.Split('\n');

        foreach (string line in lines)
        {
            string cleanLine = line.Trim();

            // Ignorar líneas vacías y comentarios
            if (string.IsNullOrEmpty(cleanLine) ||
                cleanLine.StartsWith("#"))
                continue;

            string[] values = cleanLine.Split('|');

            if (values.Length != 2)
            {
                Debug.LogWarning("Formato incorrecto: " + cleanLine);
                continue;
            }

            if (!int.TryParse(values[0].Trim(), out int id))
            {
                Debug.LogWarning("ID inválido: " + cleanLine);
                continue;
            }

            string skinName = values[1].Trim();

            if (string.IsNullOrEmpty(skinName))
                continue;

            if (skinsByID.ContainsKey(id) ||
                skinsByName.ContainsKey(skinName))
            {
                Debug.LogWarning("Skin duplicada: " + cleanLine);
                continue;
            }

            skinsByID.Add(id, skinName);
            skinsByName.Add(skinName, id);
        }

        Debug.Log($"SkinDatabase: {skinsByID.Count} skins cargadas.");
    }

    // -------------------------------------
    // CONSULTAS
    // -------------------------------------

    public string GetSkinName(int id)
    {
        if (skinsByID.TryGetValue(id, out string skinName))
            return skinName;

        Debug.LogWarning("Skin ID no encontrada: " + id);
        return string.Empty;
    }

    public int GetSkinID(string skinName)
    {
        if (skinsByName.TryGetValue(skinName, out int id))
            return id;

        Debug.LogWarning("Skin no encontrada: " + skinName);
        return -1;
    }

    public bool HasSkin(int id)
    {
        return skinsByID.ContainsKey(id);
    }
}
