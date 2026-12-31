
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[System.Serializable]
public struct EnemyTextData
{
    public string id;
    public string name;
    public string description;
    public bool isBoss;
    public Sprite sprite;
}

public class EnemyParser : MonoBehaviour
{
    [Header("Enemy Data File")]
    [SerializeField] private TextAsset enemyTextAsset;

    [Header("Enemy Sprites (Same order as TXT)")]
    [SerializeField] private Sprite[] enemySprites;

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

        int spriteIndex = 0;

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

            // Assign sprite according to enemy index
            Sprite enemySprite = null;

            if (enemySprites != null &&
                spriteIndex < enemySprites.Length)
            {
                enemySprite = enemySprites[spriteIndex];
            }
            else
            {
                Debug.LogWarning(
                    "Missing sprite for enemy: " + fields[2]
                );
            }

            EnemyTextData enemy = new EnemyTextData
            {
                id = fields[0],
                isBoss = isBoss,
                name = fields[2],
                description = fields[3],
                sprite = enemySprite
            };

            enemyList.Add(enemy);

            spriteIndex++;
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
            if (enemy.name.Equals(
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
