using UnityEngine;

public class HallwayPatrol : MonoBehaviour
{
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private float moveSpeed = 1.6f;
    [SerializeField] private float turnSpeed = 6f;

    private Transform currentTarget;

    private void Start()
    {
        currentTarget = pointB != null ? pointB : pointA;
    }

    private void Update()
    {
        if (pointA == null || pointB == null || currentTarget == null) return;

        Vector3 targetPos = new Vector3(currentTarget.position.x, transform.position.y, currentTarget.position.z);
        Vector3 dir = targetPos - transform.position;

        if (dir.magnitude < 0.25f)
        {
            currentTarget = (currentTarget == pointA) ? pointB : pointA;
            return;
        }

        Quaternion lookRot = Quaternion.LookRotation(dir.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, turnSpeed * Time.deltaTime);
        transform.position += transform.forward * (moveSpeed * Time.deltaTime);
    }
}