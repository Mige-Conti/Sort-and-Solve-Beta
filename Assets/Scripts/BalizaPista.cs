using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider2D))]
public class BalizaPista : MonoBehaviour
{
    [Header("Interacción")]
    public InputAction accionInteractuar = new InputAction("Interactuar", InputActionType.Button, "<Keyboard>/e");
    [Tooltip("Opcional: icono flotante como '[E]' que aparece cuando Jack se acerca")]
    public GameObject indicadorVisual;

    [Header("Pista de Kate para este nivel")]
    public LineaDialogo[] pistaKate;

    [Header("Sonidos SFX")]
    public AudioClip sfxBalizaKate;

    private bool jugadorEnContacto = false;
    private DialogoManager dialogoManager;

    void Start()
    {
        dialogoManager = FindFirstObjectByType<DialogoManager>();
        if (indicadorVisual != null) indicadorVisual.SetActive(false);
    }

    void OnEnable()
    {
        accionInteractuar.Enable();
        accionInteractuar.performed += OnInteractuar;
    }

    void OnDisable()
    {
        accionInteractuar.performed -= OnInteractuar;
        accionInteractuar.Disable();
    }

    private void OnInteractuar(InputAction.CallbackContext context)
    {
        if (!jugadorEnContacto || Time.timeScale == 0f) return;
        if (dialogoManager == null || dialogoManager.EstaMostrandoDialogo) return;

        SFXManager.Reproducir(sfxBalizaKate);
        dialogoManager.MostrarPista(pistaKate);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        jugadorEnContacto = true;
        if (indicadorVisual != null) indicadorVisual.SetActive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        jugadorEnContacto = false;
        if (indicadorVisual != null) indicadorVisual.SetActive(false);
    }
}