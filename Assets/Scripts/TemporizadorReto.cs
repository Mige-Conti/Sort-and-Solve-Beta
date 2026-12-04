using UnityEngine;
using UnityEngine.UIElements;

public class TemporizadorReto : MonoBehaviour
{
    [Header("Configuración del Contrarreloj")]
    public float tiempoLimiteSegundos = 45f;
    public string mensajeDerrotaTiempo = "¡Se agotó el tiempo del reto!";

    private GameManager gameManager;
    private VisualElement panelTemporizador;
    private Label txtTemporizador;

    private float tiempoRestante;
    private bool enTiempoCritico = false;
    private bool tiempoAgotado = false;

    private void Start()
    {
        gameManager = FindFirstObjectByType<GameManager>();
        tiempoRestante = Mathf.Max(0f, tiempoLimiteSegundos);

        VincularHUD();

        if (panelTemporizador != null)
        {
            panelTemporizador.RemoveFromClassList("tiempo-critico");
            panelTemporizador.style.display = DisplayStyle.Flex;
        }

        if (txtTemporizador != null)
        {
            txtTemporizador.RemoveFromClassList("tiempo-critico");
        }

        ActualizarTextoTemporizador();
    }

    private void Update()
    {
        if (tiempoAgotado) return;
        if (gameManager != null && gameManager.JuegoTerminado) return;
        if (DialogoManager.DialogoActivo || Time.timeScale == 0f) return;

        tiempoRestante = Mathf.Max(0f, tiempoRestante - Time.deltaTime);
        ActualizarTextoTemporizador();

        if (!enTiempoCritico && tiempoRestante <= 10f)
        {
            enTiempoCritico = true;
            if (panelTemporizador != null) panelTemporizador.AddToClassList("tiempo-critico");
            if (txtTemporizador != null) txtTemporizador.AddToClassList("tiempo-critico");
        }

        if (tiempoRestante <= 0f)
        {
            tiempoAgotado = true;
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }
            gameManager?.MostrarDerrota(mensajeDerrotaTiempo);
        }
    }

    private void VincularHUD()
    {
        if (gameManager != null && TryObtenerElementosDesdeDocumento(gameManager.GetComponent<UIDocument>()))
        {
            return;
        }

        UIDocument[] documentos = FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < documentos.Length; i++)
        {
            if (TryObtenerElementosDesdeDocumento(documentos[i]))
            {
                return;
            }
        }

        Debug.LogWarning("[TemporizadorReto] No se encontró #PanelTemporizador / #TxtTemporizador en ningún UIDocument activo.");
    }

    private bool TryObtenerElementosDesdeDocumento(UIDocument doc)
    {
        if (doc == null || doc.rootVisualElement == null) return false;

        VisualElement panel = doc.rootVisualElement.Q<VisualElement>("PanelTemporizador");
        Label texto = doc.rootVisualElement.Q<Label>("TxtTemporizador");

        if (panel != null || texto != null)
        {
            panelTemporizador = panel;
            txtTemporizador = texto;
            return true;
        }

        return false;
    }

    private void ActualizarTextoTemporizador()
    {
        if (txtTemporizador == null) return;

        int segundosTotales = Mathf.CeilToInt(tiempoRestante);
        int minutos = segundosTotales / 60;
        int segundos = segundosTotales % 60;
        txtTemporizador.text = $"{minutos:00}:{segundos:00}";
    }
}
