using System;
using UnityEngine;

public class ShowColliders : MonoBehaviour
{
    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (UnityEditor.Selection.activeTransform == null ||
            !UnityEditor.Selection.activeTransform.IsChildOf(transform))
            return;

        Gizmos.color = Color.green;

        foreach (Collider coll in GetComponentsInChildren<Collider>())
        {

            if (!coll.enabled) continue;

            Gizmos.matrix = coll.transform.localToWorldMatrix;

            if (coll is BoxCollider box)
            {
                Gizmos.DrawWireCube(box.center, box.size);

            }
            else if (coll is SphereCollider sphere)
            {
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
            }
            else if (coll is CapsuleCollider capsule)
            {
                Vector3 size = new Vector3(capsule.radius * 2, capsule.height, capsule.radius * 2);
                Gizmos.DrawWireCube(capsule.center, size);
            }
        }
    }
    #endif
}
