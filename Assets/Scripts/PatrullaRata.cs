using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PatrullaRata : MonoBehaviour
{
    private const int MaxNodosBFS = 250;

    private static readonly Vector2Int[] DireccionesCardinales =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    [Header("Ruta de Patrullaje")]
    [Tooltip("Arrastra aquí los objetos vacíos que servirán como puntos de ruta")]
    public Transform[] puntosDeRuta;
    public float velocidad = 2f;

    [Header("Navegación y Obstáculos (BFS)")]
    public LayerMask capaObstaculos;
    public LayerMask capaBasura;
    public float radioChequeo = 0.25f;
    public bool evitarAcido = true;
    public float intervaloRecalculo = 0.4f;

    [Header("Modo Persecución (Reto 3)")]
    public bool perseguirJugador = false;
    public bool igualarVelocidadJugador = true;
    public float multiplicadorVelocidadPersecucion = 0.95f;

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
    private Transform objetivoJugador;
    private bool estaAtacando = false;
    private Vector2 ultimaDireccionCardinal = Vector2.down;

    private List<Vector2Int> rutaActual;
    private int indicePasoRuta = 0;
    private bool tienePasoActivo = false;
    private Vector2Int celdaPasoActual;
    private Vector2Int celdaAnteriorLibre;
    private float temporizadorRecalculo = 0f;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        celdaAnteriorLibre = PosicionACelda(transform.position);
        ActualizarDireccionAnimator(ultimaDireccionCardinal);
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, 0f);
        }
    }

    private void Start()
    {
        PlayerMovement playerMovement = FindFirstObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            objetivoJugador = playerMovement.transform;
        }
        else
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) objetivoJugador = playerObj.transform;
        }

        if (perseguirJugador)
        {
            intervaloRecalculo = 0.2f;
            if (igualarVelocidadJugador && playerMovement != null)
            {
                velocidad = playerMovement.moveSpeed * multiplicadorVelocidadPersecucion;
            }
            temporizadorRecalculo = intervaloRecalculo;
        }
    }

    private void OnEnable()
    {
        temporizadorRecalculo = intervaloRecalculo;
    }

    private void OnDisable()
    {
        estaAtacando = false;
        tienePasoActivo = false;
        rutaActual = null;
    }

    private void Update()
    {
        if (DialogoManager.DialogoActivo)
        {
            EstablecerVelocidadAnimator(0f);
            return;
        }

        if (estaAtacando)
        {
            EstablecerVelocidadAnimator(0f);
            return;
        }

        // Si está en modo patrulla y no hay puntos asignados, la rata queda en Idle
        if (!perseguirJugador && (puntosDeRuta == null || puntosDeRuta.Length == 0))
        {
            EstablecerVelocidadAnimator(0f);
            return;
        }

        temporizadorRecalculo += Time.deltaTime;

        // Si la siguiente casilla se bloqueó repentinamente (ej. el jugador empujó una caja), replanificar al instante
        if (tienePasoActivo && EsCeldaBloqueada(celdaPasoActual))
        {
            tienePasoActivo = false;
            rutaActual = null;
            IntentarPrepararSiguientePaso(true);
        }

        // Si no tenemos paso activo, intentar calcular ruta (de inmediato si es nuevo paso o al cumplirse intervaloRecalculo)
        if (!tienePasoActivo)
        {
            if (temporizadorRecalculo >= intervaloRecalculo)
            {
                IntentarPrepararSiguientePaso(true);
            }

            if (!tienePasoActivo)
            {
                EstablecerVelocidadAnimator(0f);
                return;
            }
        }

        Vector2 posicionActual = transform.position;
        Vector2 destinoPaso = CeldaAPosicion(celdaPasoActual);
        Vector2 direccion = destinoPaso - posicionActual;

        if (direccion.sqrMagnitude >= 0.0001f)
        {
            ultimaDireccionCardinal = ConvertirADireccionCardinal(direccion);
            ActualizarDireccionAnimator(ultimaDireccionCardinal);
        }

        EstablecerVelocidadAnimator(1f);

        transform.position = Vector2.MoveTowards(posicionActual, destinoPaso, velocidad * Time.deltaTime);

        // Al llegar al centro de la casilla actual de la ruta
        if (Vector2.Distance(transform.position, destinoPaso) < 0.02f)
        {
            transform.position = destinoPaso;
            celdaAnteriorLibre = celdaPasoActual;
            indicePasoRuta++;
            tienePasoActivo = false;

            bool debeRecalcular = temporizadorRecalculo >= intervaloRecalculo;
            IntentarPrepararSiguientePaso(debeRecalcular);
        }
    }

    private void IntentarPrepararSiguientePaso(bool forzarRecalculo)
    {
        Vector2Int celdaOrigen = ObtenerCeldaOrigenValida();

        // Si aún tenemos pasos válidos en la ruta actual y no toca recalcular, avanzar al siguiente paso
        if (!forzarRecalculo && rutaActual != null && indicePasoRuta < rutaActual.Count)
        {
            Vector2Int siguiente = rutaActual[indicePasoRuta];
            if (!EsCeldaBloqueada(siguiente))
            {
                celdaPasoActual = siguiente;
                tienePasoActivo = true;
                return;
            }
        }

        // Modo Persecución (Reto 3): usar CalcularRutaBFS hacia la celda actual del jugador
        if (perseguirJugador)
        {
            temporizadorRecalculo = 0f;

            if (objetivoJugador == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) objetivoJugador = playerObj.transform;
            }

            if (objetivoJugador != null)
            {
                Vector2Int celdaJugador = PosicionACelda(objetivoJugador.position);
                List<Vector2Int> rutaPersecucion = CalcularRutaBFS(celdaOrigen, celdaJugador);
                if (rutaPersecucion != null && rutaPersecucion.Count > 0)
                {
                    rutaActual = rutaPersecucion;
                    indicePasoRuta = 0;
                    celdaPasoActual = rutaActual[0];
                    tienePasoActivo = true;
                    return;
                }
            }

            rutaActual = null;
            indicePasoRuta = 0;
            tienePasoActivo = false;
            return;
        }

        if (puntosDeRuta == null || puntosDeRuta.Length == 0)
        {
            tienePasoActivo = false;
            return;
        }

        // Recalcular BFS probando desde puntoActual y, si un waypoint es inalcanzable, probar los siguientes
        temporizadorRecalculo = 0f;
        int indiceBase = puntoActual;
        int intentos = puntosDeRuta.Length;

        for (int intento = 0; intento < intentos; intento++)
        {
            int indiceCandidato = (indiceBase + intento) % puntosDeRuta.Length;
            Transform waypoint = puntosDeRuta[indiceCandidato];
            if (waypoint == null) continue;

            Vector2Int celdaDestino = PosicionACelda(waypoint.position);

            // Si ya estamos en este waypoint, continuar buscando el siguiente punto de la patrulla
            if (celdaOrigen == celdaDestino)
            {
                if (puntosDeRuta.Length == 1)
                {
                    puntoActual = indiceCandidato;
                    rutaActual = null;
                    tienePasoActivo = false;
                    return;
                }

                continue;
            }

            List<Vector2Int> nuevaRuta = CalcularRutaBFS(celdaOrigen, celdaDestino);
            if (nuevaRuta != null && nuevaRuta.Count > 0)
            {
                puntoActual = indiceCandidato;
                rutaActual = nuevaRuta;
                indicePasoRuta = 0;
                celdaPasoActual = rutaActual[0];
                tienePasoActivo = true;
                return;
            }
        }

        // Ningún waypoint alcanzable en este momento: quedarse en Idle sin atravesar muros
        rutaActual = null;
        indicePasoRuta = 0;
        tienePasoActivo = false;
    }

    private Vector2Int ObtenerCeldaOrigenValida()
    {
        Vector2Int celdaActual = PosicionACelda(transform.position);
        if (!EsCeldaBloqueada(celdaActual))
        {
            celdaAnteriorLibre = celdaActual;
            return celdaActual;
        }

        return celdaAnteriorLibre;
    }

    /// <summary>
    /// Calcula la ruta más corta en cuadrícula (1x1) usando BFS en 4 direcciones cardinales.
    /// Devuelve la lista de celdas desde el primer paso hasta destino, vacía si origen == destino, o null si no hay camino.
    /// </summary>
    private List<Vector2Int> CalcularRutaBFS(Vector2Int origen, Vector2Int destino)
    {
        if (origen == destino)
        {
            return new List<Vector2Int>();
        }

        if (EsCeldaBloqueada(destino))
        {
            return null;
        }

        Queue<Vector2Int> frontera = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> padre = new Dictionary<Vector2Int, Vector2Int>();

        frontera.Enqueue(origen);
        padre[origen] = origen;

        int nodosVisitados = 0;
        bool encontrado = false;

        while (frontera.Count > 0 && nodosVisitados < MaxNodosBFS)
        {
            Vector2Int actual = frontera.Dequeue();
            nodosVisitados++;

            if (actual == destino)
            {
                encontrado = true;
                break;
            }

            for (int i = 0; i < DireccionesCardinales.Length; i++)
            {
                Vector2Int vecino = actual + DireccionesCardinales[i];
                if (padre.ContainsKey(vecino)) continue;
                if (EsCeldaBloqueada(vecino)) continue;

                padre[vecino] = actual;
                frontera.Enqueue(vecino);
            }
        }

        if (!encontrado)
        {
            return null;
        }

        List<Vector2Int> ruta = new List<Vector2Int>();
        Vector2Int cursor = destino;
        while (cursor != origen)
        {
            ruta.Add(cursor);
            cursor = padre[cursor];
        }

        ruta.Reverse();
        return ruta;
    }

    private bool EsCeldaBloqueada(Vector2Int celda)
    {
        Vector2 centro = CeldaAPosicion(celda);
        int mascaraBloqueo = capaObstaculos.value | capaBasura.value;

        Collider2D[] hits = Physics2D.OverlapCircleAll(centro, radioChequeo);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null) continue;
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;

            // 1. Muros, puertas cerradas, obstáculos o cajas/piedras
            if ((mascaraBloqueo & (1 << hit.gameObject.layer)) != 0)
            {
                if (hit.TryGetComponent(out Bache bacheEnCapa) && bacheEnCapa.estaTapado)
                {
                    continue;
                }
                return true;
            }

            // 2. Bache abierto
            if (hit.TryGetComponent(out Bache bache) && !bache.estaTapado)
            {
                return true;
            }

            // 3. Ácido (opcional)
            if (evitarAcido && hit.GetComponent<TrampaAcido>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2Int PosicionACelda(Vector2 posicion)
    {
        return new Vector2Int(Mathf.RoundToInt(posicion.x), Mathf.RoundToInt(posicion.y));
    }

    private static Vector2 CeldaAPosicion(Vector2Int celda)
    {
        return new Vector2(celda.x, celda.y);
    }

    private void EstablecerVelocidadAnimator(float valor)
    {
        if (animator != null)
        {
            animator.SetFloat(SpeedHash, valor);
        }
    }

    // Detectamos el choque sólido con el jugador
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (DialogoManager.DialogoActivo) return;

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