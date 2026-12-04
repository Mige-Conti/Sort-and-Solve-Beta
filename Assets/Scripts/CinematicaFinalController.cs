using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class CinematicaFinalController : MonoBehaviour
{
    [Header("Video de la Cinemática")]
    public VideoClip clipCinematica;
    [Tooltip("Respaldo opcional en StreamingAssets (útil para WebGL si clipCinematica está vacío)")]
    public string nombreVideoStreamingAssets = "";

    [Header("Retorno al Menú")]
    public string escenaMenuPrincipal = "MainMenu";
    public bool usarPantallaCargaAlVolver = false;
    public string escenaPantallaCarga = "LoadingScreen";
    public float tiempoEsperaParaSaltar = 1.0f;

    [Header("Transición de Fundido")]
    public float duracionFundido = 0.5f;

    private VideoPlayer videoPlayer;
    private Button btnSaltar;
    private VisualElement overlayFade;

    private float tiempoTranscurrido = 0f;
    private bool puedeSaltar = false;
    private bool saliendo = false;
    private Coroutine corutinaFadeEntrada;

    private void Start()
    {
        Time.timeScale = 1f;

        ConfigurarUI();
        ConfigurarYReproducirVideo();

        if (overlayFade != null)
        {
            corutinaFadeEntrada = StartCoroutine(RutinaFundido(1f, 0f, duracionFundido));
        }
    }

    private void Update()
    {
        if (saliendo) return;

        tiempoTranscurrido += Time.unscaledDeltaTime;

        if (!puedeSaltar && tiempoTranscurrido >= tiempoEsperaParaSaltar)
        {
            puedeSaltar = true;
            if (btnSaltar != null)
            {
                btnSaltar.SetEnabled(true);
                btnSaltar.AddToClassList("visible");
            }
        }

        if (puedeSaltar)
        {
            Keyboard teclado = Keyboard.current;
            if (teclado != null && (teclado.spaceKey.wasPressedThisFrame || teclado.escapeKey.wasPressedThisFrame))
            {
                IniciarSalida();
            }
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= AlFinalizarVideo;
        }
    }

    private void ConfigurarUI()
    {
        UIDocument uiDocument = GetComponent<UIDocument>();
        if (uiDocument == null)
        {
            uiDocument = FindFirstObjectByType<UIDocument>();
        }

        if (uiDocument == null || uiDocument.rootVisualElement == null) return;

        VisualElement root = uiDocument.rootVisualElement;
        btnSaltar = root.Q<Button>("BtnSaltarCinematica");
        overlayFade = root.Q<VisualElement>("OverlayFade");

        if (btnSaltar != null)
        {
            btnSaltar.SetEnabled(false);
            btnSaltar.RemoveFromClassList("visible");
            btnSaltar.clicked += IntentarSaltar;
        }

        if (overlayFade != null)
        {
            overlayFade.style.opacity = 1f;
        }
    }

    private void ConfigurarYReproducirVideo()
    {
        videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null) return;

        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.renderMode = VideoRenderMode.CameraNearPlane;
        videoPlayer.targetCamera = Camera.main;
        videoPlayer.aspectRatio = VideoAspectRatio.FitInside;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.loopPointReached += AlFinalizarVideo;

        if (clipCinematica != null)
        {
            videoPlayer.source = VideoSource.VideoClip;
            videoPlayer.clip = clipCinematica;
            videoPlayer.Play();
        }
        else if (!string.IsNullOrWhiteSpace(nombreVideoStreamingAssets))
        {
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = Path.Combine(Application.streamingAssetsPath, nombreVideoStreamingAssets.Trim());
            videoPlayer.Play();
        }
        else
        {
            Debug.LogWarning("[CinematicaFinalController] No se asignó 'clipCinematica' ni 'nombreVideoStreamingAssets'.");
        }
    }

    private void IntentarSaltar()
    {
        if (!puedeSaltar || saliendo) return;
        IniciarSalida();
    }

    private void AlFinalizarVideo(VideoPlayer vp)
    {
        IniciarSalida();
    }

    private void IniciarSalida()
    {
        if (saliendo) return;
        saliendo = true;

        if (corutinaFadeEntrada != null)
        {
            StopCoroutine(corutinaFadeEntrada);
            corutinaFadeEntrada = null;
        }

        if (btnSaltar != null)
        {
            btnSaltar.SetEnabled(false);
        }

        StartCoroutine(RutinaSalida());
    }

    private IEnumerator RutinaSalida()
    {
        if (overlayFade != null)
        {
            float opacidadActual = overlayFade.resolvedStyle.opacity;
            yield return StartCoroutine(RutinaFundido(opacidadActual, 1f, duracionFundido));
        }
        else
        {
            yield return new WaitForSecondsRealtime(duracionFundido);
        }

        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }

        string destinoMenu = string.IsNullOrWhiteSpace(escenaMenuPrincipal) ? "MainMenu" : escenaMenuPrincipal.Trim();

        if (usarPantallaCargaAlVolver)
        {
            if (!Application.CanStreamedLevelBeLoaded(destinoMenu))
            {
                Debug.LogWarning($"[CinematicaFinalController] La escena destino '{destinoMenu}' no está en Build Profiles / Build Settings.");
                yield break;
            }

            SceneLoaderData.escenaDestino = destinoMenu;
            string pantallaCarga = string.IsNullOrWhiteSpace(escenaPantallaCarga) ? "LoadingScreen" : escenaPantallaCarga.Trim();

            if (!Application.CanStreamedLevelBeLoaded(pantallaCarga))
            {
                Debug.LogWarning($"[CinematicaFinalController] La escena de carga '{pantallaCarga}' no está en Build Profiles / Build Settings. Cargando '{destinoMenu}' directamente.");
                SceneManager.LoadScene(destinoMenu);
                yield break;
            }

            SceneManager.LoadScene(pantallaCarga);
        }
        else
        {
            if (!Application.CanStreamedLevelBeLoaded(destinoMenu))
            {
                Debug.LogWarning($"[CinematicaFinalController] La escena '{destinoMenu}' no está en Build Profiles / Build Settings.");
                yield break;
            }

            SceneManager.LoadScene(destinoMenu);
        }
    }

    private IEnumerator RutinaFundido(float origen, float destino, float duracion)
    {
        if (overlayFade == null) yield break;

        float duracionSegura = Mathf.Max(0.01f, duracion);
        float tiempo = 0f;
        overlayFade.style.opacity = origen;

        while (tiempo < duracionSegura)
        {
            tiempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tiempo / duracionSegura);
            overlayFade.style.opacity = Mathf.Lerp(origen, destino, t);
            yield return null;
        }

        overlayFade.style.opacity = destino;
    }
}
