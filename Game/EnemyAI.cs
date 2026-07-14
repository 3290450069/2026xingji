using System.Collections.Generic;
using Common;
using UnityEngine;

public class EnemyAI : MonoBehaviour
{
    [Header("巡逻设置")]
    public List<Transform> waypoints;
    public float patrolSpeed = 1f;
    public float waitAtWaypointTime = 1f;

    [Header("追击设置")]
    public float chaseSpeed = 2f;
    public float chaseRange = 10f;
    public float attackRange = 1f;
    public float loseChaseRange = 12f;

    [Header("攻击设置")]
    public float attackCooldown = 1.5f;
    public float damage = 5f;
    private float lastAttackTime;
    private bool isAttacking = false;  // 防止攻击动画期间重复攻击和旋转
    private bool isChasing = false;

    [Header("地面检测")]
    public float groundCheckDistance = 2f;
    public LayerMask groundLayer = ~0;

    [Header("无外部 waypoints 时，在出生点附近巡逻")]
    public float localPatrolRadius = 5f;
    public int localPatrolPointCount = 4;
    private Vector3 spawnOrigin;
    private Vector3[] localPatrolPoints;
    private int localPatrolIndex = 0;

    [HideInInspector] public string syncEnemyName; // 同步用，如 "1" "2" "3"
    private bool deathVisualApplied = false;
    private Animator anim;
    private CharacterController controller;
    private Transform targetPlayer;

    public int enemyId;
    public float currentHp = 100f;
    public float maxHp = 100f;
    public bool isDead = false;

    public EnemyType enemyType; // 敌人类型（普通/精英）

    private int currentWaypointIndex = 0;
    private float waitTimer = 0f;
    private bool isWaiting = false;
    private Vector3 targetPosition;
    private bool hasValidWaypoint = false;
    private bool isHostControlled = false;
    private bool useSyncVisual = false;      // 客户端纯表现模式
    private int hostSyncAnimState = 0;       // 主机采集的动画状态
    private int lastAppliedAnimState = -1;   // 客户端上次应用的动画状态

    private Vector3 syncTargetPos;
    private float syncTargetRotY;
    private float syncMoveSpeed;
    void Start()
    {
        anim = GetComponent<Animator>();
        controller = GetComponent<CharacterController>();

        bool isHost = PhotonManager.Instance != null && PhotonManager.Instance.IsHost;
        isHostControlled = isHost && !isDead;
        useSyncVisual = PhotonManager.Instance != null && !PhotonManager.Instance.IsHost;

        // 客户端：只接收同步，不跑 AI，关掉 CharacterController
        if (useSyncVisual)
        {
            if (controller != null) controller.enabled = false;
            syncTargetPos = transform.position;
            syncTargetRotY = transform.eulerAngles.y;
            EnemyHitUtility.EnsureHitColliders(gameObject);
        }

        if (isHostControlled)
            InitWaypoints();

        SnapToGround();
    }

    void Update()
    {
        if (isDead) return;

        // 客户端：只做位置/旋转插值，不跑 AI，不 SnapToGround
        if (useSyncVisual)
        {
            ApplySyncedTransform();
            return;
        }

        if (isHostControlled)
        {
            FindClosestPlayer();

            if (isAttacking && Time.time - lastAttackTime >= attackCooldown)
                isAttacking = false;

            if (targetPlayer != null)
            {
                float dist = Vector3.Distance(transform.position, targetPlayer.position);

                // 攻击
                if (dist <= attackRange && !isAttacking)
                {
                    isChasing = true;
                    AttackTarget();
                    UpdateHostAnimState();
                    SnapToGround();
                    return;
                }

                // 追击（玩家靠近）
                if (dist <= chaseRange && !isAttacking)
                {
                    isChasing = true;
                    ChasePlayer();
                    UpdateHostAnimState();
                    SnapToGround();
                    return;
                }

                // 跑太远：脱战，回巡逻
                if (isChasing && dist > loseChaseRange)
                {
                    isChasing = false;
                    ResumePatrolFromNearest();
                }
            }
            else if (isChasing)
            {
                isChasing = false;
                ResumePatrolFromNearest();
            }

            if (!isAttacking)
                Patrol();

            UpdateHostAnimState();
        }

        SnapToGround();
    }

