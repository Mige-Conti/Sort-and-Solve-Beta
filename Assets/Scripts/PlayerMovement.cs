using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Configuración de Movimiento")]
    public float moveSpeed = 5f;
    public InputAction moveAction;

    [Header("Detección de Colisiones y Cuadrícula")]
    public LayerMask capaBasura;     // SOLO la capa "Basura"
    public LayerMask capaObstaculos; // SOLO la capa "Muros" (NUNCA incluir Player ni Basura)
    public float radioChequeo = 0.2f;

    [Header("Configuración de Daño (Knockback)")]
    public float fuerzaEmpuje = 6f;
    public float tiempoEmpuje = 0.2f;
    private bool estaSiendoEmpujado = false;

    [Header("Sonidos SFX")]
    public AudioClip sfxChoquePared;
    public AudioClip sfxMoverCaja;
    public AudioClip sfxMoverPiedra;

    private const float CooldownChoquePared = 0.25f;
    private float ultimoTiempoChoque = -1f;

    private Rigidbody2D rb;
    private Animator animator;
    private bool isMoving = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        rb.position = AjustarACuadricula(rb.position);
    }

    void OnEnable() { moveAction.Enable(); }
    void OnDisable() { moveAction.Disable(); }

    void Update()
    {
        if (DialogoManager.DialogoActivo)
        {
            DetenerAnimaciones();
            return;
        }

        if (isMoving || estaSiendoEmpujado || Time.timeScale == 0f) return;

        Vector2 rawInput = moveAction.ReadValue<Vector2>();
        Vector2 movement = Vector2.zero;

        if (Mathf.Abs(rawInput.x) > 0.1f)
            movement = new Vector2(Mathf.Sign(rawInput.x), 0);
        else if (Mathf.Abs(rawInput.y) > 0.1f)
            movement = new Vector2(0, Mathf.Sign(rawInput.y));

        if (movement != Vector2.zero)
        {
            animator.SetFloat("MoveX", movement.x);
            animator.SetFloat("MoveY", movement.y);

            Vector2 posicionBase = AjustarACuadricula(rb.position);
            Vector2 targetPos = posicionBase + movement;

            // 1. Si hay un muro o un bache abierto en la casilla destino, no avanzamos
            if (Physics2D.OverlapCircle(targetPos, radioChequeo, capaObstaculos) != null || ObtenerBacheAbierto(targetPos) != null)
            {
                ReproducirChoquePared();
                DetenerAnimaciones();
                rb.MovePosition(posicionBase);
                return;
            }

            // 2. Comprobamos si hay una caja de basura o piedra en la casilla destino
            Collider2D basuraCol = Physics2D.OverlapCircle(targetPos, radioChequeo, capaBasura);
            Transform cajaAEmujar = null;
            Vector2 destinoCaja = Vector2.zero;
            Bache bacheEnDestino = null;
            TrampaAcido acidoEnDestino = null;

            if (basuraCol != null)
            {
                GridBlockMovement bloque = basuraCol.GetComponent<GridBlockMovement>();

                // Si el bloque está ocupado (disolviéndose, cayendo o reapareciendo), ignorarlo para empuje
                if (bloque != null && bloque.EstaOcupado)
                {
                    DetenerAnimaciones();
                    rb.MovePosition(posicionBase);
                    return;
                }

                destinoCaja = targetPos + movement;
                bacheEnDestino = ObtenerBacheAbierto(destinoCaja);
                acidoEnDestino = ObtenerTrampaAcido(destinoCaja);

                if (EstaBloqueadoParaCaja(destinoCaja, bacheEnDestino))
                {
                    ReproducirChoquePared();
                    DetenerAnimaciones();
                    rb.MovePosition(posicionBase);
                    return;
                }

                cajaAEmujar = basuraCol.transform;
                animator.SetBool("IsPushing", true);
            }
            else
            {
                animator.SetBool("IsPushing", false);
            }

            animator.SetFloat("Speed", 1f);
            StartCoroutine(MoveToGridPosition(posicionBase, targetPos, cajaAEmujar, targetPos, destinoCaja, bacheEnDestino, acidoEnDestino));
        }
        else
        {
            DetenerAnimaciones();
        }
    }

    private void DetenerAnimaciones()
    {
        animator.SetFloat("Speed", 0f);
        animator.SetBool("IsPushing", false);
    }

    private Bache ObtenerBacheAbierto(Vector2 posicion)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(posicion, radioChequeo);
        for (int i = 0; i < hits.Length; i++)
        {
            Bache bache = hits[i].GetComponent<Bache>();
            if (bache != null && !bache.estaTapado)
            {
                return bache;
            }
        }
        return null;
    }

    private TrampaAcido ObtenerTrampaAcido(Vector2 posicion)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(posicion, radioChequeo);
        for (int i = 0; i < hits.Length; i++)
        {
            TrampaAcido acido = hits[i].GetComponent<TrampaAcido>();
            if (acido != null)
            {
                return acido;
            }
        }
        return null;
    }

    private bool EstaBloqueadoParaCaja(Vector2 destino, Bache bachePermitido)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(destino, radioChequeo, capaObstaculos | capaBasura);
        for (int i = 0; i < hits.Length; i++)
        {
            if (bachePermitido != null && hits[i].GetComponent<Bache>() == bachePermitido)
            {
                continue;
            }
            return true;
        }
        return false;
    }

    private void ReproducirChoquePared()
    {
        if (sfxChoquePared == null) return;
        if (Time.time - ultimoTiempoChoque < CooldownChoquePared) return;

        ultimoTiempoChoque = Time.time;
        SFXManager.Reproducir(sfxChoquePared);
    }

    private IEnumerator MoveToGridPosition(Vector2 startPos, Vector2 targetPos, Transform caja, Vector2 cajaStart, Vector2 cajaTarget, Bache bacheEnDestino = null, TrampaAcido acidoEnDestino = null)
    {
        isMoving = true;
        Rigidbody2D cajaRb = caja != null ? caja.GetComponent<Rigidbody2D>() : null;

        if (caja != null)
        {
            GridBlockMovement bloqueEmpujado = caja.GetComponent<GridBlockMovement>();
            bool esPiedra = bloqueEmpujado != null && bloqueEmpujado.esPiedra;
            SFXManager.Reproducir(esPiedra ? sfxMoverPiedra : sfxMoverCaja);
        }

        float t = 0f;
        while (t < 1f)
        {
            t += Time.fixedDeltaTime * moveSpeed;
            float paso = Mathf.Clamp01(t);

            rb.MovePosition(Vector2.Lerp(startPos, targetPos, paso));

            if (caja != null)
            {
                Vector2 posCaja = Vector2.Lerp(cajaStart, cajaTarget, paso);
                if (cajaRb != null) cajaRb.MovePosition(posCaja);
                else caja.position = posCaja;
            }

            yield return new WaitForFixedUpdate();
        }

        rb.MovePosition(targetPos);

        if (caja != null)
        {
            if (cajaRb != null) cajaRb.MovePosition(cajaTarget);
            else caja.position = cajaTarget;

            GridBlockMovement bloque = caja.GetComponent<GridBlockMovement>();

            if (bacheEnDestino != null && !bacheEnDestino.estaTapado)
            {
                if (bloque != null && bloque.esPiedra)
                {
                    bloque.HundirEnBache(bacheEnDestino);
                }
                else if (bloque != null && !bloque.esPiedra)
                {
                    bloque.ProcesarCaidaEnBache();
                }
                else
                {
                    SpriteRenderer srPiedra = caja.GetComponent<SpriteRenderer>();
                    bacheEnDestino.RellenarConPiedra(srPiedra != null ? srPiedra.sprite : null);
                    Destroy(caja.gameObject);
                }
            }
            else if (acidoEnDestino != null && bloque != null && !bloque.esPiedra && !bloque.EstaOcupado)
            {
                bloque.ProcesarDesintegracionEnAcido();
            }
        }

        isMoving = false;
    }

    private Vector2 AjustarACuadricula(Vector2 pos)
    {
        return new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
    }

    public void AplicarEmpuje(Vector2 posicionAmenaza)
    {
        StopAllCoroutines();
        isMoving = false;
        DetenerAnimaciones();
        StartCoroutine(RutinaEmpuje(posicionAmenaza));
    }

    private IEnumerator RutinaEmpuje(Vector2 posicionAmenaza)
    {
        estaSiendoEmpujado = true;
        Vector2 direccionEmpuje = (rb.position - posicionAmenaza).normalized;

        float tiempoPasado = 0f;
        while (tiempoPasado < tiempoEmpuje)
        {
            rb.MovePosition(rb.position + direccionEmpuje * fuerzaEmpuje * Time.fixedDeltaTime);
            tiempoPasado += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.MovePosition(AjustarACuadricula(rb.position));
        estaSiendoEmpujado = false;
    }
}