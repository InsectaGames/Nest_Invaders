
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MsgGathered : MonoBehaviour, IPoolable
{
    [SerializeField] private Sprite[] fungus_counters;
    [SerializeField] private Sprite[] webs_counters;

    [SerializeField] private Image resource;

    [SerializeField] private Animator animator;

    private System.Action<MsgGathered> onFinished;

    public void RecieveQuantity(Resource r , int quantity = 0)
    {
        switch (r)
        {
            case Resource.FUNGUS:
             
                resource.sprite = fungus_counters[quantity - 1];
            break;

            case Resource.SPIDERWEBS:
        
                resource.sprite = webs_counters[quantity - 1];
            break;
        }

        if (animator == null)
            return;

        int stateHash = Animator.StringToHash("msgGatheredFungus");

        if (animator.HasState(0, stateHash))
            animator.Play(stateHash, 0, 0f);
        else
            Debug.LogError($"No existe el estado 'Gathered' en el Animator de {name}.", animator);
    }

    public void Initialize(System.Action<MsgGathered> callback) => onFinished = callback;

    public void AnimationFinished() =>  onFinished?.Invoke(this);

    public void OnSpawn() => gameObject.SetActive(true);

    public void OnDespawn() => gameObject.SetActive(false);

    public void ResetState() => resource.sprite = null;
}