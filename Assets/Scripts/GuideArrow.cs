using System;
using Unity.Mathematics;
using UnityEngine;

public class GuideArrow : MonoBehaviour
{

    [SerializeField] private Transform questTarget;
    [SerializeField] private Transform player;
    private Transform camera;
    private RectTransform arrow;
    [SerializeField] private float rotationSpeed;

    private void Awake()
    {
        camera = Camera.main.transform;
        arrow = this.GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        ActivePlayerTracker.playerActive += SetActivePlayer;
    }

    private void OnDisable()
    {
        ActivePlayerTracker.playerActive -= SetActivePlayer;
    }


    private void Update()
    {
        if (questTarget == null)
            return;

        Vector3 direction = questTarget.position - player.position;
        direction.y = 0f;

        Vector3 cameraForward = camera.forward;
        cameraForward.y = 0f;

        if (direction.sqrMagnitude < 0.001f || cameraForward.sqrMagnitude < 0.001f)
            return;

        float angle = Vector3.SignedAngle(cameraForward, direction, Vector3.up);

        Quaternion targetRotation = Quaternion.Euler(0f, 0f, -angle);

        arrow.localRotation = Quaternion.Slerp(arrow.localRotation, targetRotation, Time.deltaTime * rotationSpeed);
    }


    public void SetQuestTarget(Transform target) => questTarget = target;

    private void SetActivePlayer(Transform newPlayer) => player = newPlayer;
}
