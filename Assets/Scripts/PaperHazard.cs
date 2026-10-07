using UnityEngine;

public sealed class PaperHazard : MonoBehaviour
{
    private Vector3 destination;
    private Transform player;
    private LateNightMailMission mission;
    private float speed = 8f;
    private float age;

    public void Initialize(Vector3 target, Transform playerTransform, LateNightMailMission owner)
    {
        destination = target; player = playerTransform; mission = owner;
    }

    private void Update()
    {
        age += Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
        transform.Rotate(120f * Time.deltaTime, 230f * Time.deltaTime, 80f * Time.deltaTime);
        if (player != null && Vector3.Distance(transform.position, player.position) < 0.55f)
        {
            if (mission != null) mission.HitByPaper();
            Destroy(gameObject);
        }
        else if (age > 2.5f || transform.position.y < -1f) Destroy(gameObject);
    }
}
