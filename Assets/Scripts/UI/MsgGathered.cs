
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MsgGathered : MonoBehaviour, IPoolable
{
    [SerializeField] private Sprite[] resource_type;

    [SerializeField] private Image resource;

    [SerializeField] private TMP_Text countText;
    [SerializeField] private Animator animator;

    private System.Action<MsgGathered> onFinished;

    private Color selectColor;

    public void RecieveQuantity(Resource r , int quantity = 0)
    {
        switch (r)
        {
            case Resource.FUNGUS:

                selectColor = new Color(165/255,140/255,245/255);
                resource.sprite = resource_type[0];

                break;

            case Resource.SPIDERWEBS:

                selectColor = Color.white;
                resource.sprite = resource_type[1];

                break;

        }


        countText.text = "+ " + quantity;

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

    public void ResetState() => countText.text = "";
}