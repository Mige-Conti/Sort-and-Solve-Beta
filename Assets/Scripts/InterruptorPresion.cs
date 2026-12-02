using System.Collections;
using UnityEngine;

public class InterruptorPresion : MonoBehaviour
{
    [Header("Sprites del Interruptor")]
    public Sprite spriteApagado;
    public Sprite spriteEncendido;

    [Header("Conexión Lógica")]
    [Tooltip("Puertas animadas con PuertaSeguridad controladas por este interruptor")]
    public PuertaSeguridad[] puertasConectadas;

    [Tooltip("Compatibilidad previa: objeto de puerta asociado si no usa puertasConectadas")]
    public GameObject puertaAsociada;

    [Header("Feedback Visual")]
    public float duracionRebote = 0.12f;
    public float intensidadRebote = 0.12f;

    [Header("Sonidos SFX")]
    public AudioClip sfxInterruptor;

    private int objetosEncima = 0;
    private bool estabaPresionado = false;
    private SpriteRenderer spriteRenderer;
    private Vector3 escalaOriginal;
    private Coroutine corutinaRebote;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        escalaOriginal = transform.localScale;

        if (spriteRenderer != null && spriteApagado != null)
        {
            spriteRenderer.sprite = spriteApagado;
        }
    }

    // Detectamos cuando un objeto válido entra sobre la placa
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!EsObjetoActivador(collision)) return;

        bool estabaApagado = objetosEncima == 0;
        objetosEncima++;
        ActualizarEstado(estabaApagado);
    }

    // Detectamos cuando un objeto válido sale de la placa
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!EsObjetoActivador(collision)) return;

        objetosEncima = Mathf.Max(0, objetosEncima - 1);
        ActualizarEstado(false);
    }

    private static bool EsObjetoActivador(Collider2D other)
    {
        return other.CompareTag("Player")
            || other.CompareTag("Basura")
            || other.CompareTag("Piedra")
            || other.GetComponent<GridBlockMovement>() != null;
    }

    private void ActualizarEstado(bool acabaDePresionarse)
    {
        bool presionado = objetosEncima > 0;
        bool cambioEstado = presionado != estabaPresionado;
        estabaPresionado = presionado;

        if (cambioEstado)
        {
            SFXManager.Reproducir(sfxInterruptor);
        }

        // Actualizar visual del interruptor
        if (spriteRenderer != null)
        {
            if (presionado && spriteEncendido != null)
            {
                spriteRenderer.sprite = spriteEncendido;
            }
            else if (!presionado && spriteApagado != null)
            {
                spriteRenderer.sprite = spriteApagado;
            }
        }

        if (presionado && acabaDePresionarse && gameObject.activeInHierarchy)
        {
            if (corutinaRebote != null)
            {
                StopCoroutine(corutinaRebote);
            }
            corutinaRebote = StartCoroutine(RutinaReboteVisual());
        }
        else if (!presionado)
        {
            if (corutinaRebote != null)
            {
                StopCoroutine(corutinaRebote);
                corutinaRebote = null;
            }
            transform.localScale = escalaOriginal;
        }

        // Actualizar puertas conectadas (PuertaSeguridad[])
        if (puertasConectadas != null)
        {
            for (int i = 0; i < puertasConectadas.Length; i++)
            {
                if (puertasConectadas[i] != null)
                {
                    puertasConectadas[i].SetAbierta(presionado);
                }
            }
        }

        // Mantener compatibilidad con la referencia GameObject previa
        if (puertaAsociada != null)
        {
            if (puertaAsociada.TryGetComponent(out PuertaSeguridad puertaLegacy))
            {
                puertaLegacy.SetAbierta(presionado);
            }
            else
            {
                puertaAsociada.SetActive(!presionado);
            }
        }

        if (presionado)
        {
            Debug.Log("Interruptor presionado: Puerta Abierta");
        }
        else
        {
            Debug.Log("Interruptor liberado: Puerta Cerrada");
        }
    }

    private IEnumerator RutinaReboteVisual()
    {
        float duracion = Mathf.Max(0.01f, duracionRebote);
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);
            float factor = 1f - Mathf.Sin(t * Mathf.PI) * intensidadRebote;
            transform.localScale = escalaOriginal * factor;
            yield return null;
        }

        transform.localScale = escalaOriginal;
        corutinaRebote = null;
    }
}