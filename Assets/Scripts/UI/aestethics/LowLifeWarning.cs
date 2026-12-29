using UnityEngine;

public class LowLifeWarning : MonoBehaviour, IObserver<GameEvent<bool>>
{
    private Animator _anim;

    private void Start()
    {
        _anim = this.GetComponent<Animator>();

        GameObject[] _go = GameObject.FindGameObjectsWithTag("Base");

        foreach (var go in _go)
        {
            if (go.GetComponent<BaseSystem>().GetFaction() == Faction.ALLY)
            {
                go.GetComponent<HealthComponent>().AddObserver(this);
                Debug.Log("[WARNING RED] Me suscribi a: " + go.name);
            }
        }
    }

    public void UpdateObserver(GameEvent<bool> data)
    {
        if (data.logicEvent != LogicEvent.LOW_LIFE_WARNING) return;

        _anim.SetBool("low_life" , data.data);
    }
}