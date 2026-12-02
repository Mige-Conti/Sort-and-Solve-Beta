using UnityEngine;
using UnityEngine.Audio;

public class SFXManager : MonoBehaviour
{
    private const int CantidadFuentesPool = 4;

    [Header("Configuración de Audio")]
    public AudioMixerGroup grupoEfectos;

    private static SFXManager instancia;

    private AudioSource[] poolFuentes;
    private int indicePool = 0;
    private bool esRespaldoAutomatico = false;

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            if (instancia.esRespaldoAutomatico && !esRespaldoAutomatico)
            {
                Destroy(instancia.gameObject);
                instancia = this;
            }
            else
            {
                return;
            }
        }
        else
        {
            instancia = this;
        }

        InicializarPoolFuentes();
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            instancia = null;
        }
    }

    public static void Reproducir(AudioClip clip, float volumen = 1f, float variacionPitch = 0.05f)
    {
        if (clip == null) return;

        SFXManager manager = ObtenerOCrearInstancia();
        if (manager == null) return;

        manager.ReproducirInterno(clip, volumen, variacionPitch);
    }

    private static SFXManager ObtenerOCrearInstancia()
    {
        if (instancia != null) return instancia;

        instancia = FindFirstObjectByType<SFXManager>();
        if (instancia != null)
        {
            instancia.InicializarPoolFuentes();
            return instancia;
        }

        GameObject respaldo = new GameObject("SFXManager_Respaldo");
        SFXManager manager = respaldo.AddComponent<SFXManager>();
        manager.esRespaldoAutomatico = true;
        manager.IntentarHeredarGrupoEfectos();
        manager.InicializarPoolFuentes();
        instancia = manager;
        return instancia;
    }

    private void IntentarHeredarGrupoEfectos()
    {
        if (grupoEfectos != null) return;

        GameManager gm = FindFirstObjectByType<GameManager>();
        if (gm != null && gm.sfxSource != null && gm.sfxSource.outputAudioMixerGroup != null)
        {
            grupoEfectos = gm.sfxSource.outputAudioMixerGroup;
            return;
        }

        MainMenuController menu = FindFirstObjectByType<MainMenuController>();
        if (menu != null && menu.sfxSource != null && menu.sfxSource.outputAudioMixerGroup != null)
        {
            grupoEfectos = menu.sfxSource.outputAudioMixerGroup;
        }
    }

    private void InicializarPoolFuentes()
    {
        if (poolFuentes != null && poolFuentes.Length > 0)
        {
            ActualizarGrupoEnFuentes();
            return;
        }

        poolFuentes = new AudioSource[CantidadFuentesPool];
        for (int i = 0; i < CantidadFuentesPool; i++)
        {
            AudioSource fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.loop = false;
            fuente.spatialBlend = 0f; // 2D
            fuente.outputAudioMixerGroup = grupoEfectos;
            poolFuentes[i] = fuente;
        }
    }

    private void ActualizarGrupoEnFuentes()
    {
        if (poolFuentes == null) return;

        for (int i = 0; i < poolFuentes.Length; i++)
        {
            if (poolFuentes[i] != null && grupoEfectos != null)
            {
                poolFuentes[i].outputAudioMixerGroup = grupoEfectos;
            }
        }
    }

    private void ReproducirInterno(AudioClip clip, float volumen, float variacionPitch)
    {
        if (poolFuentes == null || poolFuentes.Length == 0)
        {
            InicializarPoolFuentes();
        }

        AudioSource fuente = ObtenerFuenteDisponible();
        if (fuente == null) return;

        if (grupoEfectos != null && fuente.outputAudioMixerGroup != grupoEfectos)
        {
            fuente.outputAudioMixerGroup = grupoEfectos;
        }

        float delta = Mathf.Abs(variacionPitch);
        fuente.pitch = delta > 0f ? Mathf.Clamp(1f + Random.Range(-delta, delta), 0.5f, 2f) : 1f;
        fuente.PlayOneShot(clip, Mathf.Clamp01(volumen));
    }

    private AudioSource ObtenerFuenteDisponible()
    {
        for (int i = 0; i < poolFuentes.Length; i++)
        {
            if (poolFuentes[i] != null && !poolFuentes[i].isPlaying)
            {
                return poolFuentes[i];
            }
        }

        AudioSource seleccionada = poolFuentes[indicePool];
        indicePool = (indicePool + 1) % poolFuentes.Length;
        return seleccionada;
    }
}
