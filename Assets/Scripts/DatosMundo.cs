using UnityEngine;
using UnityEngine.Video;

[System.Serializable]
public class DatosNivel
{
    public string nombreNivel;
    public string nombreEscena;
}

[System.Serializable]
public class DatosMundo
{
    public string nombreMundo;
    public Color colorAcento = new Color(0.357f, 0.753f, 0.745f, 1f);

    [Header("Animación del Visor (VideoClip o Sprites)")]
    public VideoClip clipAnimacion;
    public string nombreVideoStreamingAssets;
    public Sprite[] framesAnimacion;
    [Min(1f)]
    public float fpsAnimacionSprites = 8f;

    [Header("Niveles del Mundo")]
    public DatosNivel[] niveles = new DatosNivel[3];
}
