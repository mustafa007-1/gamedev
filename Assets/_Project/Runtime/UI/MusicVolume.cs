using UnityEngine;

/// <summary>
/// Scales a music AudioSource by the Music Volume setting. The source's own volume, read
/// when it starts, is the full-volume level.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MusicVolume : MonoBehaviour
{
    private AudioSource source;
    private float baseVolume = 1f;

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        baseVolume = source.volume;
    }

    private void OnEnable()
    {
        GameSettings.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Apply;
    }

    private void Apply()
    {
        if (source != null)
        {
            source.volume = baseVolume * GameSettings.MusicVolume;
        }
    }
}
