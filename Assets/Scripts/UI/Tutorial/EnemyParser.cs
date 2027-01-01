
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[System.Serializable]
public struct EnemyTextData
{
    public string id;
    public string nameTroop;
    public string description;
    public bool isBoss;
}

public class EnemyParser : MonoBehaviour
{
    [Header("Enemy Data File")]
    [SerializeField] private TextAsset enemyTextAsset;

    public EnemyTextData[] enemies;

    private void Awake()
    {
        Parse();
    }

    public void Parse()
    {
        List<EnemyTextData> enemyList = new List<EnemyTextData>();

        if (enemyTextAsset == null)
        {
            Debug.LogError("Enemy TextAsset is null!");
            return;
        }

        string[] lines = enemyTextAsset.text.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries
        );

        foreach (string line in lines)
        {
            string trimmedLine = line.Trim();

            // Ignore empty lines and comments
            if (string.IsNullOrEmpty(trimmedLine) ||
                trimmedLine.StartsWith("#"))
                continue;

            string[] fields = ParseFields(trimmedLine);

            if (fields.Length != 4)
            {
                Debug.LogWarning("Invalid enemy line: " + trimmedLine);
                continue;
            }

            bool isBoss;

            if (!bool.TryParse(fields[1], out isBoss))
            {
                Debug.LogWarning("Invalid boss value: " + trimmedLine);
                continue;
            }

            EnemyTextData enemy = new EnemyTextData
            {
                id = fields[0],
                isBoss = isBoss,
                nameTroop = fields[2],
                description = fields[3]
            };

            enemyList.Add(enemy);
        }

        enemies = enemyList.ToArray();

        Debug.Log("Enemies loaded: " + enemies.Length);
    }

    private string[] ParseFields(string line)
    {
        List<string> fields = new List<string>();
        StringBuilder current = new StringBuilder();

        bool insideQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (insideQuotes &&
                    i + 1 < line.Length &&
                    line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    insideQuotes = !insideQuotes;
                }
            }
            else if (c == '|' && !insideQuotes)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        fields.Add(current.ToString().Trim());

        return fields.ToArray();
    }

    public EnemyTextData GetEnemy(string name)
    {
        foreach (EnemyTextData enemy in enemies)
        {
            if (enemy.nameTroop.Equals(
                name,
                StringComparison.OrdinalIgnoreCase))
            {
                return enemy;
            }
        }

        Debug.LogWarning("Enemy not found: " + name);

        return default(EnemyTextData);
    }
}
