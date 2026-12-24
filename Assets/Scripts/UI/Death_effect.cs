using UnityEngine;

public class Death_effect : MonoBehaviour
{
    private void Start() => Destroy(gameObject, 1.5f);
}