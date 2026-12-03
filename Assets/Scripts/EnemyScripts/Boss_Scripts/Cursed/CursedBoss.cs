using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.U2D.IK;
using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;

public class CursedBoss : BaseBoss
{
    private enum BossState
    {
        PremadeAttacks,
        PlayerTracking
    }

    private BossState currentState = BossState.PremadeAttacks;

    [Header("Movement")]
    [SerializeField]private float moveSpeed = 3f;
    [SerializeField]private float turnSpeed = 40f;
    [SerializeField] private float tooCloseRange = 15f;
    [SerializeField] private float sideTurnRange = 6f;
    [SerializeField] private float trackingTurnRange = 3f;
    [SerializeField] private float tentacleTrackingSpeed = 5f;
    [SerializeField] private float trackingReachDistance = 0.5f;
    private bool tentacleReachedPlayer;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private bool[] tentacleNearby = new bool[6];
    private bool[] tentacleAttacking = new bool[6];

    [Header("Tentacle Colliders")]
    [SerializeField] private Transform RT;
    [SerializeField] private Transform RM;
    [SerializeField] private Transform RB;
    [SerializeField] private Transform LT;
    [SerializeField] private Transform LM;
    [SerializeField] private Transform LB;
    private BoxCollider2D[] rtColliders;
    private BoxCollider2D[] rmColliders;
    private BoxCollider2D[] rbColliders;
    private BoxCollider2D[] ltColliders;
    private BoxCollider2D[] lmColliders;
    private BoxCollider2D[] lbColliders;

    [Header("IK Tentacle Targets")]
    [SerializeField] private Transform rtTarget;
    [SerializeField] private Transform rmTarget;
    [SerializeField] private Transform rbTarget;
    [SerializeField] private Transform ltTarget;
    [SerializeField] private Transform lmTarget;
    [SerializeField] private Transform lbTarget;

    [Header("Tentacle IK Solvers")]
    [SerializeField] private CCDSolver2D rtSolver;
    [SerializeField] private CCDSolver2D rmSolver;
    [SerializeField] private CCDSolver2D rbSolver;
    [SerializeField] private CCDSolver2D ltSolver;
    [SerializeField] private CCDSolver2D lmSolver;
    [SerializeField] private CCDSolver2D lbSolver;

    private CCDSolver2D[] tentacleSolvers;
    private Transform[] tentacleTargets;
    private int activeTentacleIndex = -1;

    [Header("Damage settings")]
    [SerializeField] private int tentacleDamage = 15;

    private PlayerHealth playerHealth;
    private bool[] tentacleHitPlayer = new bool[6];



    private void Awake()
    {
        playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (animator == null)
            animator = GetComponent<Animator>();

        rtColliders = RT.GetComponentsInChildren<BoxCollider2D>(true);
        rmColliders = RM.GetComponentsInChildren<BoxCollider2D>(true);
        rbColliders = RB.GetComponentsInChildren<BoxCollider2D>(true);
        ltColliders = LT.GetComponentsInChildren<BoxCollider2D>(true);
        lmColliders = LM.GetComponentsInChildren<BoxCollider2D>(true);
        lbColliders = LB.GetComponentsInChildren<BoxCollider2D>(true);

        tentacleTargets = new Transform[] { rtTarget, rmTarget, rbTarget, ltTarget, lmTarget, lbTarget };
        tentacleSolvers = new CCDSolver2D[] { rtSolver, rmSolver, rbSolver, ltSolver, lmSolver, lbSolver };

        foreach (BoxCollider2D col in rtColliders)
        {
            col.enabled = false;
        }
        foreach (BoxCollider2D col in rmColliders)
        {
            col.enabled = false;
        }
        foreach (BoxCollider2D col in rbColliders)
        {
            col.enabled = false;
        }
        foreach (BoxCollider2D col in ltColliders)
        {
            col.enabled = false;
        }
        foreach (BoxCollider2D col in lmColliders)
        {
            col.enabled = false;
        }
        foreach (BoxCollider2D col in lbColliders)
        {
            col.enabled = false;
        }

        SetPlayer(FindFirstObjectByType<PlayerMovement>().transform);
        //-----------------------------------------------------------------------------------------------------------Remove this line after testing
        TestTentacleSelection();
    }

