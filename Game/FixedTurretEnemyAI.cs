using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class FixedTurretEnemyAI : MonoBehaviour
{
    [Header("基础属性")]
    public int enemyId;
    public float maxHp = 100f;
    public float currentHp;
    public bool isDead = false;

    [Header("攻击设置")]
    public float attackRange = 20f;
    public float attackCooldown = 1.5f;
    public float damage = 15f;
    public Transform shootPoint;
    public GameObject bulletPrefab;
    public float bulletSpeed = 30f;

    [Header("组件引用")]
    public Animator animator;
    public Slider hpSlider;

    private float lastShootTime;
    private Transform targetPlayer;
    private bool isHost = false;
    private float lastSyncTime;
    private float syncInterval = 0.2f;
    private float syncedRotY;           // 客户端目标朝向
    private int lastSyncedAnimState = -1;
    private bool useSyncedRotation;     // 客户端是否用同步旋转
    void Start()
    { 
        if (currentHp <= 0)
        currentHp = maxHp;

        if (hpSlider != null)
        {
            hpSlider.maxValue = maxHp;
            hpSlider.value = currentHp;
        }
        StartCoroutine(DelayedInit());
        GameObject abBullet = AssetBundleBulletLoader.LoadBulletPrefab();
        if (abBullet != null)
            bulletPrefab = abBullet;
    }

    IEnumerator DelayedInit()
    {
        yield return null;

        if (PhotonManager.Instance != null)
            isHost = PhotonManager.Instance.IsHost;
        else
            isHost = false;

        // 主机和客户端都注册（客户端只接收同步，不跑 AI）
        if (EnemyManager2.Instance != null)
            EnemyManager2.Instance.RegisterEnemy(this);

        useSyncedRotation = !isHost;
    }

    void Update()
    {
        if (isDead) return;

        if (isHost)
        {
            HostUpdate();
        }
        else if (useSyncedRotation)
        {
            ClientVisualUpdate();
        }
    }

    private void HostUpdate()
    {
        FindClosestPlayer();
        UpdateAimRotation();   // 每帧跟踪，不要只在 Shoot 里转

        if (targetPlayer != null)
        {
            float distance = Vector3.Distance(transform.position, targetPlayer.position);
            if (distance <= attackRange && Time.time >= lastShootTime + attackCooldown)
            {
                Shoot();
                lastShootTime = Time.time;
            }
        }
    }

    /// <summary>主机：持续转向目标玩家</summary>
    private void UpdateAimRotation()
    {
        if (targetPlayer == null) return;

        Vector3 dir = targetPlayer.position - transform.position;
        dir.y = 0;
        if (dir.sqrMagnitude < 0.001f) return;

        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 8f);
    }

    /// <summary>客户端：朝同步过来的 rotY 平滑转向</summary>
    private void ClientVisualUpdate()
    {
        Quaternion targetRot = Quaternion.Euler(0, syncedRotY, 0);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 10f);
    }

    private void FindClosestPlayer()
    {
        if (GameManager.instance == null)
        {
            Debug.LogError("GameManager.instance 为空！");
            return;
        }

        float closestDist = Mathf.Infinity;
        Transform closest = null;

        if (GameManager.instance != null)
        {
            var allPlayers = GameManager.instance.AllPlayers;
           // Debug.Log($"当前在线玩家数量: {allPlayers.Count}");
            foreach (var kvp in allPlayers)
            {
                if (kvp.Value == null) continue;
                float d = Vector3.Distance(transform.position, kvp.Value.transform.position);
                if (d < closestDist)
                {
                    closestDist = d;
                    closest = kvp.Value.transform;
                }
            }
        }
        targetPlayer = closest;
        //if (targetPlayer != null)
        //    Debug.Log($"炮塔 {enemyId} 锁定玩家: {targetPlayer.name}");
        //else
        //    Debug.Log($"炮塔 {enemyId} 未找到任何玩家");
    }

    private void Shoot()
    {
        if (shootPoint == null || bulletPrefab == null || targetPlayer == null) return;

        Vector3 dir = (targetPlayer.position - shootPoint.position).normalized;
        transform.forward = new Vector3(dir.x, 0, dir.z);

        GameObject bullet = Instantiate(bulletPrefab, shootPoint.position, Quaternion.LookRotation(dir));
        Bullet bs = bullet.GetComponent<Bullet>();
        if (bs != null)
        {
            bs.ownerUsername = $"Turret_{enemyId}";
            bs.damage = damage;
            Rigidbody rb = bullet.GetComponent<Rigidbody>();
            if (rb != null) rb.velocity = dir * bulletSpeed;
        }

        if (animator != null) animator.SetTrigger("Shoot");

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, targetPlayer.GetComponent<PlayerManager2>()?.username);
        data.Add((byte)ParameterCode.Damage, damage);
        data.Add((byte)ParameterCode.Attacker, $"Turret_{enemyId}");
        PhotonManager.Instance.Peer.OpCustom((byte)OperationCode.EnemyAttackPlayer, data, true);

        BroadcastShootEvent(dir, shootPoint.position);

        // 开火瞬间立刻同步朝向/动画，减少 0.2s 延迟
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.ForceSyncEnemies();
    }
    private void BroadcastShootEvent(Vector3 dir, Vector3 origin)
    {
        ShootData data = new ShootData
        {
            shooterName = $"Turret_{enemyId}",
            originX = origin.x,
            originY = origin.y,
            originZ = origin.z,
            dirX = dir.x,
            dirY = dir.y,
            dirZ = dir.z
        };

        StringWriter sw = new StringWriter();
        XmlSerializer xml = new XmlSerializer(typeof(ShootData));
        xml.Serialize(sw, data);
        sw.Close();

        Dictionary<byte, object> param = new Dictionary<byte, object>();
        param.Add((byte)ParameterCode.ShootData, sw.ToString());
        PhotonManager.Instance.Peer.OpCustom((byte)OperationCode.SyncShoot, param, true);
    }

    public void TakeDamage(float damage, string attacker)
    {
        if (!isHost || isDead) return;
        Debug.Log($"炮塔 {enemyId} 受到 {damage} 伤害，攻击者: {attacker}");

        currentHp -= damage;
        if (currentHp <= 0)
        {
            currentHp = 0;
            Die();
        }
        else
        {
            if (animator != null) animator.SetTrigger("Hit");
        }
        if (hpSlider != null) hpSlider.value = currentHp;
        SyncState();
    }

    private void Die()
    {
        isDead = true;
        if (animator != null) animator.SetTrigger("Die");
        SyncState();
        Destroy(gameObject, 3f);
    }

    private void SyncState()
    {
        if (!isHost) return;
    }

    public void UpdateFromSync(float newHp, bool dead, Vector3 pos, float rotY, int animState)
    {
        if (isDead && !dead) return;

        syncedRotY = rotY;

        // 客户端立即贴近目标角，再由 ClientVisualUpdate 平滑
        if (!isHost)
            transform.rotation = Quaternion.Euler(0, rotY, 0);

        if (Mathf.Abs(currentHp - newHp) > 0.01f)
        {
            currentHp = newHp;
            if (hpSlider != null) hpSlider.value = currentHp;
        }

        if (animator != null)
        {
            // 只在状态变化时触发，避免每 0.2s 重复 SetTrigger
            if (animState != lastSyncedAnimState)
            {
                if (dead || animState == 4)
                    animator.SetTrigger("Die");
                else if (animState == 1)
                    animator.SetTrigger("Shoot");
                else if (animState == 2)
                    animator.SetTrigger("Hit");

                lastSyncedAnimState = animState;
            }
        }

        if (dead && !isDead)
        {
            isDead = true;
            if (animator != null) animator.SetTrigger("Die");
            Destroy(gameObject, 3f);
        }
    }
    public int GetAnimState()
    {
        if (isDead) return 4;
        if (animator == null) return 0;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Hit")) return 2;
        if (state.IsName("Shoot") || state.IsName("Attack")) return 1;  // 按实际状态名改
        return 0;
    }
    /// <summary>客户端收到 SyncShoot 时，立刻转向并播射击动画</summary>
    public void PlayShootVisual(Vector3 dir)
    {
        if (isDead) return;

        dir.y = 0;
        if (dir.sqrMagnitude > 0.001f)
        {
            syncedRotY = Quaternion.LookRotation(dir).eulerAngles.y;
            transform.rotation = Quaternion.LookRotation(dir);
        }

        if (animator != null)
            animator.SetTrigger("Shoot");
    }
}