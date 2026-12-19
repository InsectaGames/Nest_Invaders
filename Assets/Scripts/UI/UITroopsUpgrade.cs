using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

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

        CoolDownUpgrade cooldown = buttons[id].GetComponent<CoolDownUpgrade>();

        if (cooldown != null && cooldown.OnCoolDown)
            return;

        // Deshabilitar inmediatamente al pulsar.
        buttons[id].interactable = false;

        StartCoroutine(UpgradeTroop(id));
    }

    private IEnumerator UpgradeTroop(int id)
    {
        isUpgrading[id] = true;

        GameEvent<int> troopSummon = new GameEvent<int>(LogicEvent.UPGRADE_TROOP_REQUEST, id);

        UpdateObservers(troopSummon);

        yield return null;

        isUpgrading[id] = false;

        CoolDownUpgrade cooldown = buttons[id].GetComponent<CoolDownUpgrade>();

        if (cooldown != null)
            cooldown.RefreshButtonState();
        else
            buttons[id].interactable = true;
    }
}
