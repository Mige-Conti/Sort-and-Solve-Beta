using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class PuertaSeguridad : MonoBehaviour
{
    [Header("Sprites de la Puerta")]
    public Sprite spriteCerrada;
    public Sprite spriteAbierta;

    [Header("Orden de Renderizado")]
    public int ordenCerrada = 1;
    public int ordenAbierta = -5;

    [Header("Animación Mecánica")]
    public float duracionScalePunch = 0.12f;
    public float intensidadScalePunch = 0.12f;

    [Header("Sonidos SFX")]
    public AudioClip sfxPuertaAbierta;
    public AudioClip sfxPuertaCerrada;

    private SpriteRenderer spriteRenderer;
    private Collider2D col2D;
    private Vector3 escalaOriginal;
    private bool estaAbierta = false;
    private Coroutine corutinaEscala;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        col2D = GetComponent<Collider2D>();
        escalaOriginal = transform.localScale;

        AplicarEstadoVisual(false, false);
    }

    public void SetAbierta(bool abierta)
    {
        if (estaAbierta == abierta) return;

        estaAbierta = abierta;
        SFXManager.Reproducir(abierta ? sfxPuertaAbierta : sfxPuertaCerrada);
        AplicarEstadoVisual(abierta, true);
    }

    private void AplicarEstadoVisual(bool abierta, bool animarApertura)
    {
        if (corutinaEscala != null)
        {
            StopCoroutine(corutinaEscala);
            corutinaEscala = null;
        }

        transform.localScale = escalaOriginal;

        if (abierta)
        {
            if (spriteRenderer != null)
            {
                if (spriteAbierta != null) spriteRenderer.sprite = spriteAbierta;
                spriteRenderer.sortingOrder = ordenAbierta;
            }

            if (col2D != null) col2D.enabled = false;

            if (animarApertura && gameObject.activeInHierarchy)
            {
                corutinaEscala = StartCoroutine(RutinaScalePunch());
            }
        }
        else
        {
            if (spriteRenderer != null)
            {
                if (spriteCerrada != null) spriteRenderer.sprite = spriteCerrada;
                spriteRenderer.sortingOrder = ordenCerrada;
            }

            if (col2D != null) col2D.enabled = true;
        }
    }

    private IEnumerator RutinaScalePunch()
    {
        float duracion = Mathf.Max(0.01f, duracionScalePunch);
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);
            float factor = 1f + Mathf.Sin(t * Mathf.PI) * intensidadScalePunch;
            transform.localScale = escalaOriginal * factor;
            yield return null;
        }

        transform.localScale = escalaOriginal;
        corutinaEscala = null;
    }
}
