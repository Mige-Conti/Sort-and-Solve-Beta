using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using UnityEngine.Audio; // Necesario para el AudioMixer
using UnityEngine.Video; // Necesario para el visor con VideoClip / RenderTexture

public class MainMenuController : MonoBehaviour
{
    [Header("Configuración de Audio")]
    public AudioMixer audioMixer;
    public AudioSource sfxSource;
    public AudioClip sonidoHover;
    public AudioClip sonidoClick;

    [Header("Selector de Mundos")]
    public DatosMundo[] mundos;
    public VideoPlayer videoPlayerVisor;
    public RenderTexture renderTextureVisor;
    public string escenaPantallaCarga = "LoadingScreen";
    public float duracionTransicionMundo = 0.22f;

    [Header("Visibilidad de Menú")]
    public bool mostrarBotonPruebas = true;

    private VisualElement contenedorPrincipal;
    private VisualElement menuBotones;
    private VisualElement panelNiveles;
    private VisualElement panelAjustes;
    private Slider sldMusica;
    private Slider sldEfectos;

    // Referencias del Selector de Mundos
    private VisualElement panelSelectorMundos;
    private VisualElement tarjetaMundo;
    private VisualElement marcoVisorMundo;
    private VisualElement visorMundoAnimado;
    private VisualElement columnaDerechaMundo;
    private Label txtNombreMundo;
    private Label lblTituloNiveles;
    private Button[] botonesNivel;
    private Button btnSiguienteMundo;
    private Button btnVolverMundos;

    private int indiceMundoActual = 0;
    private bool estaTransicionandoMundo = false;
    private Coroutine corutinaTransicionMundo;
    private Coroutine corutinaAnimacionSprites;
    private RenderTexture renderTextureRuntime;

    private void Reset()
    {
        mundos = CrearMundosPorDefecto();
    }