    private void ApplySyncedTransform()
    {
        transform.position = Vector3.Lerp(transform.position, syncTargetPos, Time.deltaTime * 20f);

        Quaternion targetRot = Quaternion.Euler(0, syncTargetRotY, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 20f);
    }

    private void UpdateHostAnimState()
    {
        if (isDead)
            hostSyncAnimState = 4;
        else if (isAttacking)
            hostSyncAnimState = 2;
        else if (anim != null && anim.GetBool("IsMoving"))
            hostSyncAnimState = 1;
        else
            hostSyncAnimState = 0;
    }

    void FindClosestPlayer()
    {
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        float minDist = chaseRange + 1f;
        targetPlayer = null;

        foreach (GameObject p in players)
        {
            PlayerManager2 pm = p.GetComponent<PlayerManager2>();
            if (pm == null || pm.currentHp <= 0) continue;

            float dist = Vector3.Distance(transform.position, p.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                targetPlayer = p.transform;
            }
        }
    }

    void AttackTarget()
    {
        if (targetPlayer == null) return;
        if (Time.time - lastAttackTime < attackCooldown) return;

        FaceTarget(targetPlayer.position);
        isAttacking = true;
        lastAttackTime = Time.time;

        // 主机触发攻击动画（靠同步下发给客户端）
        if (anim != null) anim.SetTrigger("Attack");

        // 向玩家发送伤害
        PlayerManager2 targetPm = targetPlayer.GetComponent<PlayerManager2>();
        if (targetPm != null && !string.IsNullOrEmpty(targetPm.username))
        {
            Dictionary<byte, object> data = new Dictionary<byte, object>();
            data.Add((byte)ParameterCode.Username, targetPm.username);
            data.Add((byte)ParameterCode.Damage, damage);
            data.Add((byte)ParameterCode.Attacker, "Enemy");
            PhotonManager.Instance.Peer.OpCustom((byte)OperationCode.EnemyAttackPlayer, data, true);
            // 主机本地直接伤害（单机/主机玩家立即生效）
            if (PhotonManager.Instance.IsHost && targetPm != null)
            {
                targetPm.TakeDamage(damage, "Enemy");
            }
        }

        if (controller != null) controller.SimpleMove(Vector3.zero);
        if (anim != null)
        {
            anim.SetBool("IsMoving", false);
            anim.SetFloat("Speed", 0f);
        }
    }

    void ChasePlayer()
    {
        if (targetPlayer == null) return;
        Vector3 direction = (targetPlayer.position - transform.position).normalized;
        direction.y = 0;
        if (direction != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * Time.deltaTime);
        }
        Vector3 move = direction * chaseSpeed * Time.deltaTime;
        if (controller != null)
            controller.Move(move);
        else
            transform.Translate(move, Space.World);

