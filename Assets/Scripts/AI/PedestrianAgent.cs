using UnityEngine;
using UnityEngine.AI;

/// One Medina pedestrian: walks to a random spot on the street NavMesh, pauses, repeats.
[RequireComponent(typeof(NavMeshAgent))]
public class PedestrianAgent : MonoBehaviour
{
    public float wanderRadius = 40f;
    public Vector2 speedRange = new Vector2(1.1f, 1.9f);
    public Vector2 pauseRange = new Vector2(0.5f, 4f);

    NavMeshAgent agent;
    Animator anim;
    float waitUntil = -1f;
    static readonly int SpeedHash = Animator.StringToHash("Speed");

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (!agent) agent = gameObject.AddComponent<NavMeshAgent>();
        anim = GetComponentInChildren<Animator>();
        agent.speed = Random.Range(speedRange.x, speedRange.y);
        agent.radius = 0.3f;
        agent.avoidancePriority = Random.Range(30, 70);
    }

    void Update()
    {
        if (!agent || !agent.isOnNavMesh) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            if (waitUntil < 0f) waitUntil = Time.time + Random.Range(pauseRange.x, pauseRange.y);
            if (Time.time >= waitUntil)
            {
                PickDestination();
                waitUntil = -1f;
            }
        }

        if (anim) anim.SetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    void PickDestination()
    {
        Vector3 random = transform.position + Random.insideUnitSphere * wanderRadius;
        if (NavMesh.SamplePosition(random, out var hit, 15f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    public void Teleport(Vector3 position)
    {
        if (!agent) return;
        agent.Warp(position);
        waitUntil = -1f;
    }
}