    private void OnEnable()
    {
        var uiDocument = GetComponent<UIDocument>();
        var root = uiDocument.rootVisualElement;

        contenedorPrincipal = root.Q<VisualElement>("ContenedorPrincipal");
        menuBotones = root.Q<VisualElement>("MenuBotones");
        panelNiveles = root.Q<VisualElement>("PanelNiveles");
        panelAjustes = root.Q<VisualElement>("PanelAjustes");

        // --- REFERENCIAS SELECTOR DE MUNDOS ---
        panelSelectorMundos = root.Q<VisualElement>("PanelSelectorMundos");
        tarjetaMundo = root.Q<VisualElement>("TarjetaMundo");
        marcoVisorMundo = root.Q<VisualElement>("MarcoVisorMundo");
        visorMundoAnimado = root.Q<VisualElement>("VisorMundoAnimado");
        columnaDerechaMundo = root.Q<VisualElement>("ColumnaDerechaMundo");
        txtNombreMundo = root.Q<Label>("TxtNombreMundo");
        lblTituloNiveles = root.Q<Label>("LblTituloNiveles");
        btnSiguienteMundo = root.Q<Button>("BtnSiguienteMundo");
        btnVolverMundos = root.Q<Button>("BtnVolverMundos");

        botonesNivel = new Button[]
        {
            root.Q<Button>("BtnNivel1"),
            root.Q<Button>("BtnNivel2"),
            root.Q<Button>("BtnNivel3")
        };

        if (mundos == null || mundos.Length == 0)
        {
            mundos = CrearMundosPorDefecto();
        }

        // --- SISTEMA DE AUDIO (SLIDERS) ---
        sldMusica = root.Q<Slider>("SldVolumenMusica");
        sldEfectos = root.Q<Slider>("SldVolumenEfectos");

        if (sldMusica != null)
        {
            // Cargar volumen guardado (100 por defecto)
            sldMusica.value = PlayerPrefs.GetFloat("VolMusica", 100f);
            sldMusica.RegisterValueChangedCallback(evt => SetVolumen("VolMusica", evt.newValue));
            SetVolumen("VolMusica", sldMusica.value);
        }

        if (sldEfectos != null)
        {
            sldEfectos.value = PlayerPrefs.GetFloat("VolEfectos", 100f);
            sldEfectos.RegisterValueChangedCallback(evt => SetVolumen("VolEfectos", evt.newValue));
            SetVolumen("VolEfectos", sldEfectos.value);
        }

        // --- INYECCIÓN DE SFX A TODOS LOS BOTONES ---
        // Buscamos cualquier botón en la pantalla y le asignamos los sonidos
        root.Query<Button>().ForEach(btn =>
        {
            // Al pasar el ratón por encima (Hover)
            btn.RegisterCallback<PointerEnterEvent>(evt => PlaySFX(sonidoHover));
            // Al hacer clic
            btn.RegisterCallback<ClickEvent>(evt => PlaySFX(sonidoClick));
        });

        // --- NAVEGACIÓN ---
        var btnJugar = root.Q<Button>("BtnJugar");
        var btnPruebas = root.Q<Button>("BtnPruebas");
        var btnAjustes = root.Q<Button>("BtnAjustes");
        var btnSalir = root.Q<Button>("BtnSalir");
        var btnMovimiento = root.Q<Button>("BtnMovimiento");
        var btnBaches = root.Q<Button>("BtnBaches");
        var btnAcido = root.Q<Button>("BtnAcido");
        var btnVolver = root.Q<Button>("BtnVolver");
        var btnVolverAjustes = root.Q<Button>("BtnVolverAjustes");

        if (btnJugar != null)
        {
            btnJugar.SetEnabled(true);
            btnJugar.clicked += AbrirSelectorMundos;
        }

        if (btnVolverMundos != null) btnVolverMundos.clicked += CerrarSelectorMundos;
        if (btnSiguienteMundo != null) btnSiguienteMundo.clicked += AvanzarSiguienteMundo;

        for (int i = 0; i < botonesNivel.Length; i++)
        {
            int indiceNivel = i;
            if (botonesNivel[i] != null)
            {
                botonesNivel[i].clicked += () => CargarNivelSeleccionado(indiceNivel);
            }
        }

        if (btnSalir != null) btnSalir.clicked += () => Application.Quit();

        if (btnPruebas != null)
        {
            btnPruebas.text = "Extras";
            btnPruebas.style.display = mostrarBotonPruebas ? DisplayStyle.Flex : DisplayStyle.None;
            btnPruebas.clicked += () => {
                menuBotones.style.display = DisplayStyle.None;
                panelNiveles.style.display = DisplayStyle.Flex;
            };
        }

        if (!mostrarBotonPruebas && panelNiveles != null)
        {
            panelNiveles.style.display = DisplayStyle.None;
        }
        if (btnVolver != null) btnVolver.clicked += () => {
            panelNiveles.style.display = DisplayStyle.None;
            menuBotones.style.display = DisplayStyle.Flex;
        };

        if (btnAjustes != null) btnAjustes.clicked += () => {
            menuBotones.style.display = DisplayStyle.None;
            panelAjustes.style.display = DisplayStyle.Flex;
        };
        if (btnVolverAjustes != null) btnVolverAjustes.clicked += () => {
            panelAjustes.style.display = DisplayStyle.None;
            menuBotones.style.display = DisplayStyle.Flex;
        };

        if (btnMovimiento != null)
        {
            btnMovimiento.text = "Reto 1: Contrarreloj";
            btnMovimiento.clicked += () => CargarEscenaConPantallaCarga("Reto1");
        }
        if (btnBaches != null)
        {
            btnBaches.text = "Reto 2: Laberinto de Puertas";
            btnBaches.clicked += () => CargarEscenaConPantallaCarga("Reto2");
        }
        if (btnAcido != null)
        {
            btnAcido.text = "Reto 3: Persecución";
            btnAcido.clicked += () => CargarEscenaConPantallaCarga("Reto3");
        }
    }

    private void CargarEscenaConPantallaCarga(string nombreEscena)
    {
        if (string.IsNullOrWhiteSpace(nombreEscena)) return;

        SceneLoaderData.escenaDestino = nombreEscena;
        string escenaCarga = string.IsNullOrWhiteSpace(escenaPantallaCarga) ? "LoadingScreen" : escenaPantallaCarga;
        SceneManager.LoadScene(escenaCarga);
    }

    private void OnDisable()
    {
        DetenerTransicionMundo();
        DetenerAnimacionVisor();
    }

    private void OnDestroy()
    {
        if (videoPlayerVisor != null)
        {
            videoPlayerVisor.prepareCompleted -= AlPrepararVideoVisor;
        }

        if (renderTextureRuntime != null)
        {
            renderTextureRuntime.Release();
            Destroy(renderTextureRuntime);
            renderTextureRuntime = null;
        }
    }

