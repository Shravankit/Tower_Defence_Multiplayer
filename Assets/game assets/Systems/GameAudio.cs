using System;
using UnityEngine;

/// <summary>Every sound is a clip with the same name in Resources/Sounds. Replace a file there to change a sound.</summary>
public enum Sound
{
    Shoot,
    Hit,
    EnemyDeath,
    EnemyShoot,
    TowerHit,
    TowerBuild,
    TowerMix,
    TowerDestroyed,
    CastleHit,
    Pickup,
    Click,
    Error,
    Freeze,
    Overcharge,
    Repair,
    Meteor,
    GameStart,
    GameOver,
    WaveStart,
    Victory,
}

/// <summary>Plays the music and all sound effects. Added by the GameHud; without it all calls do nothing.</summary>
public class GameAudio : MonoBehaviour
{
    const int Voices = 20;
    const float MusicVolume = 0.25f;
    const float RepeatGap = 0.06f; // many towers shoot at once, without this it becomes one loud noise

    static GameAudio instance;

    AudioClip[] clips;
    float[] lastPlayed;
    AudioSource[] voices;
    int nextVoice;

    public static bool Muted => AudioListener.volume == 0f;

    void Awake()
    {
        instance = this;

        string[] names = Enum.GetNames(typeof(Sound));
        clips = new AudioClip[names.Length];
        lastPlayed = new float[names.Length];

        for (int i = 0; i < names.Length; i++)
        {
            clips[i] = Resources.Load<AudioClip>("Sounds/" + names[i]);
            lastPlayed[i] = -1f;
            if (clips[i] == null) Debug.LogWarning($"Sound 'Resources/Sounds/{names[i]}' is missing");
        }

        voices = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++) voices[i] = CreateSource();

        AudioSource music = CreateSource();
        music.clip = Resources.Load<AudioClip>("Sounds/Music");
        music.loop = true;
        music.priority = 0;
        music.volume = MusicVolume;
        music.Play();
    }

    AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        return source;
    }

    public static void ToggleMute()
    {
        AudioListener.volume = Muted ? 1f : 0f;
    }

    /// <summary>A sound that is always heard fully, for the UI and important events.</summary>
    public static void Play(Sound sound)
    {
        if (instance != null) instance.PlayVoice(sound, 1f, 0f);
    }

    /// <summary>A sound on the map: comes from its side of the screen and is quieter when it is out of view.</summary>
    public static void Play(Sound sound, Vector3 position)
    {
        if (instance == null) return;

        Camera view = Camera.main;
        if (view == null) return;

        Vector3 point = view.WorldToViewportPoint(position);
        float x = point.x - 0.5f;
        float outside = Mathf.Max(0f, Mathf.Abs(x) - 0.5f, Mathf.Abs(point.y - 0.5f) - 0.5f);
        float volume = 1f - outside * 1.5f;

        if (volume > 0.05f) instance.PlayVoice(sound, volume, Mathf.Clamp(x * 1.2f, -0.7f, 0.7f));
    }

    void PlayVoice(Sound sound, float volume, float pan)
    {
        int index = (int)sound;
        if (clips[index] == null || Time.unscaledTime - lastPlayed[index] < RepeatGap) return;

        lastPlayed[index] = Time.unscaledTime;

        AudioSource voice = FreeVoice();
        voice.clip = clips[index];
        voice.volume = volume * VolumeOf(sound);
        voice.panStereo = pan;
        voice.pitch = IsRepeated(sound) ? UnityEngine.Random.Range(0.9f, 1.1f) : 1f;
        voice.Play();
    }

    AudioSource FreeVoice()
    {
        for (int i = 0; i < Voices; i++)
        {
            nextVoice = (nextVoice + 1) % Voices;
            if (!voices[nextVoice].isPlaying) return voices[nextVoice];
        }

        nextVoice = (nextVoice + 1) % Voices;
        return voices[nextVoice];
    }

    static bool IsRepeated(Sound sound) => sound <= Sound.TowerHit;

    static float VolumeOf(Sound sound)
    {
        switch (sound)
        {
            case Sound.Shoot:
            case Sound.Hit:
            case Sound.EnemyShoot: return 0.35f;
            case Sound.TowerHit:
            case Sound.EnemyDeath: return 0.55f;
            default: return 0.8f;
        }
    }
}
