using UnityEngine;
using UnityEngine.UI;
using System.Collections;


public class UITroopsUpgrade : ASubject<GameEvent<int>>
{
    [SerializeField] private Button[] buttons;
    [SerializeField] private bool[] isUpgrading;

    private void Awake()
    {
        isUpgrading = new bool[buttons.Length];

  
    }

    // PRIMER BOTON VIDA, SEGUNDO FUERZA Y TERCERO RECOLECCION, SI NO LO HACEIS ASI TENEIS QUE CAMBIAR EL METODO UpgradeUnit de BaseSystem
    public void UIUpgradeTroop(int id)
    {
        if (id < 0 || id >= buttons.Length || isUpgrading[id])
            return;

        StartCoroutine(UpgradeTroop(id));
    }

    private IEnumerator UpgradeTroop(int id)
    {
        isUpgrading[id] = true;

        GameEvent<int> troopSummon = new GameEvent<int>(LogicEvent.UPGRADE_TROOP_REQUEST, id );

        UpdateObservers(troopSummon);
        Debug.Log("EVENTO DE MEJORA ENVIADO " + id);

        yield return null;

        isUpgrading[id] = false;
    }

}