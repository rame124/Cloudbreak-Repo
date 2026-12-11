using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

public class BGMusicManager : MonoBehaviour
{
    public static BGMusicManager Instance;

    [FormerlySerializedAs("playlist")] [Header("Playlist")]
    public AudioClip[] scenePlaylist;
    [SerializeField] private AudioClip[] randomPlaylist;
    
    [Space(10f)]
    [SerializeField] private Vector2 musicCooldownRange;
    private float songEnded;
    private bool waitForSong;
    private float waitRange;

    [SerializeField] private AudioSource pauseMenuAudioSource;
    private AudioSource baseAudioSource;
    private AudioSource audioSource;
    private int currentSong = 0;

    private float volume;
    
    private bool ispaused;

    public AudioClip pauseMusic;


    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            //DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();
        baseAudioSource = audioSource;
        //PlayTrack(currentSong, true);
    }

	private void OnEnable()
    {
        PauseMenu.OnPause += PauseMusic;
    }

    private void OnDisable()
    {
        PauseMenu.OnPause -= PauseMusic;
    }

    private void PauseMusic()
    {
        ispaused = !ispaused;

        if (ispaused)
        {
            audioSource.Pause();

            audioSource = pauseMenuAudioSource;
            PlayClip(pauseMusic, true);
        }
        else
        {
            audioSource.Stop();

            audioSource = baseAudioSource;
            audioSource.Play();

        }
    }

    public void PlayTrack(int index, bool looping)
    {

        if (currentSong == index && audioSource.isPlaying)
        {
            return;
        }

        if (index > scenePlaylist.Length - 1)
        {
            PlayRandomTrack();
            return;
        }
        
        audioSource.Stop();
        currentSong = index;
        audioSource.clip = scenePlaylist[currentSong];
        audioSource.loop = looping;
        audioSource.Play();
    }

    public void PlayRandomTrack()
    {

        if (audioSource.isPlaying)
            return;

        int pickOne = Random.Range(0, randomPlaylist.Length - 1);
        currentSong = pickOne;
        
        audioSource.loop = false;
        audioSource.clip = randomPlaylist[pickOne];
        audioSource.Play();

    }

    public AudioSource GetAudioSource()
    {
        return audioSource;
    }
    
    public void PlayClip(AudioClip clip, bool looping)
    {
        audioSource.Stop();
        audioSource.loop = looping;
        audioSource.clip = clip;
        audioSource.Play();
    }

    private void Update()
    {
        if (!audioSource.isPlaying)
        {

            if (!waitForSong)
            {

                songEnded = Time.time;

                waitRange = Random.Range(musicCooldownRange.x, musicCooldownRange.y);

                waitForSong = true;

            }

            if (Time.time >= songEnded + waitRange)
            {
                waitForSong = false;
                PlayRandomTrack();
            }

        }
    }
}