using System.Collections;
using UnityEngine;

public class GridBlockMovement : MonoBehaviour
{
    [Header("Configuración del Bloque")]
    public bool esPiedra = false;
    public string tachoCorrecto = "TachoAzul";

    [Header("Configuración de Cuadrícula")]
    public float gridSize = 1f;
    public float moveDuration = 0.2f;

    [Header("Animación de Reciclaje")]
    public float duracionReciclaje = 0.2f;
    public float duracionHundimientoPiedra = 0.15f;

    [Header("Sonidos SFX")]
    public AudioClip sfxBasuraCorrecta;

    public bool EstaOcupado { get; private set; }

    private bool isMoving = false;
    private bool yaReciclada = false;
    private bool yaHundida = false;
    private Vector2 posicionInicial;
    private Vector2 startPosition;
    private Vector3 escalaOriginal = Vector3.one;
    private Quaternion rotacionOriginal = Quaternion.identity;
    private Color colorOriginal = Color.white;

    private Rigidbody2D rb;
    private Collider2D col2D;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col2D = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        escalaOriginal = transform.localScale;
        rotacionOriginal = transform.rotation;
        if (spriteRenderer != null)
        {
            colorOriginal = spriteRenderer.color;
        }
    }

    private void Start()
    {
        posicionInicial = new Vector2(Mathf.Round(transform.position.x), Mathf.Round(transform.position.y));
        startPosition = posicionInicial;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (EstaOcupado) return;

        if (!esPiedra && !yaReciclada && !string.IsNullOrEmpty(tachoCorrecto) && other.CompareTag(tachoCorrecto))
        {
            IniciarReciclaje(other.transform.position);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (EstaOcupado || yaReciclada || yaHundida) return;

        if (collision.gameObject.CompareTag("Player") && !isMoving)
        {
            Vector2 pushDirection = transform.position - collision.transform.position;

            Vector2 snapDirection = Vector2.zero;
            if (Mathf.Abs(pushDirection.x) > Mathf.Abs(pushDirection.y))
                snapDirection = new Vector2(Mathf.Sign(pushDirection.x), 0);
            else
                snapDirection = new Vector2(0, Mathf.Sign(pushDirection.y));

            Vector2 targetPosition = (Vector2)transform.position + (snapDirection * gridSize);
            CheckTargetAndMove(targetPosition);
        }
    }

    private void CheckTargetAndMove(Vector2 targetPos)
    {
        Collider2D hit = Physics2D.OverlapCircle(targetPos, 0.1f);

        if (hit != null)
        {
            if (hit.CompareTag("Wall") || hit.CompareTag("Basura") || hit.CompareTag("Piedra"))
            {
                return;
            }

            if (hit.tag.Contains("Tacho"))
            {
                if (!esPiedra && !yaReciclada && !string.IsNullOrEmpty(tachoCorrecto) && hit.CompareTag(tachoCorrecto))
                {
                    IniciarReciclaje(hit.transform.position);
                    return;
                }
                else
                {
                    Debug.Log("¡Error! Tacho incorrecto.");
                    transform.position = startPosition;
                    return;
                }
            }

            // Lógica predictiva para el Bache
            if (hit.CompareTag("Bache"))
            {
                StartCoroutine(MoveIntoBache(targetPos, hit.gameObject));
                return;
            }

            // Lógica predictiva para el Ácido
            if (hit.CompareTag("Acido"))
            {
                // Reutilizamos el deslizamiento y aplicamos penalización
                StartCoroutine(MoveIntoAcido(targetPos));
                return;
            }
        }

        StartCoroutine(MoveToPosition(targetPos));
    }

    private void IniciarReciclaje(Vector3 posicionTacho)
    {
        if (yaReciclada || EstaOcupado) return;

        EstaOcupado = true;
        yaReciclada = true;
        isMoving = true;

        SFXManager.Reproducir(sfxBasuraCorrecta);
        Debug.Log("¡Correcto! Basura reciclada.");

        if (col2D != null)
        {
            col2D.enabled = false;
        }

        transform.position = posicionTacho;
        if (rb != null)
        {
            rb.position = posicionTacho;
        }

        StartCoroutine(RutinaReciclaje(posicionTacho));
    }

    private IEnumerator RutinaReciclaje(Vector3 posicionTacho)
    {
        Vector3 escalaInicial = transform.localScale;
        Color colorInicial = spriteRenderer != null ? spriteRenderer.color : Color.white;
        float duracion = Mathf.Max(0.01f, duracionReciclaje);
        float tiempoTranscurrido = 0f;

        while (tiempoTranscurrido < duracion)
        {
            tiempoTranscurrido += Time.deltaTime;
            float t = Mathf.Clamp01(tiempoTranscurrido / duracion);

            transform.position = posicionTacho;
            if (rb != null)
            {
                rb.position = posicionTacho;
            }

            transform.localScale = Vector3.Lerp(escalaInicial, Vector3.zero, t);

            if (spriteRenderer != null)
            {
                Color c = colorInicial;
                c.a = Mathf.Lerp(colorInicial.a, 0f, t);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        transform.localScale = Vector3.zero;
        if (spriteRenderer != null)
        {
            Color c = colorInicial;
            c.a = 0f;
            spriteRenderer.color = c;
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null)
        {
            gm.RegistrarBasuraReciclada();
        }

        Destroy(gameObject);
    }

    // Corrutina especial para disolver la caja o penalizarla
    private IEnumerator MoveIntoAcido(Vector2 target)
    {
        isMoving = true;
        Vector2 start = transform.position;
        float elapsedTime = 0;

        // Deslizamos la caja hacia el ácido
        while (elapsedTime < moveDuration)
        {
            transform.position = Vector2.Lerp(start, target, elapsedTime / moveDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = target;
        isMoving = false;

        Debug.Log("¡El bloque cayó en el ácido! Bloque destruido. Reiniciando nivel...");
        // Como la pieza se perdió, obligamos al jugador a reiniciar el puzzle
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    // Corrutina normal
    private IEnumerator MoveToPosition(Vector2 target)
    {
        isMoving = true;
        Vector2 start = transform.position;
        float elapsedTime = 0;

        while (elapsedTime < moveDuration)
        {
            transform.position = Vector2.Lerp(start, target, elapsedTime / moveDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = target;
        isMoving = false;
    }

    // Corrutina especial que resuelve la caída después de deslizarse
    private IEnumerator MoveIntoBache(Vector2 target, GameObject bache)
    {
        isMoving = true;
        Vector2 start = transform.position;
        float elapsedTime = 0;

        // Deslizamos la caja hacia el bache ignorando que es sólido
        while (elapsedTime < moveDuration)
        {
            transform.position = Vector2.Lerp(start, target, elapsedTime / moveDuration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = target;
        isMoving = false;

        // Una vez posicionados exactamente sobre el bache, ejecutamos la lógica
        if (esPiedra)
        {
            if (bache != null && bache.TryGetComponent(out Bache componenteBache))
            {
                HundirEnBache(componenteBache);
            }
            else
            {
                Debug.Log("¡Bache rellenado! Ahora es suelo transitable.");
                if (bache != null) Destroy(bache);
                Destroy(gameObject);
            }
        }
        else
        {
            Debug.Log("¡La basura cayó en el bache! Penalización.");
            transform.position = startPosition;
        }
    }

    public void HundirEnBache(Bache bache)
    {
        if (!esPiedra || EstaOcupado || yaHundida || bache == null || bache.estaTapado) return;

        EstaOcupado = true;
        yaHundida = true;
        isMoving = true;

        if (col2D != null)
        {
            col2D.enabled = false;
        }

        Sprite spritePiedra = spriteRenderer != null ? spriteRenderer.sprite : null;
        bache.RellenarConPiedra(spritePiedra);

        StartCoroutine(RutinaHundimientoPiedra(bache.transform.position));
    }

    public void ProcesarDesintegracionEnAcido()
    {
        if (esPiedra || EstaOcupado || yaReciclada) return;

        StartCoroutine(RutinaDesintegracionEnAcido());
    }

    private IEnumerator RutinaDesintegracionEnAcido()
    {
        EstaOcupado = true;
        isMoving = true;

        if (col2D != null)
        {
            col2D.enabled = false;
        }

        Vector3 escalaInicio = transform.localScale;
        Color colorInicio = spriteRenderer != null ? spriteRenderer.color : colorOriginal;
        Color colorAcido = new Color(0.45f, 1f, 0.25f, 0f);
        const float duracion = 0.35f;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);

            transform.localScale = Vector3.Lerp(escalaInicio, Vector3.zero, t);

            if (spriteRenderer != null)
            {
                Color tintado = Color.Lerp(colorInicio, new Color(0.45f, 1f, 0.25f, colorInicio.a), Mathf.Clamp01(t * 2f));
                tintado.a = Mathf.Lerp(colorInicio.a, colorAcido.a, t);
                spriteRenderer.color = tintado;
            }

            yield return null;
        }

        transform.localScale = Vector3.zero;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorAcido;
        }

        PlayerHealth saludJugador = FindFirstObjectByType<PlayerHealth>();
        if (saludJugador != null)
        {
            saludJugador.RecibirDano(transform.position, aplicarEmpuje: false, ignorarInvulnerabilidad: true);
            if (!saludJugador.EstaVivo)
            {
                yield break;
            }
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null && gm.JuegoTerminado)
        {
            yield break;
        }

        yield return StartCoroutine(ReaparecerEnPosicionInicial());
    }

    public void ProcesarCaidaEnBache()
    {
        if (esPiedra || EstaOcupado || yaReciclada) return;

        StartCoroutine(RutinaCaidaEnBache());
    }

    private IEnumerator RutinaCaidaEnBache()
    {
        EstaOcupado = true;
        isMoving = true;

        if (col2D != null)
        {
            col2D.enabled = false;
        }

        Vector3 posicionInicio = transform.position;
        Vector3 escalaInicio = transform.localScale;
        Quaternion rotacionInicio = transform.rotation;
        Quaternion rotacionDestino = rotacionInicio * Quaternion.Euler(0f, 0f, -35f);
        Color colorInicio = spriteRenderer != null ? spriteRenderer.color : colorOriginal;
        Color colorOscuro = new Color(0.15f, 0.15f, 0.2f, 0f);

        const float duracion = 0.3f;
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);

            transform.position = Vector3.Lerp(posicionInicio, posicionInicio + new Vector3(0f, -0.12f, 0f), t);
            if (rb != null)
            {
                rb.position = transform.position;
            }

            transform.localScale = Vector3.Lerp(escalaInicio, Vector3.zero, t);
            transform.rotation = Quaternion.Lerp(rotacionInicio, rotacionDestino, t);

            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.Lerp(colorInicio, colorOscuro, t);
            }

            yield return null;
        }

        transform.localScale = Vector3.zero;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorOscuro;
        }

        GameManager gm = FindFirstObjectByType<GameManager>();
        bool seDisparoGameOver = gm != null && gm.RegistrarCaidaBasuraEnBache();
        if (seDisparoGameOver)
        {
            yield break;
        }

        yield return StartCoroutine(ReaparecerEnPosicionInicial());
    }

    private IEnumerator ReaparecerEnPosicionInicial()
    {
        while (EstaPosicionInicialOcupada())
        {
            GameManager gmEspera = FindFirstObjectByType<GameManager>();
            if (gmEspera != null && gmEspera.JuegoTerminado)
            {
                yield break;
            }

            yield return new WaitForSeconds(0.15f);
        }

        transform.position = posicionInicial;
        if (rb != null)
        {
            rb.position = posicionInicial;
        }

        transform.rotation = rotacionOriginal;
        transform.localScale = Vector3.zero;

        if (spriteRenderer != null)
        {
            spriteRenderer.color = colorOriginal;
        }

        if (col2D != null)
        {
            col2D.enabled = true;
        }

        const float duracionPopIn = 0.2f;
        float tiempo = 0f;

        while (tiempo < duracionPopIn)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracionPopIn);
            transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal, t);
            yield return null;
        }

        transform.localScale = escalaOriginal;
        isMoving = false;
        EstaOcupado = false;
    }

    private bool EstaPosicionInicialOcupada()
    {
        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (jugador != null && jugador.activeInHierarchy && Vector2.Distance(jugador.transform.position, posicionInicial) < 0.45f)
        {
            return true;
        }

        GridBlockMovement[] bloques = FindObjectsByType<GridBlockMovement>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < bloques.Length; i++)
        {
            GridBlockMovement otro = bloques[i];
            if (otro == null || otro == this) continue;
            if (otro.col2D != null && !otro.col2D.enabled) continue;

            if (Vector2.Distance(otro.transform.position, posicionInicial) < 0.45f)
            {
                return true;
            }
        }

        return false;
    }

    private IEnumerator RutinaHundimientoPiedra(Vector3 posicionBache)
    {
        Vector3 escalaInicial = transform.localScale;
        Color colorInicial = spriteRenderer != null ? spriteRenderer.color : Color.white;
        float duracion = Mathf.Max(0.01f, duracionHundimientoPiedra);
        float tiempo = 0f;

        while (tiempo < duracion)
        {
            tiempo += Time.deltaTime;
            float t = Mathf.Clamp01(tiempo / duracion);

            transform.position = Vector3.Lerp(posicionBache, posicionBache + new Vector3(0f, -0.08f, 0f), t);
            if (rb != null)
            {
                rb.position = transform.position;
            }

            transform.localScale = Vector3.Lerp(escalaInicial, escalaInicial * 0.55f, t);

            if (spriteRenderer != null)
            {
                Color c = colorInicial;
                c.a = Mathf.Lerp(colorInicial.a, 0f, t);
                spriteRenderer.color = c;
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}