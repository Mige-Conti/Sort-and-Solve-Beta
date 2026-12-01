using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[System.Serializable]
public class ConsejoCarga
{
    public Sprite imagenYua;
    [TextArea(2, 4)]
    public string textoConsejo;
}

[RequireComponent(typeof(UIDocument))]
public class LoadingScreenController : MonoBehaviour
{
    [Header("Configuración de Carga")]
    [Tooltip("Tiempo mínimo en pantalla para poder ver a Yua y leer el consejo")]
    public float tiempoMinimoCarga = 2.5f;

    [Tooltip("Escena de respaldo si pruebas LoadingScreen directamente desde el Editor")]
    public string escenaRespaldo = "MainMenu";

    [Header("Consejos Aleatorios (Imagen de Yua + Texto emparejados)")]
    public ConsejoCarga[] consejos;

    private VisualElement imgYua;
    private Label txtConsejo;
    private VisualElement barraRelleno;
    private Label txtPorcentaje;

    void Start()
    {
        // Aseguramos que el juego no venga congelado desde una pausa o pantalla de fin
        Time.timeScale = 1f;

        var uiDocument = GetComponent<UIDocument>();
        var root = uiDocument.rootVisualElement;

        imgYua = root.Q<VisualElement>("ImgYua");
        txtConsejo = root.Q<Label>("TxtConsejo");
        barraRelleno = root.Q<VisualElement>("BarraRelleno");
        txtPorcentaje = root.Q<Label>("TxtPorcentaje");

        MostrarConsejoAleatorio();

        string destino = string.IsNullOrEmpty(SceneLoaderData.escenaDestino)
            ? escenaRespaldo
            : SceneLoaderData.escenaDestino;

        StartCoroutine(CargarEscenaAsincrona(destino));
    }

    private void MostrarConsejoAleatorio()
    {
        if (consejos == null || consejos.Length == 0) return;

        int indice = Random.Range(0, consejos.Length);
        ConsejoCarga elegido = consejos[indice];

        if (imgYua != null && elegido.imagenYua != null)
        {
            imgYua.style.backgroundImage = new StyleBackground(elegido.imagenYua);
        }

        if (txtConsejo != null)
        {
            txtConsejo.text = elegido.textoConsejo;
        }
    }

    private IEnumerator CargarEscenaAsincrona(string nombreEscena)
    {
        AsyncOperation operacion = SceneManager.LoadSceneAsync(nombreEscena);
        operacion.allowSceneActivation = false;

        float tiempoTranscurrido = 0f;

        while (!operacion.isDone)
        {
            tiempoTranscurrido += Time.unscaledDeltaTime;

            // Unity detiene operacion.progress en 0.9 hasta que allowSceneActivation es true
            float progresoReal = Mathf.Clamp01(operacion.progress / 0.9f);
            float progresoTiempo = tiempoMinimoCarga > 0f
                ? Mathf.Clamp01(tiempoTranscurrido / tiempoMinimoCarga)
                : 1f;

            // Mostramos el menor de los dos para que la barra sea fluida y nunca salte de golpe
            float progresoVisual = Mathf.Min(progresoReal, progresoTiempo);

            ActualizarBarra(progresoVisual);

            if (progresoReal >= 1f && progresoTiempo >= 1f)
            {
                ActualizarBarra(1f);
                yield return new WaitForSecondsRealtime(0.15f);
                operacion.allowSceneActivation = true;
            }

            yield return null;
        }
    }

    private void ActualizarBarra(float progreso)
    {
        float porcentaje = progreso * 100f;

        if (barraRelleno != null)
        {
            barraRelleno.style.width = Length.Percent(porcentaje);
        }

        if (txtPorcentaje != null)
        {
            txtPorcentaje.text = $"{Mathf.RoundToInt(porcentaje)}%";
        }
    }
}