    // --- SELECTOR DE MUNDOS ---
    private void AbrirSelectorMundos()
    {
        if (mundos == null || mundos.Length == 0)
        {
            mundos = CrearMundosPorDefecto();
        }

        DetenerTransicionMundo();

        if (menuBotones != null) menuBotones.style.display = DisplayStyle.None;
        if (panelNiveles != null) panelNiveles.style.display = DisplayStyle.None;
        if (panelAjustes != null) panelAjustes.style.display = DisplayStyle.None;
        if (contenedorPrincipal != null) contenedorPrincipal.style.display = DisplayStyle.None;

        if (panelSelectorMundos != null) panelSelectorMundos.style.display = DisplayStyle.Flex;

        if (tarjetaMundo != null)
        {
            tarjetaMundo.RemoveFromClassList("tarjeta-salida");
            tarjetaMundo.RemoveFromClassList("tarjeta-entrada-prep");
        }

        indiceMundoActual = Mathf.Clamp(indiceMundoActual, 0, mundos.Length - 1);
        AplicarDatosMundo(mundos[indiceMundoActual]);
    }

    private void CerrarSelectorMundos()
    {
        DetenerTransicionMundo();
        DetenerAnimacionVisor();

        if (panelSelectorMundos != null) panelSelectorMundos.style.display = DisplayStyle.None;
        if (contenedorPrincipal != null) contenedorPrincipal.style.display = DisplayStyle.Flex;
        if (menuBotones != null) menuBotones.style.display = DisplayStyle.Flex;
    }

    private void AvanzarSiguienteMundo()
    {
        if (estaTransicionandoMundo || mundos == null || mundos.Length == 0) return;

        if (mundos.Length == 1)
        {
            AplicarDatosMundo(mundos[0]);
            return;
        }

        corutinaTransicionMundo = StartCoroutine(TransicionSiguienteMundo());
    }

    private IEnumerator TransicionSiguienteMundo()
    {
        estaTransicionandoMundo = true;

        if (tarjetaMundo != null)
        {
            tarjetaMundo.AddToClassList("tarjeta-salida");
            yield return new WaitForSecondsRealtime(duracionTransicionMundo);
        }

        indiceMundoActual = (indiceMundoActual + 1) % mundos.Length;
        AplicarDatosMundo(mundos[indiceMundoActual]);

        if (tarjetaMundo != null)
        {
            tarjetaMundo.RemoveFromClassList("tarjeta-salida");
            tarjetaMundo.AddToClassList("tarjeta-entrada-prep");

            // Esperar dos frames para que UI Toolkit aplique el estado inicial sin transición
            yield return null;
            yield return null;

            tarjetaMundo.RemoveFromClassList("tarjeta-entrada-prep");
            yield return new WaitForSecondsRealtime(duracionTransicionMundo);
        }

        estaTransicionandoMundo = false;
        corutinaTransicionMundo = null;
    }

    private void DetenerTransicionMundo()
    {
        if (corutinaTransicionMundo != null)
        {
            StopCoroutine(corutinaTransicionMundo);
            corutinaTransicionMundo = null;
        }

        estaTransicionandoMundo = false;

        if (tarjetaMundo != null)
        {
            tarjetaMundo.RemoveFromClassList("tarjeta-salida");
            tarjetaMundo.RemoveFromClassList("tarjeta-entrada-prep");
        }
    }

    private void AplicarDatosMundo(DatosMundo mundo)
    {
        if (mundo == null) return;

        Color acento = mundo.colorAcento;
        Color acentoMarco = new Color(acento.r, acento.g, acento.b, 0.6f);
        Color acentoDivisor = new Color(acento.r, acento.g, acento.b, 0.45f);

        if (txtNombreMundo != null)
        {
            txtNombreMundo.text = string.IsNullOrWhiteSpace(mundo.nombreMundo)
                ? $"Mundo {indiceMundoActual + 1}"
                : mundo.nombreMundo;
            txtNombreMundo.style.color = acento;
        }

        if (lblTituloNiveles != null)
        {
            lblTituloNiveles.style.color = acento;
        }

        AplicarColorBorde(tarjetaMundo, acento);
        AplicarColorBorde(marcoVisorMundo, acentoMarco);

        if (columnaDerechaMundo != null)
        {
            columnaDerechaMundo.style.borderLeftColor = acentoDivisor;
        }

        if (btnSiguienteMundo != null)
        {
            AplicarColorBorde(btnSiguienteMundo, acento);
            btnSiguienteMundo.style.color = acento;
        }

        for (int i = 0; i < botonesNivel.Length; i++)
        {
            Button btn = botonesNivel[i];
            if (btn == null) continue;

            DatosNivel datosNivel = (mundo.niveles != null && i < mundo.niveles.Length)
                ? mundo.niveles[i]
                : null;

            string textoNivel = (datosNivel != null && !string.IsNullOrWhiteSpace(datosNivel.nombreNivel))
                ? datosNivel.nombreNivel
                : $"Nivel {i + 1}";

            btn.text = textoNivel;
            btn.style.borderLeftColor = acento;
        }

        ActualizarAnimacionVisor(mundo);
    }

