using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PatrullaRata : MonoBehaviour
{
    [Header("Ruta de Patrullaje")]
    [Tooltip("Arrastra aquí los objetos vacíos que servirán como puntos de ruta")]
    public Transform[] puntosDeRuta;
    public float velocidad = 2f;

    [Header("Combate y Animación")]
    public float pausaAlAtacar = 0.55f;

    [Header("Sonidos SFX")]
    public AudioClip sfxAtaqueRata;

    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int MoveYHash = Animator.StringToHash("MoveY");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private int puntoActual = 0;
    private Animator animator;
    private bool estaAtacando = false;
    private Vector2 ultimaDireccionCardinal = Vector2.down;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        ActualizarDireccionAnimator(ultimaDireccionCardinal);
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
        }
    }

    private void OnDisable()
    {
        estaAtacando = false;
    }

    private void Update()
    {
        if (estaAtacando)
        {
            if (animator != null) animator.SetFloat(SpeedHash, 0f);
            return;
        }

        // Si no hay puntos asignados, la rata no se mueve
        if (puntosDeRuta == null || puntosDeRuta.Length == 0 || puntosDeRuta[puntoActual] == null)
        {
            if (animator != null) animator.SetFloat(SpeedHash, 0f);
            return;
        }

        Vector2 posicionActual = transform.position;
        Vector2 destino = puntosDeRuta[puntoActual].position;
        Vector2 direccion = destino - posicionActual;

        if (direccion.sqrMagnitude < 0.0001f && puntosDeRuta.Length == 1)
        {
            if (animator != null) animator.SetFloat(SpeedHash, 0f);
            return;
        }

        if (direccion.sqrMagnitude >= 0.0001f)
        {
            ultimaDireccionCardinal = ConvertirADireccionCardinal(direccion);
            ActualizarDireccionAnimator(ultimaDireccionCardinal);
        }

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 1f);
        }

        // Movemos a la rata hacia el punto actual usando matemáticas de vectores
        transform.position = Vector2.MoveTowards(posicionActual, destino, velocidad * Time.deltaTime);

        // Si la distancia al punto de destino es casi cero, cambiamos al siguiente punto
        if (Vector2.Distance(transform.position, destino) < 0.1f)
        {
            puntoActual++;

            // Si llegamos al final del arreglo de puntos, volvemos al inicio (bucle)
            if (puntoActual >= puntosDeRuta.Length)
            {
                puntoActual = 0;
            }
        }
    }

    // Detectamos el choque sólido con el jugador
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // Orientamos la rata hacia el jugador antes de atacar
            Vector2 direccionAlJugador = (Vector2)collision.transform.position - (Vector2)transform.position;
            ultimaDireccionCardinal = ConvertirADireccionCardinal(direccionAlJugador);
            ActualizarDireccionAnimator(ultimaDireccionCardinal);

            if (!estaAtacando)
            {
                StartCoroutine(RutinaAtaque());
            }

            // 1. Buscamos el sistema de vidas modular en la escena
            PlayerHealth sistemaVidas = FindFirstObjectByType<PlayerHealth>();

            if (sistemaVidas != null)
            {
                Debug.Log("¡La rata atacó a Jack!");
                // 2. Le pasamos la posición de la rata para calcular el empuje
                sistemaVidas.RecibirDano(transform.position);
            }
            else
            {
                // Fallback: Si no hay sistema de vidas (ej. nivel sin prefab), muerte instantánea
                FindFirstObjectByType<GameManager>()?.MostrarDerrota("¡Jack fue atacado por la rata mutante!");
            }
        }
    }

    private IEnumerator RutinaAtaque()
    {
        estaAtacando = true;

        SFXManager.Reproducir(sfxAtaqueRata);

        if (animator != null)
        {
            ActualizarDireccionAnimator(ultimaDireccionCardinal);
            animator.SetFloat(SpeedHash, 0f);
            animator.SetTrigger(AttackHash);
        }

        yield return new WaitForSeconds(pausaAlAtacar);

        estaAtacando = false;
    }

    private Vector2 ConvertirADireccionCardinal(Vector2 direccion)
    {
        if (direccion.sqrMagnitude < 0.0001f)
        {
            return ultimaDireccionCardinal;
        }

        if (Mathf.Abs(direccion.x) >= Mathf.Abs(direccion.y))
        {
            return direccion.x >= 0f ? Vector2.right : Vector2.left;
        }

        return direccion.y >= 0f ? Vector2.up : Vector2.down;
    }

    private void ActualizarDireccionAnimator(Vector2 direccionCardinal)
    {
        if (animator == null) return;
        animator.SetFloat(MoveXHash, direccionCardinal.x);
        animator.SetFloat(MoveYHash, direccionCardinal.y);
    }
}