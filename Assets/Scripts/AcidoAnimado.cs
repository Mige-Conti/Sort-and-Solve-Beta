using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class AcidoAnimado : MonoBehaviour
{
    private const string NombreHijoBurbujas = "BurbujasAcido";

    [Header("Efecto 1: Pulso Tóxico")]
    public Color colorBase = new Color(0.70f, 0.96f, 0.55f, 1f);
    public Color colorBrillante = new Color(0.95f, 1f, 0.78f, 1f);
    public float velocidadPulso = 2.6f;

    [Header("Efecto 2: Burbujas Procedurales")]
    public bool activarBurbujas = true;
    public Color colorBurbuja = new Color(0.55f, 1f, 0.28f, 0.92f);
    public float burbujasPorSegundoPorUnidad = 2.5f;
    public float tamanoMinBurbuja = 0.08f;
    public float tamanoMaxBurbuja = 0.18f;

    [Header("Efecto 3: Ondulación / Frames (Opcional)")]
    public Sprite[] framesAcido;
    [Min(1f)]
    public float fpsAnimacion = 6f;

    private static Texture2D texturaBurbujaCompartida;
    private static Material materialBurbujaCompartido;

    private SpriteRenderer sr;
    private float temporizadorFrame = 0f;
    private int indiceFrame = 0;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();

        if (framesAcido != null && framesAcido.Length > 0 && framesAcido[0] != null)
        {
            sr.sprite = framesAcido[0];
        }

        if (activarBurbujas)
        {
            ConfigurarSistemaBurbujas();
        }
    }

    private void Update()
    {
        if (sr == null) return;

        // Efecto 1: Pulso tóxico de tinte/brillo
        float factorPulso = (Mathf.Sin(Time.time * velocidadPulso) + 1f) * 0.5f;
        sr.color = Color.Lerp(colorBase, colorBrillante, factorPulso);

        // Efecto 3 (opcional): Animación cuadro a cuadro
        if (framesAcido != null && framesAcido.Length > 1)
        {
            temporizadorFrame += Time.deltaTime;
            float intervalo = 1f / Mathf.Max(1f, fpsAnimacion);

            if (temporizadorFrame >= intervalo)
            {
                temporizadorFrame -= intervalo;
                indiceFrame = (indiceFrame + 1) % framesAcido.Length;

                if (framesAcido[indiceFrame] != null)
                {
                    sr.sprite = framesAcido[indiceFrame];
                }
            }
        }
    }

    private void ConfigurarSistemaBurbujas()
    {
        Transform hijoExistente = transform.Find(NombreHijoBurbujas);
        GameObject objetoBurbujas;
        ParticleSystem ps;

        if (hijoExistente != null)
        {
            objetoBurbujas = hijoExistente.gameObject;
            ps = objetoBurbujas.GetComponent<ParticleSystem>();
            if (ps == null)
            {
                ps = objetoBurbujas.AddComponent<ParticleSystem>();
            }
        }
        else
        {
            objetoBurbujas = new GameObject(NombreHijoBurbujas);
            objetoBurbujas.transform.SetParent(transform, false);
            objetoBurbujas.transform.localPosition = Vector3.zero;
            objetoBurbujas.transform.localRotation = Quaternion.identity;
            objetoBurbujas.transform.localScale = Vector3.one;
            ps = objetoBurbujas.AddComponent<ParticleSystem>();
        }

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        Vector2 tamanoBloque = sr.size;
        float ancho = Mathf.Max(0.1f, tamanoBloque.x);
        float alto = Mathf.Max(0.1f, tamanoBloque.y);
        float area = Mathf.Max(0.25f, ancho * alto);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
        main.startSize = new ParticleSystem.MinMaxCurve(tamanoMinBurbuja, tamanoMaxBurbuja);
        main.startColor = colorBurbuja;
        main.maxParticles = Mathf.Clamp(Mathf.CeilToInt(area * 12f), 20, 200);

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = Mathf.Clamp(area * burbujasPorSegundoPorUnidad, 2f, 40f);

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(ancho * 0.85f, alto * 0.85f, 0.1f);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curvaTamano = new AnimationCurve(
            new Keyframe(0f, 0.2f),
            new Keyframe(0.75f, 1f),
            new Keyframe(0.92f, 1.22f),
            new Keyframe(1f, 0f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curvaTamano);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradiente = new Gradient();
        gradiente.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(colorBurbuja, 0f),
                new GradientColorKey(Color.Lerp(colorBurbuja, Color.white, 0.35f), 0.85f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(colorBurbuja.a, 0.15f),
                new GradientAlphaKey(colorBurbuja.a, 0.82f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradiente);

        ParticleSystemRenderer psRenderer = ps.GetComponent<ParticleSystemRenderer>();
        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.sortingLayerID = sr.sortingLayerID;
            psRenderer.sortingOrder = sr.sortingOrder + 1;
            psRenderer.sharedMaterial = ObtenerMaterialBurbuja();
        }

        ps.Play();
    }

    private static Material ObtenerMaterialBurbuja()
    {
        if (materialBurbujaCompartido != null)
        {
            return materialBurbujaCompartido;
        }

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        }

        materialBurbujaCompartido = new Material(shader)
        {
            name = "Mat_AcidoBurbujaProcedural",
            mainTexture = ObtenerTexturaBurbuja()
        };

        return materialBurbujaCompartido;
    }

    private static Texture2D ObtenerTexturaBurbuja()
    {
        if (texturaBurbujaCompartida != null)
        {
            return texturaBurbujaCompartida;
        }

        const int resolucion = 32;
        Texture2D tex = new Texture2D(resolucion, resolucion, TextureFormat.RGBA32, false)
        {
            name = "Tex_BurbujaCircular",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Vector2 centro = new Vector2((resolucion - 1) * 0.5f, (resolucion - 1) * 0.5f);
        float radioMax = resolucion * 0.46f;
        Vector2 focoBrillo = centro + new Vector2(-resolucion * 0.14f, resolucion * 0.14f);

        for (int y = 0; y < resolucion; y++)
        {
            for (int x = 0; x < resolucion; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), centro);
                float norm = dist / radioMax;

                if (norm >= 1f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // Borde neón definido + interior translúcido de burbuja + punto especular
                float bordeSuave = Mathf.Clamp01((1f - norm) * 6f);
                float aro = Mathf.SmoothStep(0.52f, 0.88f, norm);
                float brillo = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), focoBrillo) / (resolucion * 0.14f));

                float alpha = Mathf.Clamp01((0.32f + aro * 0.68f + brillo * 0.45f) * bordeSuave);
                float luminancia = Mathf.Clamp01(0.85f + aro * 0.15f + brillo * 0.35f);

                tex.SetPixel(x, y, new Color(luminancia, luminancia, luminancia, alpha));
            }
        }

        tex.Apply();
        texturaBurbujaCompartida = tex;
        return texturaBurbujaCompartida;
    }
}