    protected override void Update()
    {
        if (player == null) return;

        switch (currentState)
        {
            case BossState.PremadeAttacks:
                ShipMovement(sideTurnRange);
                HandlePremadeAttacks();
                break;

            case BossState.PlayerTracking:
                ShipMovement(trackingTurnRange);
                UpdateTrackedTentacle();
                break;
        }

        //-----------------------------------------------------------------------------------------------------------Remove this block after testing
        if (Keyboard.current.oKey.wasPressedThisFrame)
        {
            StartPlayerTracking();
        }
        else if (Keyboard.current.iKey.wasPressedThisFrame)
        {
            StopPlayerTracking();
        }
    }

    //-----------------------------------------------------------------------------------------------------------Remove this method after testing
    private void TestTentacleSelection()
    {
        int index = GetClosestTentacle();

        Debug.Log($"Closest tentacle index: " + GetTriggerName(index));
    }

    private void ActivateTentacleSolver(int index)
    {
        for(int i = 0; i < tentacleSolvers.Length; i++)
        {
            tentacleSolvers[i].weight = (i == index) ? 1f : 0f;
        }

        activeTentacleIndex = index;
    }

    private void ChangeState(BossState newState)
    {
        currentState = newState;
    }

    public void StartPlayerTracking()
    {
        tentacleReachedPlayer = false;

        ChangeState(BossState.PlayerTracking);

        int closestTentacle = GetClosestTentacle();

        ActivateTentacleSolver(closestTentacle);
    }

    public void StopPlayerTracking()
    {
        DeactivateTentacleSolvers();
        ChangeState(BossState.PremadeAttacks);
    }

    private int GetClosestTentacle()
    {
        int closestIndex = 0;
        float closestDistance = Mathf.Infinity;

        for(int i = 0; i< tentacleTargets.Length; i++)
        {
            float distance = Vector2.Distance(tentacleTargets[i].position, player.position);

            if(distance < closestDistance)
            {
                closestDistance = distance;
                closestIndex = i;
            }
        }
        return closestIndex;
    }
    private void UpdateTrackedTentacle()
    {
        if (activeTentacleIndex == -1 || tentacleReachedPlayer)
            return;

        Transform target = tentacleTargets[activeTentacleIndex];

        target.position = Vector3.MoveTowards(target.position, player.position, tentacleTrackingSpeed * Time.deltaTime);

        float distance = Vector2.Distance(target.position, player.position);

        if (distance <= trackingReachDistance)
        {
            tentacleReachedPlayer = true;
            Debug.Log("Tentacle reached player!");
        }
    }

    private void DeactivateTentacleSolvers()
    {
        for (int i = 0; i < tentacleSolvers.Length; i++)
        {
            tentacleSolvers[i].weight = 0f;
        }

        activeTentacleIndex = -1;
    }

    private void HandlePremadeAttacks()
    {
        for (int i = 0; i < tentacleNearby.Length; i++)
        {
            int layer = i + 1;

            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(layer);

            if (!state.IsTag("Idle"))
            {
                tentacleAttacking[i] = true;
            }

            if (tentacleAttacking[i] &&
                state.IsTag("Idle") &&
                !animator.IsInTransition(layer))
            {
                tentacleAttacking[i] = false;

                if (tentacleNearby[i])
                {
                    animator.SetTrigger(GetTriggerName(i));
                }
            }
        }
    }

    private void ShipMovement(float turnRange)
    {
        Vector3 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        float distance = Vector2.Distance(transform.position, player.position);

        // Continue moving toward the player.
        transform.position += transform.up * moveSpeed * Time.deltaTime;

        float angleToPlayer = Vector2.SignedAngle(transform.up, toPlayer);

        // Determine whether to face forward or present a side.
        float targetAngle = 0f;

        if (distance <= turnRange)
        {
            targetAngle = angleToPlayer > 0 ? 90f : -90f;
        }

        float turnDifference = angleToPlayer - targetAngle;

        float turnAmount = Mathf.Clamp(turnDifference, -turnSpeed * Time.deltaTime, turnSpeed * Time.deltaTime);

        transform.Rotate(0, 0, turnAmount);

        // Back away slightly when too close.
        if (distance < tooCloseRange)
        {
            transform.position -= transform.up * (moveSpeed * 0.4f * Time.deltaTime);
        }
    }

