using UnityEngine;

public class SFXSpawner : MonoBehaviour
{
    public void SFXPlay(GameObject Prefab)
    {
        Instantiate(Prefab);
    }
}
