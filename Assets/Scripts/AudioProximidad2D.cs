using UnityEngine;
using UnityEngine.Audio;

[RequireComponent(typeof(AudioSource))]
public class AudioProximidad2D : MonoBehaviour
{
    [Header("Audio 3D por Proximidad")]
    public AudioClip clipAmbiente;
    public AudioMixerGroup grupoEfectos;
    public float distanciaMin = 1.5f;
    public float distanciaMax = 6f;
    [Range(0f, 1f)]
    public float volumenBase = 0.7f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) return;

        audioSource.loop = true;
        audioSource.playOnAwake = true;
        audioSource.spatialBlend = 1f;
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = Mathf.Max(0.01f, distanciaMin);
        audioSource.maxDistance = Mathf.Max(audioSource.minDistance + 0.01f, distanciaMax);
        audioSource.volume = volumenBase;
        audioSource.dopplerLevel = 0f;

        if (grupoEfectos != null)
        {
            audioSource.outputAudioMixerGroup = grupoEfectos;
        }

        if (clipAmbiente != null)
        {
            audioSource.clip = clipAmbiente;
            if (!audioSource.isPlaying)
            {
                audioSource.Play();
            }
        }
    }
}