    private string GetTriggerName(int index)
    {
        string[] triggers = { "RT", "RM", "RB", "LT", "LM", "LB" };
        return triggers[index];
    }

    //Detect where the player's position is, relative to the boss.

    public void SetTentacleNearby(TentacleDetection.TentacleSide side, bool nearby)
    {
        if (currentState != BossState.PremadeAttacks)
            return;

        int index = (int)side;

        tentacleNearby[index] = nearby;

        if (nearby && !tentacleAttacking[index])
        {
            animator.SetTrigger(side.ToString());
            tentacleAttacking[index] = true;
        }
        else if (!nearby)
        {
            animator.ResetTrigger(side.ToString());
        }
    }

    public void OnTentacleAttackFinished(string tentacle)
    {
        if (currentState != BossState.PremadeAttacks)
            return;

        int index = System.Array.IndexOf(
            new string[] { "RT", "RM", "RB", "LT", "LM", "LB" }, tentacle);

        if (index == -1)
            return;

        tentacleAttacking[index] = false;

        // Attack again if the player is still nearby.
        if (tentacleNearby[index])
        {
            animator.SetTrigger(tentacle);
            tentacleAttacking[index] = true;
        }
    }
    public void EnableTentacleDamage(int index)
    {
        // Enable the corresponding tentacle collider.
    }

    public void DisableTentacleDamage(int index)
    {
        // Disable the corresponding tentacle collider.
    }

    public void TentacleHitPlayer(int index)
    {
        if (tentacleHitPlayer[index])
            return;

        tentacleHitPlayer[index] = true;

        playerHealth.TakeDamage(tentacleDamage);
        GameManager.Instance.ShakeCamera(0.2f, 0.2f);
    }

    //Enabling and disabling tentacle colliders for premade animations (Animation Events
    //Right-Top Tentacle
    public void RTColEnable()
    {
        foreach (BoxCollider2D col in rtColliders)
        {
            tentacleHitPlayer[0] = false;
            col.enabled = true;
        }
    }
    public void RTColDisable()
    {
        foreach (BoxCollider2D col in rtColliders)
        {
            col.enabled = false;
        }
    }

    //Right-Middle Tentacle
    public void RMColEnable()
    {
        foreach (BoxCollider2D col in rmColliders)
        {
            tentacleHitPlayer[0] = false;
            col.enabled = true;
        }
    }
    public void RMColDisable()
    {
        foreach (BoxCollider2D col in rmColliders)
        {
            col.enabled = false;
        }
    }

    //Right-Bottom Tentacle
    public void RBColEnable()
    {
        foreach (BoxCollider2D col in rbColliders)
        {
            tentacleHitPlayer[0] = false;
            col.enabled = true;
        }
    }
    public void RBColDisable()
    {
        foreach (BoxCollider2D col in rbColliders)
        {
            col.enabled = false;
        }
    }

    //Left-Top Tentacle
    public void LTColEnable()
    {
        foreach (BoxCollider2D col in ltColliders)
        {
            tentacleHitPlayer[0] = false;
            col.enabled = true;
        }
    }
    public void LTColDisable()
    {
        foreach (BoxCollider2D col in ltColliders)
        {
            col.enabled = false;
        }
    }

    //Left-Middle Tentacle
    public void LMColEnable()
    {
        foreach (BoxCollider2D col in lmColliders)
        {
            tentacleHitPlayer[0] = false;
            col.enabled = true;
        }
    }
    public void LMColDisable()
    {
        foreach (BoxCollider2D col in lmColliders)
        {
            col.enabled = false;
        }
    }

    //Left-Bottom Tentacle
    public void LBColEnable()
    {
        foreach (BoxCollider2D col in lbColliders)
        {
            tentacleHitPlayer[0] = false;
            col.enabled = true;
        }
    }
    public void LBColDisable()
    {
        foreach (BoxCollider2D col in lbColliders)
        {
            col.enabled = false;
        }
    }

}
