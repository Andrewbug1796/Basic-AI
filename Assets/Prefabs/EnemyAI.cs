using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody))]
public class EnemyAI : MonoBehaviour
{
    public enum EnemyState
    {
        Wander,
        Pursue,
        Attack,
        Recovery
    }

    [Header("References")]
    public Transform player;

    private NavMeshAgent agent;
    private Rigidbody rb;

    [Header("Wander Settings")]
    public float wanderRange = 8f;
    public Vector3 startingLocation;
    private Vector3 wanderTarget;

    [Header("Detection")]
    public float playerSightRange = 10f;
    public float playerAttackRange = 2f;

    [Header("Attack")]
    public float lungeForce = 10f;
    public float attackDuration = 0.4f;

    [Header("Recovery")]
    public float recoveryTime = 1f;

    [Header("State Info")]
    public float currentStateElapsed = 0f;
    public EnemyState currentState;

    private bool hasLunged = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();

        startingLocation = transform.position;

        rb.freezeRotation = true;

        StartCoroutine(StartAI());
    }

    IEnumerator StartAI()
    {
        yield return null;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("Enemy is not on the NavMesh. Move Jeff onto the blue NavMesh area.");
            enabled = false;
            yield break;
        }

        ChangeState(EnemyState.Wander);
    }

    void Update()
    {
        currentStateElapsed += Time.deltaTime;

        switch (currentState)
        {
            case EnemyState.Wander:
                UpdateWander();
                break;

            case EnemyState.Pursue:
                UpdatePursue();
                break;

            case EnemyState.Attack:
                UpdateAttack();
                break;

            case EnemyState.Recovery:
                UpdateRecovery();
                break;
        }
    }

    void ChangeState(EnemyState newState)
    {
        ExitState(currentState);

        currentState = newState;
        currentStateElapsed = 0f;

        EnterState(newState);
    }

    void EnterState(EnemyState state)
    {
        switch (state)
        {
            case EnemyState.Wander:
                EnableAgent();
                PickNewWanderPoint();
                break;

            case EnemyState.Pursue:
                EnableAgent();
                break;

            case EnemyState.Attack:
                DisableAgent();
                hasLunged = false;
                break;

            case EnemyState.Recovery:
                DisableAgent();
                rb.linearVelocity = Vector3.zero;
                break;
        }
    }

    void ExitState(EnemyState state)
    {
        if (state == EnemyState.Attack)
        {
            rb.linearVelocity = Vector3.zero;
        }
    }

    void UpdateWander()
    {
        if (player == null)
            return;

        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= playerSightRange)
        {
            ChangeState(EnemyState.Pursue);
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f)
        {
            PickNewWanderPoint();
        }
    }

    void UpdatePursue()
    {
        if (player == null)
            return;

        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer > playerSightRange)
        {
            ChangeState(EnemyState.Wander);
            return;
        }

        if (distanceToPlayer <= playerAttackRange)
        {
            ChangeState(EnemyState.Attack);
            return;
        }

        agent.SetDestination(player.position);
    }

    void UpdateAttack()
    {
        if (player == null)
            return;

        Vector3 lookPos = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.LookAt(lookPos);

        if (!hasLunged)
        {
            Vector3 direction = (player.position - transform.position).normalized;
            direction.y = 0f;

            rb.linearVelocity = Vector3.zero;
            rb.AddForce(direction * lungeForce, ForceMode.Impulse);

            hasLunged = true;
        }

        if (currentStateElapsed >= attackDuration)
        {
            ChangeState(EnemyState.Recovery);
        }
    }

    void UpdateRecovery()
    {
        if (currentStateElapsed >= recoveryTime)
        {
            ChangeState(EnemyState.Pursue);
        }
    }

    void PickNewWanderPoint()
    {
        if (!agent.enabled || !agent.isOnNavMesh)
            return;

        Vector3 randomOffset = new Vector3(
            Random.Range(-wanderRange, wanderRange),
            0f,
            Random.Range(-wanderRange, wanderRange)
        );

        Vector3 candidatePoint = startingLocation + randomOffset;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(candidatePoint, out hit, 3f, NavMesh.AllAreas))
        {
            wanderTarget = hit.position;
            agent.SetDestination(wanderTarget);
        }
    }

    void EnableAgent()
    {
        if (!agent.enabled)
            agent.enabled = true;

        if (!agent.isOnNavMesh)
        {
            Debug.LogError("Enemy tried to use NavMeshAgent, but it is not on the NavMesh.");
            return;
        }

        agent.isStopped = false;
    }

    void DisableAgent()
    {
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        agent.enabled = false;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (currentState == EnemyState.Attack && collision.gameObject.CompareTag("Player"))
        {
            Debug.Log("Player was hit!");
            ChangeState(EnemyState.Recovery);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, playerSightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, playerAttackRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(Application.isPlaying ? startingLocation : transform.position, wanderRange);
    }
}