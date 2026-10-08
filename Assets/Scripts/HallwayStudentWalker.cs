using UnityEngine;

public sealed class HallwayStudentWalker : MonoBehaviour
{
    private Vector3 origin;
    private Quaternion originalRotation;
    private float phase;
    private Animator animator;

    private void Start()
    {
        origin = transform.position;
        originalRotation = transform.rotation;
        phase = Random.Range(0f, Mathf.PI * 2f);
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.name == "Walking" && parameter.type == AnimatorControllerParameterType.Bool)
                    animator.SetBool("Walking", true);
        }
    }

    private void Update()
    {
        phase += Time.deltaTime * 0.55f;
        float offset = Mathf.Sin(phase) * 1.2f;
        transform.position = origin + Vector3.forward * offset;
        float yaw = Mathf.Cos(phase) >= 0f ? 0f : 180f;
        transform.rotation = originalRotation * Quaternion.Euler(0f, yaw, 0f);
    }
}
