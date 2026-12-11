using UnityEngine;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Audio Source")]
    public AudioSource musicSource;

    [Header("Environment Tracks")]
	public AudioClip explorationMusic;
	public AudioClip ancientRuinsMusic;
	public AudioClip bustlingTownMusic;
	public AudioClip grandCityMusic;
	public AudioClip villageMusic;
	public AudioClip tavernMusic;
	public AudioClip combatMusic;
	public AudioClip bossMusic;
	public AudioClip cathedralMusic;
	public AudioClip cityWallMusic;
	public AudioClip dungeonMusic;

    private AudioClip currentClip;

    public enum EnvironmentType
	{
    	Exploration,
    	AncientRuins,
    	BustlingTown,
    	GrandCity,
    	Village,
    	Tavern,
    	Combat,
    	Boss,
    	Cathedral,
    	CityWall,
    	Dungeon
	}

    public void ChangeMusic(EnvironmentType environment)
    {
        AudioClip newClip = GetClipForEnvironment(environment);

        if (newClip == currentClip)
            return;

        currentClip = newClip;
        musicSource.clip = newClip;
        musicSource.Play();
    }

    private AudioClip GetClipForEnvironment(EnvironmentType environment)
	{
    	switch (environment)
    	{
        	case EnvironmentType.AncientRuins:
            	return ancientRuinsMusic;

        	case EnvironmentType.BustlingTown:
            	return bustlingTownMusic;

        	case EnvironmentType.GrandCity:
            	return grandCityMusic;

        	case EnvironmentType.Village:
            	return villageMusic;

        	case EnvironmentType.Tavern:
            	return tavernMusic;

        	case EnvironmentType.Combat:
            	return combatMusic;

        	case EnvironmentType.Boss:
            	return bossMusic;

        	case EnvironmentType.Cathedral:
            	return cathedralMusic;

        	case EnvironmentType.CityWall:
            	return cityWallMusic;

        	case EnvironmentType.Dungeon:
            	return dungeonMusic;

        	default:
            	return explorationMusic;
    	}
	}
}