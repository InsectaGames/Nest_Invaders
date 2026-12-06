using UnityEngine;

public class InifniteFog : MonoBehaviour
{
    public RectTransform fog1;
    public RectTransform fog2;

    [Header("Velocidad")]
    public float velocity = 30f;

    private float ancho;

    private void Start()
    {
        ancho = fog1.rect.width;

        // Se colocan las imágenes juntas
        Vector2 pos1 = fog1.anchoredPosition;
        Vector2 pos2 = fog2.anchoredPosition;

        pos1.x = 0;
        pos2.x = ancho;

        fog1.anchoredPosition = pos1;
        fog2.anchoredPosition = pos2;
    }

    private void Update()
    {
       ScrollFog(fog1);
       ScrollFog(fog2);
    }

    private void ScrollFog(RectTransform f)
    {
        Vector2 pos = f.anchoredPosition;

        pos.x -= velocity * Time.deltaTime;

        if (pos.x <= -ancho)
        {
            pos.x += ancho * 2;
        }

        f.anchoredPosition = pos;
    }
}