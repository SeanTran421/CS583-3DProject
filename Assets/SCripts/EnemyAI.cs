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
    public float attackRange;
    public float reachDistance = 1.2f; //checking distance to checkpoints
    public float waitTime = 5f;
    private float waitTimer = 0f;
    private bool isWaiting = false;
    public bool playerInSightRange;
    public bool canSeePlayer;
    public bool playerInAttackRange;
    private float hauntTimer;
    private float hauntWarningSeconds = 0f;
    private bool isHaunting;
    private bool isPatrolling;
    private int checkPointsRemaining;
    private int lastPatrolledRitualCount = -1;
    private bool isEnemyActive;
    private bool _hasShownSprintHint = false;

    private PlayerState playerState;
    private RitualManager ritualManager;
    private Renderer[] enemyRenderers;
    private Collider[] enemyColliders;

    void Awake()
    {
        player = GameObject.Find("Player").transform;
        agent = GetComponent<NavMeshAgent>();
        playerState = FindAnyObjectByType<PlayerState>();
        ritualManager = FindAnyObjectByType<RitualManager>();
        enemyRenderers = GetComponentsInChildren<Renderer>(true);
        enemyColliders = GetComponentsInChildren<Collider>(true);
    }
      void Start()
    {
        if(agent != null)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    void Update()
    {
        Debug.Log($"EnemyAI: completed={ritualManager.CompletedRituals}, lastPatrolled={lastPatrolledRitualCount}, checkpoints={(checkpoints != null ? checkpoints.Length : 0)}, active={isEnemyActive}");

        //checks that necessary objects are not null
        if (ritualManager == null || playerState == null)
        {
            return;
        }

        if((ritualManager.CompletedRituals == 1 || ritualManager.CompletedRituals == 2 || ritualManager.CompletedRituals == 3) && ritualManager.CompletedRituals > lastPatrolledRitualCount)
        {
            lastPatrolledRitualCount = ritualManager.CompletedRituals;
            if(checkpoints != null && checkpoints.Length > 0)
            {
                SetEnemyVisible(true);
                currentCheckpoint = 0;
                checkPointsRemaining = checkpoints.Length;
                isPatrolling = true;
                isWaiting = false;
                waitTimer = 0f;
                GoToCheckPoint();
            }
            else{
                isPatrolling = false;
                SetEnemyVisible(false);
            }
        }

        if (!isEnemyActive)
        {
            return;
        }

        bool playerUnavailable = playerState.IsDead || playerState.IsHidden;
        if (playerUnavailable)
        {
            playerInSightRange = false;
            playerInAttackRange = false;
            Debug.Log($"Before CanSee: Sight={playerInSightRange}, Attack={playerInAttackRange}, playerNull={player == null}");
            canSeePlayer = false;
            Debug.Log($"After CanSee: CanSee={canSeePlayer}, Haunting={isHaunting}, Timer={hauntTimer:F1}");

            CancelHaunt();
            if(isPatrolling && checkpoints != null && checkpoints.Length > 0)
            {
                if(currentCheckpoint >= 0 && currentCheckpoint < checkpoints.Length && checkpoints[currentCheckpoint] != null)
                {
                    Vector3 targetPos = checkpoints[currentCheckpoint].position;
                    if(!isWaiting && Vector3.Distance(agent.destination, targetPos) > 0.1f)
                    {
                        agent.isStopped = false;
                        agent.SetDestination(targetPos);
                    }
                }
                if(!isWaiting && !agent.pathPending && agent.remainingDistance <= reachDistance)
                {
                    isWaiting = true;
                    waitTimer = 0f;
                    agent.isStopped = true;
                    agent.velocity = Vector3.zero;
                }
                if(isWaiting)
                {
                    waitTimer += Time.deltaTime;
                    if(waitTimer >= waitTime)
                    {
                        isWaiting = false;
                        waitTimer = 0f;
                    
                        if(checkPointsRemaining > 0)
                        {
                            GoToCheckPoint();
                        }
                        else
                        {
                            isPatrolling = false;
                            CancelHaunt();
                            SetEnemyVisible(false);
                        }
                    }
                }
            }
            else if(!isPatrolling)
            {
                CancelHaunt();
                SetEnemyVisible(false);
            }

            return;
            
        }

        //enemy checks player positon, is the player insightrange, can the enemy attack
        Debug.Log($"Checking range! Active={isEnemyActive}, Sight={sightRange}, Attack={attackRange}, Mask={whatIsPlayer.value}");
        playerInSightRange = Physics.CheckSphere(transform.position, sightRange, whatIsPlayer);
        playerInAttackRange = Physics.CheckSphere(transform.position, attackRange, whatIsPlayer);
        canSeePlayer = playerInSightRange && CanSeePlayer();

        if (canSeePlayer && !_hasShownSprintHint)
        {
            _hasShownSprintHint = true;
            GameEvents.RaiseTutorialPopup("Hold Shift to Sprint", 3f);
        }

        //if enemy is able to see the enemy and attack then it takes opportunity to haunt and then attack
        if (canSeePlayer && playerInAttackRange)
        {
            isWaiting = false;
            waitTimer = 0f;

            if (!isHaunting)
            {
                StartHaunt();
            }
            // removed 'return;' here so it reaches the countdown below
        }
        //if player runs then we can't attack, so we stop the warning
        else if(isHaunting && (!canSeePlayer || !playerInAttackRange))
        {
            CancelHaunt();
        }

        //if we are in the process of warning player because they are close to enemy then we continue unless player runs or time runs out and player is caught
        if (isHaunting)
        {
            hauntTimer -= Time.deltaTime;
            if(hauntTimer <= 0f){
                Debug.Log("1. EnemyAI calling Caught()");
                isHaunting = false;
                hauntTimer = 0f;
                playerState.Caught();
            }
            return;
        }
        //if enemy is able to see the player but is not close to attack then it chases the player
        if (canSeePlayer)
        {
            isWaiting = false;
            waitTimer = 0f;
            ChasePlayer();
            return;
        }
        
        if(isPatrolling && checkpoints != null && checkpoints.Length > 0){
            if(currentCheckpoint >= 0 && currentCheckpoint < checkpoints.Length && checkpoints[currentCheckpoint] != null)
            {
                Vector3 targetPos = checkpoints[currentCheckpoint].position;
                if(!isWaiting && Vector3.Distance(agent.destination, targetPos) > 0.1f)
                {
                    agent.isStopped = false;
                    agent.SetDestination(targetPos);
                }
            }
            if(!isWaiting && !agent.pathPending && agent.remainingDistance <= reachDistance)
            {
                isWaiting = true;
                waitTimer = 0f;
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
            if(isWaiting)
            {
                waitTimer += Time.deltaTime;
                if(waitTimer >= waitTime)
                {
                    isWaiting = false;
                    waitTimer = 0f;
                    
                    if(checkPointsRemaining > 0)
                    {
                        GoToCheckPoint();
                    }
                    else
                    {
                        isPatrolling = false;
                        CancelHaunt();
                        SetEnemyVisible(false);
                    }
                }
            }
        }
        else if(!isPatrolling)
        {
            CancelHaunt();
            SetEnemyVisible(false);
        }

    }

    //checks if there obtables that block the enemy view to the player
    public bool CanSeePlayer()
    {
        //if player is not hiding then check if player is in sight range and is not blocked by a wall or door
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
        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    public void GoToCheckPoint()
    {
        //when the last checkpoint is visited then the enemy returns at its starting point, first room/checkpoint
        if(checkPointsRemaining <= 0)
        {
            isPatrolling = false;
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            return;
        }
        currentCheckpoint = (currentCheckpoint + 1) % checkpoints.Length;
        checkPointsRemaining -= 1;
        agent.isStopped = false;
        agent.SetDestination(checkpoints[currentCheckpoint].position);
    }
   private void StartHaunt()
   {
        if (isHaunting)
        {
            return;
        }
        if(playerState == null || playerState.IsDead || playerState.IsHidden)
        {
            return;
        }
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        hauntTimer = hauntWarningSeconds;
        isHaunting = true;
        //GameEvents.RaiseHauntTimerStarted(hauntWarningSeconds);
    }
    private void CancelHaunt()
    {
        if (!isHaunting)
        {
            return;
        }
        isHaunting = false;
        hauntTimer = 0;
        //GameEvents.RaiseHauntTimerStopped();
    }

    //Used to make enemy disappear and appear to haunt player
    private void SetEnemyVisible(bool visible)
    {
        isEnemyActive = visible;

        if(enemyRenderers != null)
        {
            foreach( Renderer r in enemyRenderers)
            {
                r.enabled = visible;
            }
        }
        if(enemyColliders != null)
        {
            foreach( Collider c in enemyColliders)
            {
                c.enabled = visible;
            }
        }
        if (visible)
        {
            agent.enabled = true;
            if (checkpoints != null && checkpoints.Length > 0 && checkpoints[0] != null)
            {
                agent.Warp(checkpoints[0].position);
            }
            agent.isStopped = false;
        }
        else
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.enabled = false;
        }
    }

}
