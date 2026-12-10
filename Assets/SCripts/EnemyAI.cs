using System.Xml.Serialization;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public NavMeshAgent agent;
    public Transform player;
    public Transform[] checkpoints;
    public LayerMask whatIsPlayer;
    public LayerMask whatIsWalls; //obstacles include walls and doors, anything that can block the spirits/enemy's sight

    private int currentCheckpoint = 0;
    public float sightRange;
    //public float attackRange;
    public float reachDistance = 0.5f; //checking distance to checkpoints
    public float waitTime = 7f;
    private float waitTimer = 0f;
    private bool isWaiting = false;
    public bool playerInSightRange;
    public bool canSeePlayer;
    //public bool playerInAttackRange;
    

    void Awake()
    {
        player = GameObject.Find("Player").transform;
        agent = GetComponent<NavMeshAgent>();
    }
      void Start()
    {
        if(checkpoints.Length > 0)
        {
            agent.SetDestination(checkpoints[currentCheckpoint].position);
        }
    }

    void Update()
    {
        //enemy checks if player at a close distance, chases player if it is
        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, whatIsPlayer);

        if(!isWaiting && !agent.pathPending && agent.remainingDistance <= reachDistance)
        {
            isWaiting = true;
            waitTimer = 0f;
        }

        if (isWaiting)
        {
            waitTimer += Time.deltaTime;
            if(waitTimer >= waitTime)
            {
                isWaiting = false;
                GoToCheckPoint();
            }
        }
        canSeePlayer = CanSeePlayer();
        if(canSeePlayer && playerInSightRange) ChasePlayer();
        //if(!canSeePlayer && !playerInSightRange) Patrol();
        //if(canSeePlayer && playerInAttackRange) Attack();
    }

    //checks if there obtables that block the enemy view to the player
    public bool CanSeePlayer()
    {
        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        if(distanceToPlayer <= sightRange)
        {
            Vector3 eyePosition = transform.position + Vector3.up * 1.5f;
            Vector3 targetPosition = player.position + Vector3.up * 1.0f;
            Vector3 directionToPlayer = (targetPosition - eyePosition). normalized;

            if(!Physics. Raycast(eyePosition, directionToPlayer, distanceToPlayer, whatIsWalls)){
                return true;
            }  
        }
        return false;
    }
 
    private void ChasePlayer()
    {
        agent.SetDestination(player.position);
    }
    public void GoToCheckPoint()
    {
        //when the last checkpoint is visited then the enemy returns at its starting point, first room/checkpoint
        currentCheckpoint = (currentCheckpoint + 1) % checkpoints.Length;
        agent.SetDestination(checkpoints[currentCheckpoint].position);
    }
   // private void Attack(){}

}
