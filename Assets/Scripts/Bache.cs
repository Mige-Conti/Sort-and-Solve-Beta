using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class Bache : MonoBehaviour
{
    [Header("Estado del Bache")]
    public bool estaTapado = false;

    [Header("Apariencia al Rellenar")]
    [Tooltip("Opcional: sprite específico para el bache tapado. Si se deja vacío, se usa el sprite de la piedra teñido con colorTapado.")]
    public Sprite spriteTapado;
    public Color colorTapado = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("Sonidos SFX")]
    public AudioClip sfxPiedraRellenando;

    private SpriteRenderer spriteRenderer;
    private Collider2D col2D;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        col2D = GetComponent<Collider2D>();
    }

    public void RellenarConPiedra(Sprite spritePiedra)
    {
        if (estaTapado) return;

        estaTapado = true;
        SFXManager.Reproducir(sfxPiedraRellenando);

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (col2D == null) col2D = GetComponent<Collider2D>();

        if (col2D != null)
        {
            col2D.enabled = false;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = -4;

            if (spriteTapado != null)
            {
                spriteRenderer.sprite = spriteTapado;
            }
            else if (spritePiedra != null)
            {
                spriteRenderer.sprite = spritePiedra;
                spriteRenderer.color = colorTapado;
            }
            else
            {
                spriteRenderer.color = colorTapado;
            }
        }

        Debug.Log("¡Bache rellenado con piedra! Ahora es suelo transitable.");
    }
}
