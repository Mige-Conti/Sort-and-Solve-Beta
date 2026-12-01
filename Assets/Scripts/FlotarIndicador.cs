using UnityEngine;

public class FlotarIndicador : MonoBehaviour
{
    public float amplitud = 0.08f;
    public float velocidad = 3f;

    private float yInicial;

    private void Awake()
    {
        yInicial = transform.localPosition.y;
    }

    private void Update()
    {
        Vector3 posicion = transform.localPosition;
        posicion.y = yInicial + Mathf.Sin(Time.time * velocidad) * amplitud;
        transform.localPosition = posicion;
    }
}
