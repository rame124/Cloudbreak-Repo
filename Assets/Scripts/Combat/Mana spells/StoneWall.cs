using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class StoneWall : MonoBehaviour
{
    [Header("Wall References")]
    [SerializeField] private Transform wallModel;

    [Header("Wall Settings")]
    [SerializeField] private float riseTime = 0.5f;
    [SerializeField] private float duration = 15f;
    [SerializeField] private float sinkTime = 0.5f;

    [Header("VFX")]
    [SerializeField] private GameObject riseVFX;
    [SerializeField] private GameObject activeVFX;
    [SerializeField] private GameObject sinkVFX;

    private BoxCollider wallCollider;
    private Vector3 raisedPosition;
    private Vector3 loweredPosition;
    private LayerMask obstructionLayers;
    private GameObject activeEffect;
    private bool initialized;

    private void Awake()
    {
        wallCollider = GetComponent<BoxCollider>();
        wallCollider.isTrigger = false;
        wallCollider.enabled = false;
    }

    // Check the final collision volume before raising the wall.
    public bool CanPlace(Vector3 position, Quaternion rotation, LayerMask layers)
    {
        BoxCollider box = GetComponent<BoxCollider>();
        Vector3 center = position + rotation * box.center;
        return !Physics.CheckBox(center, box.size * 0.5f, rotation,
            layers, QueryTriggerInteraction.Ignore);
    }

    public void Initialize(LayerMask layers)
    {
        if (initialized) return;
        if (wallModel == null)
        {
            Debug.LogWarning("Stone wall model is missing.");
            Destroy(gameObject);
            return;
        }
        initialized = true;
        obstructionLayers = layers;
        raisedPosition = wallModel.localPosition;
        loweredPosition = raisedPosition - Vector3.up * wallCollider.size.y;
        wallModel.localPosition = loweredPosition;
        StartCoroutine(WallRoutine());
    }

    private IEnumerator WallRoutine()
    {
        PlayVFX(riseVFX);
        yield return MoveWall(loweredPosition, raisedPosition, riseTime);

        // Avoid trapping characters that entered during the rise.
        if (!CanPlace(transform.position, transform.rotation, obstructionLayers))
        {
            yield return SinkWall();
            yield break;
        }

        wallCollider.enabled = true;
        if (activeVFX != null)
            activeEffect = Instantiate(activeVFX, transform.position,
                transform.rotation, transform);

        yield return new WaitForSeconds(duration);
        yield return SinkWall();
    }

    private IEnumerator SinkWall()
    {
        wallCollider.enabled = false;
        if (activeEffect != null) Destroy(activeEffect);
        PlayVFX(sinkVFX);
        yield return MoveWall(wallModel.localPosition, loweredPosition, sinkTime);
        Destroy(gameObject);
    }

    private IEnumerator MoveWall(Vector3 start, Vector3 end, float moveTime)
    {
        float elapsedTime = 0f;
        while (elapsedTime < moveTime)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / moveTime);
            progress = Mathf.SmoothStep(0f, 1f, progress);
            wallModel.localPosition = Vector3.Lerp(start, end, progress);
            yield return null;
        }
        wallModel.localPosition = end;
    }

    // Optional effects can be assigned by the VFX artist.
    private void PlayVFX(GameObject effectPrefab)
    {
        if (effectPrefab == null) return;
        GameObject effect = Instantiate(effectPrefab, transform.position,
            transform.rotation);
        Destroy(effect, 5f);
    }
}
