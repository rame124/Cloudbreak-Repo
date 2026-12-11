using UnityEngine;

public class AreaTrigger : MonoBehaviour
{
    [SerializeField] private int songIndex;
    [SerializeField] private bool shouldLoop;

    public void PlayMusic()
    {
        BGMusicManager.Instance.PlayTrack(songIndex, shouldLoop);
    }
}