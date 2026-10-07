using UnityEngine;

public sealed class PaperHazard : MonoBehaviour
{
    private Vector3 destination;
    private Transform player;
    private LateNightMailMission mission;
    private float age;
    private Vector3 origin;
    private Vector3 lateral;
    private float arcHeight;
    private float duration;

    public void Initialize(Vector3 target, Transform playerTransform, LateNightMailMission owner)
    {
        destination = target; player = playerTransform; mission = owner;
        origin=transform.position; lateral=Vector3.zero; arcHeight=1.1f; duration=1.15f;
    }

    public void Initialize(Vector3 target, Transform playerTransform, LateNightMailMission owner, float travelSpeed, Vector3 spread, float arc)
    {
        destination=target; player=playerTransform; mission=owner; origin=transform.position;
        lateral=spread; arcHeight=arc; duration=Vector3.Distance(origin,target)/Mathf.Max(1f,travelSpeed);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t=Mathf.Clamp01(age/Mathf.Max(.1f,duration));
        transform.position=Vector3.Lerp(origin,destination,t)+lateral*(t*(1f-t))+Vector3.up*(Mathf.Sin(t*Mathf.PI)*arcHeight);
        transform.rotation=Quaternion.LookRotation((destination-origin).normalized,Vector3.up)*Quaternion.Euler(Mathf.Sin(age*9f)*28f,0,Mathf.Sin(age*13f)*38f);
        if (player != null && Vector3.Distance(transform.position, player.position) < 0.55f)
        {
            if (mission != null) mission.HitByPaper();
            Destroy(gameObject);
        }
        else if (age > 2.5f || transform.position.y < -1f) Destroy(gameObject);
    }
}
