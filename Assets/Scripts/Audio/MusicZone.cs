using UnityEngine;

public class MusicZone : MonoBehaviour
{
    public MusicManager.EnvironmentType environmentType;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            MusicManager.Instance.ChangeMusic(environmentType);
        }
    }
}