    private void ActualizarAnimacionVisor(DatosMundo mundo)
    {
        DetenerAnimacionVisor();

        if (visorMundoAnimado == null || mundo == null) return;

        // Prioridad 1: Video desde StreamingAssets (compatible con WebGL / Unity Play)
        if (!string.IsNullOrWhiteSpace(mundo.nombreVideoStreamingAssets))
        {
            RenderTexture rtActivo = ObtenerRenderTextureVisor();
            LimpiarRenderTexture(rtActivo);

            VideoPlayer vp = ObtenerVideoPlayerVisor();
            vp.targetTexture = rtActivo;
            vp.source = VideoSource.Url;
            vp.clip = null;
            vp.url = Application.streamingAssetsPath.TrimEnd('/') + "/" + mundo.nombreVideoStreamingAssets.Trim().TrimStart('/');
            vp.isLooping = true;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.prepareCompleted -= AlPrepararVideoVisor;
            vp.prepareCompleted += AlPrepararVideoVisor;
            vp.Prepare();

            visorMundoAnimado.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rtActivo));
            return;
        }

        // Prioridad 2: VideoClip directo
        if (mundo.clipAnimacion != null)
        {
            RenderTexture rtActivo = ObtenerRenderTextureVisor();
            LimpiarRenderTexture(rtActivo);

            VideoPlayer vp = ObtenerVideoPlayerVisor();
            vp.targetTexture = rtActivo;
            vp.source = VideoSource.VideoClip;
            vp.url = string.Empty;
            vp.clip = mundo.clipAnimacion;
            vp.Play();

            visorMundoAnimado.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rtActivo));
            return;
        }

        if (mundo.framesAnimacion != null && mundo.framesAnimacion.Length > 0)
        {
            Sprite primerSprite = ObtenerPrimerSpriteValido(mundo.framesAnimacion);
            if (primerSprite != null)
            {
                visorMundoAnimado.style.backgroundImage = new StyleBackground(Background.FromSprite(primerSprite));

                if (mundo.framesAnimacion.Length > 1)
                {
                    corutinaAnimacionSprites = StartCoroutine(
                        AnimarSpritesVisor(mundo.framesAnimacion, mundo.fpsAnimacionSprites)
                    );
                }
                return;
            }
        }

        visorMundoAnimado.style.backgroundImage = StyleKeyword.None;
    }

    private void AlPrepararVideoVisor(VideoPlayer vp)
    {
        if (vp != null)
        {
            vp.Play();
        }
    }

    private IEnumerator AnimarSpritesVisor(Sprite[] frames, float fps)
    {
        float intervalo = 1f / Mathf.Max(1f, fps);
        int indiceFrame = 0;

        while (true)
        {
            Sprite frameActual = frames[indiceFrame];
            if (frameActual != null && visorMundoAnimado != null)
            {
                visorMundoAnimado.style.backgroundImage = new StyleBackground(Background.FromSprite(frameActual));
            }

            indiceFrame = (indiceFrame + 1) % frames.Length;
            yield return new WaitForSecondsRealtime(intervalo);
        }
    }

    private void DetenerAnimacionVisor()
    {
        if (corutinaAnimacionSprites != null)
        {
            StopCoroutine(corutinaAnimacionSprites);
            corutinaAnimacionSprites = null;
        }

        if (videoPlayerVisor != null)
        {
            videoPlayerVisor.prepareCompleted -= AlPrepararVideoVisor;
            if (videoPlayerVisor.isPlaying || videoPlayerVisor.isPrepared)
            {
                videoPlayerVisor.Stop();
            }
        }
    }

    private RenderTexture ObtenerRenderTextureVisor()
    {
        if (renderTextureVisor != null)
        {
            return renderTextureVisor;
        }

        if (renderTextureRuntime == null)
        {
            renderTextureRuntime = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32)
            {
                name = "RT_VisorMundoCompartido"
            };
            renderTextureRuntime.Create();
        }

        return renderTextureRuntime;
    }

    private VideoPlayer ObtenerVideoPlayerVisor()
    {
        if (videoPlayerVisor == null)
        {
            videoPlayerVisor = GetComponent<VideoPlayer>();
            if (videoPlayerVisor == null)
            {
                videoPlayerVisor = gameObject.AddComponent<VideoPlayer>();
            }
        }

        videoPlayerVisor.playOnAwake = false;
        videoPlayerVisor.isLooping = true;
        videoPlayerVisor.renderMode = VideoRenderMode.RenderTexture;
        videoPlayerVisor.audioOutputMode = VideoAudioOutputMode.None;
        return videoPlayerVisor;
    }

    private static void LimpiarRenderTexture(RenderTexture rt)
    {
        if (rt == null) return;
        RenderTexture previa = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = previa;
    }

    private static Sprite ObtenerPrimerSpriteValido(Sprite[] frames)
    {
        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] != null) return frames[i];
        }
        return null;
    }

    private static void AplicarColorBorde(VisualElement elemento, Color color)
    {
        if (elemento == null) return;
        elemento.style.borderTopColor = color;
        elemento.style.borderBottomColor = color;
        elemento.style.borderLeftColor = color;
        elemento.style.borderRightColor = color;
    }

    private void CargarNivelSeleccionado(int indiceNivel)
    {
        if (estaTransicionandoMundo || mundos == null || indiceMundoActual >= mundos.Length) return;

        DatosMundo mundoActual = mundos[indiceMundoActual];
        if (mundoActual == null || mundoActual.niveles == null || indiceNivel >= mundoActual.niveles.Length)
        {
            Debug.LogWarning($"[MainMenuController] No hay datos de nivel configurados para el índice {indiceNivel} en el mundo {indiceMundoActual + 1}.");
            return;
        }

        DatosNivel nivel = mundoActual.niveles[indiceNivel];
        if (nivel == null || string.IsNullOrWhiteSpace(nivel.nombreEscena))
        {
            Debug.LogWarning($"[MainMenuController] El nivel {indiceNivel + 1} del mundo '{mundoActual.nombreMundo}' no tiene asignado 'nombreEscena'.");
            return;
        }

        SceneLoaderData.escenaDestino = nivel.nombreEscena;
        string escenaCarga = string.IsNullOrWhiteSpace(escenaPantallaCarga) ? "LoadingScreen" : escenaPantallaCarga;
        SceneManager.LoadScene(escenaCarga);
    }

    private static DatosMundo[] CrearMundosPorDefecto()
    {
        return new DatosMundo[]
        {
            new DatosMundo
            {
                nombreMundo = "Mundo 1",
                colorAcento = new Color(0.357f, 0.753f, 0.745f, 1f), // #5bc0be
                niveles = new DatosNivel[]
                {
                    new DatosNivel { nombreNivel = "Nivel 1", nombreEscena = "Mundo1_Nivel1" },
                    new DatosNivel { nombreNivel = "Nivel 2", nombreEscena = "Mundo1_Nivel2" },
                    new DatosNivel { nombreNivel = "Nivel 3", nombreEscena = "Mundo1_Nivel3" }
                }
            },
            new DatosMundo
            {
                nombreMundo = "Mundo 2",
                colorAcento = new Color(0.957f, 0.635f, 0.380f, 1f), // #f4a261
                niveles = new DatosNivel[]
                {
                    new DatosNivel { nombreNivel = "Nivel 1", nombreEscena = "Mundo2_Nivel1" },
                    new DatosNivel { nombreNivel = "Nivel 2", nombreEscena = "Mundo2_Nivel2" },
                    new DatosNivel { nombreNivel = "Nivel 3", nombreEscena = "Mundo2_Nivel3" }
                }
            },
            new DatosMundo
            {
                nombreMundo = "Mundo 3",
                colorAcento = new Color(0.180f, 0.800f, 0.443f, 1f), // #2ecc71
                niveles = new DatosNivel[]
                {
                    new DatosNivel { nombreNivel = "Nivel 1", nombreEscena = "Mundo3_Nivel1" },
                    new DatosNivel { nombreNivel = "Nivel 2", nombreEscena = "Mundo3_Nivel2" },
                    new DatosNivel { nombreNivel = "Nivel 3", nombreEscena = "Mundo3_Nivel3" }
                }
            }
        };
    }

    // --- MÉTODOS DE AUDIO ---
    private void SetVolumen(string parametro, float valorSlider)
    {
        // 1. Evitamos el 0 absoluto para que no dé error matemático en el logaritmo
        float valorNormalizado = Mathf.Clamp(valorSlider / 100f, 0.0001f, 1f);

        // 2. Convertimos el valor lineal (0 a 1) a decibelios logarítmicos (-80dB a 0dB)
        float volumenDecibelios = Mathf.Log10(valorNormalizado) * 20f;

        // 3. Aplicamos al Mixer y guardamos en el disco duro (PlayerPrefs)
        if (audioMixer != null)
        {
            audioMixer.SetFloat(parametro, volumenDecibelios);
        }
        PlayerPrefs.SetFloat(parametro, valorSlider);
    }

    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
}