        if (anim != null)
        {
            anim.SetBool("IsMoving", true);
            anim.SetFloat("Speed", chaseSpeed);
        }
    }

    void Patrol()
    {
        if (!hasValidWaypoint) return;
        if (isWaiting)
        {
            waitTimer += Time.deltaTime;
            if (waitTimer >= waitAtWaypointTime)
            {
                isWaiting = false;
                MoveToNextWaypoint();
            }
            if (anim != null)
            {
                anim.SetBool("IsMoving", false);
                anim.SetFloat("Speed", 0f);
            }
        }
        else
        {
            Vector3 dir = (targetPosition - transform.position).normalized;
            dir.y = 0;
            if (dir != Vector3.zero)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * Time.deltaTime);
            }
            Vector3 move = dir * patrolSpeed * Time.deltaTime;
            if (controller != null)
                controller.Move(move);
            else
                transform.Translate(move, Space.World);

            if (Vector3.Distance(transform.position, targetPosition) < 0.2f)
            {
                isWaiting = true;
                waitTimer = 0f;
                if (anim != null)
                {
                    anim.SetBool("IsMoving", false);
                    anim.SetFloat("Speed", 0f);
                }
            }
            else
            {
                if (anim != null)
                {
                    anim.SetBool("IsMoving", true);
                    anim.SetFloat("Speed", patrolSpeed);
                }
            }
        }
    }
    void InitWaypoints()
    {
        if (localPatrolPoints != null && localPatrolPoints.Length > 0)
        {
            hasValidWaypoint = true;
            localPatrolIndex = 0;
            targetPosition = localPatrolPoints[0];
            targetPosition.y = transform.position.y;
            return;
        }

        if (waypoints == null || waypoints.Count == 0)
        {
            hasValidWaypoint = false;
            return;
        }

        hasValidWaypoint = true;
        currentWaypointIndex = 0;
        targetPosition = waypoints[0].position;
        targetPosition.y = transform.position.y;
    }
    void MoveToNextWaypoint()
    {
        if (localPatrolPoints != null && localPatrolPoints.Length > 0)
        {
            localPatrolIndex = (localPatrolIndex + 1) % localPatrolPoints.Length;
            targetPosition = localPatrolPoints[localPatrolIndex];
            targetPosition.y = transform.position.y;
            return;
        }

        if (waypoints == null || waypoints.Count == 0) return;
        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Count;
        targetPosition = waypoints[currentWaypointIndex].position;
        targetPosition.y = transform.position.y;
    }
    void ResumePatrolFromNearest()
    {
        if (localPatrolPoints != null && localPatrolPoints.Length > 0)
        {
            float min = float.MaxValue;
            int nearest = 0;
            for (int i = 0; i < localPatrolPoints.Length; i++)
            {
                float d = Vector3.Distance(transform.position, localPatrolPoints[i]);
                if (d < min)
                {
                    min = d;
                    nearest = i;
                }
            }
            localPatrolIndex = nearest;
            targetPosition = localPatrolPoints[nearest];
            targetPosition.y = transform.position.y;
            hasValidWaypoint = true;
            isWaiting = false;
            return;
        }

        if (waypoints == null || waypoints.Count == 0)
            return;

        float minDist = float.MaxValue;
        int nearestIdx = 0;
        for (int i = 0; i < waypoints.Count; i++)
        {
            if (waypoints[i] == null) continue;
            float d = Vector3.Distance(transform.position, waypoints[i].position);
            if (d < minDist)
            {
                minDist = d;
                nearestIdx = i;
            }
        }

        currentWaypointIndex = nearestIdx;
        targetPosition = waypoints[nearestIdx].position;
        targetPosition.y = transform.position.y;
        hasValidWaypoint = true;
        isWaiting = false;
    }
    void FaceTarget(Vector3 pos)
    {
        Vector3 dir = (pos - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    void SnapToGround()
    {
        RaycastHit hit;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out hit, groundCheckDistance, groundLayer))
        {
            Vector3 pos = transform.position;
            pos.y = hit.point.y + 0.05f;
            transform.position = pos;
        }
    }

    // 敌人受伤害（主机调用，血量变化+受伤动画）
    public void TakeDamage(float dmg, string attacker)
    {
        if (isDead) return;
        currentHp -= dmg;
        Debug.Log($"【敌人{enemyId}】受击，剩余血量：{currentHp}");

        if (currentHp <= 0)
        {
            currentHp = 0;
            Die();
        }
        else
        {
            // 主机触发受伤动画，同步后客户端也会播放
            if (anim != null)
                anim.SetTrigger("Hit");
            hostSyncAnimState = 3;
        }
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;
        ApplyDeathVisual();
        StartCoroutine(HostDeathSyncRoutine());
    }

    private void ApplyDeathVisual()
    {
        if (deathVisualApplied) return;
        deathVisualApplied = true;

        if (anim != null)
            anim.SetTrigger("Die");

        if (controller != null)
            controller.enabled = false;

        Collider col = GetComponent<Collider>();
        if (col != null)
            col.enabled = false;
    }

    private System.Collections.IEnumerator HostDeathSyncRoutine()
    {
        // 连续同步几次 isDead=true，确保所有客户端收到
        if (isHostControlled && EnemyManager.Instance != null)
        {
            for (int i = 0; i < 5; i++)
            {
                EnemyManager.Instance.ForceSyncEnemies();
                yield return new WaitForSeconds(0.15f);
            }
            EnemyManager.Instance.OnEnemyDeath(enemyId);
        }

        Destroy(gameObject, 2f);
    }

    public void UpdateFromSync(float hp, bool isDead, Vector3 pos, float rotY, int animState, float moveSpeed)
    {
        bool wasDead = this.isDead;

        syncTargetPos = pos;
        syncTargetRotY = rotY;
        syncMoveSpeed = moveSpeed;

        // 首次同步时立刻贴近，避免出生瞬移太远
        if (Vector3.Distance(transform.position, pos) > 5f)
            transform.position = pos;

        currentHp = hp;
        this.isDead = isDead;

        if (anim != null)
        {
            // 只在动画状态变化时触发 Attack/Hit/Die，避免每 0.2 秒抽搐
            if (animState != lastAppliedAnimState)
            {
                ApplySyncedAnimState(animState, moveSpeed);
                lastAppliedAnimState = animState;
            }
            else if (animState == 1)
            {
                // 移动中持续更新 Speed
                anim.SetBool("IsMoving", true);
                anim.SetFloat("Speed", moveSpeed > 0.01f ? moveSpeed : patrolSpeed);
            }
        }

        if (isDead && !wasDead)
        {
            ApplyDeathVisual();
            Destroy(gameObject, 3f);
        }
    }

    private void ApplySyncedAnimState(int animState, float moveSpeed)
    {
        switch (animState)
        {
            case 1: // 移动
                anim.SetBool("IsMoving", true);
                anim.SetFloat("Speed", moveSpeed > 0.01f ? moveSpeed : patrolSpeed);
                break;
            case 2: // 攻击
                anim.SetTrigger("Attack");
                anim.SetBool("IsMoving", false);
                anim.SetFloat("Speed", 0f);
                break;
            case 3: // 受伤
                anim.SetTrigger("Hit");
                break;
            case 4: // 死亡
                anim.SetTrigger("Die");
                anim.SetBool("IsMoving", false);
                anim.SetFloat("Speed", 0f);
                break;
            default: // 待机
                anim.SetBool("IsMoving", false);
                anim.SetFloat("Speed", 0f);
                break;
        }
    }
    public float GetSyncMoveSpeed()
    {
        if (anim == null) return 0f;
        return anim.GetFloat("Speed");
    }
    // 获取动画状态码（主机采集，同步给客户端）
    public int GetAnimStateCode()
    {
        if (isDead) return 4;
        return hostSyncAnimState;
    }

    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Count < 2) return;
        Gizmos.color = Color.yellow;
        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            if (waypoints[i] != null && waypoints[i + 1] != null)
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }
        if (waypoints.Count > 1 && waypoints[0] != null && waypoints[waypoints.Count - 1] != null)
            Gizmos.DrawLine(waypoints[waypoints.Count - 1].position, waypoints[0].position);
    }
    /// <summary>在指定出生点周围建立专属巡逻点（每只怪独立）</summary>
    public void SetupLocalPatrol(Vector3 origin, float radius, int pointCount)
    {
        spawnOrigin = origin;
        localPatrolRadius = radius;
        localPatrolPointCount = Mathf.Max(3, pointCount);
        localPatrolPoints = new Vector3[localPatrolPointCount];
        for (int i = 0; i < localPatrolPointCount; i++)
        {
            float angle = (360f / localPatrolPointCount) * i * Mathf.Deg2Rad;
            localPatrolPoints[i] = origin + new Vector3(
                Mathf.Cos(angle) * radius,
                origin.y,
                Mathf.Sin(angle) * radius
            );
        }
        waypoints = null; // 不用共享路点
        hasValidWaypoint = true;
        localPatrolIndex = 0;
        currentWaypointIndex = 0;
        targetPosition = localPatrolPoints[0];
        isWaiting = false;
    }
}