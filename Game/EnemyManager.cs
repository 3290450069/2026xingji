using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class EnemyTypeSetting
{
    [Header("基础配置")]
    public string enemyName;
    public GameObject enemyPrefab;

    [Header("专属出生点")]
    public Vector3[] spawnPoints;

    [Header("专属巡逻点（该类型敌人只在此区域巡逻）")]
    public List<Transform> patrolWaypoints = new List<Transform>();

    [Header("数量 & 属性")]
    public int spawnCount = 3;
    public float maxHp = 100f;
    public float patrolSpeed = 1f;
    public float chaseSpeed = 2f;
    public float damage = 5f;

    [Header("AI 范围")]
    public float chaseRange = 8f;      // 玩家进入此距离才追击
    public float attackRange = 1.5f;   // 攻击距离
    public float loseChaseRange = 12f; // 超过此距离放弃追击，回巡逻

    [Header("每只怪在出生点周围的巡逻半径")]
    public float patrolRadius = 5f;
    public int patrolPointCount = 4;
}

public enum EnemyType
{
    Normal,
    Elite,
    Boss
}

/// <summary>敌人管理器 - 多敌人、网络同步修复版 + 完整调试日志</summary>
public class EnemyManager : MonoBehaviour
{
    public static EnemyManager Instance;
    [Header("全局共用巡逻路点")]
    public List<Transform> globalWaypoints;
    [Header("多敌人配置（普通/精英分开配置）")]
    public List<EnemyTypeSetting> enemySettings = new List<EnemyTypeSetting>();

    private List<EnemyAI> allEnemies = new List<EnemyAI>();
    private bool isHost = false;
    private float syncTimer = 0f;
    private float syncInterval = 0.3f;
    private bool bossSpawned = false;
    public const int BOSS_ENEMY_ID = 1000;
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("EnemyManager 单例初始化完成");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Update()
    {
        if (!isHost) return;
        syncTimer += Time.deltaTime;
        if (syncTimer >= syncInterval)
        {
            SyncEnemies();
            syncTimer = 0f;
        }
    }

    public void StartAsHost()
    {
        if (PhotonManager.Instance == null || !PhotonManager.Instance.IsHost)
        {
            Debug.LogWarning("[EnemyManager] 客户端禁止生成敌人，等待主机同步");
            return;
        }
        if (isHost) return;

        isHost = true;
        allEnemies.Clear();
        SpawnAllEnemies();

        // 立刻同步一次，让后进客户端尽快看到敌人
        ForceSyncEnemies();
    }

    void SpawnAllEnemies()
    {
        int globalEnemyId = 0;
        foreach (var setting in enemySettings)
        {
            if (setting.enemyPrefab == null)
            {
                Debug.LogWarning($"{setting.enemyName} 未赋值预制体，跳过");
                continue;
            }
            for (int i = 0; i < setting.spawnCount; i++)
            {
                Vector3 spawnPos;
                if (setting.spawnPoints != null && i < setting.spawnPoints.Length)
                    spawnPos = setting.spawnPoints[i];
                else
                    spawnPos = new Vector3(Random.Range(-20f, 20f), 0f, Random.Range(-20f, 20f));

                GameObject enemyObj = Instantiate(setting.enemyPrefab, spawnPos, Quaternion.identity);
                EnemyAI ai = enemyObj.GetComponent<EnemyAI>();
                if (ai == null)
                {
                    Destroy(enemyObj);
                    Debug.LogWarning($"生成敌人：{setting.enemyName} 缺少 EnemyAI 组件，已销毁");
                    continue;
                }
                ai.SetupLocalPatrol(spawnPos, setting.patrolRadius, setting.patrolPointCount);
                ai.chaseRange = setting.chaseRange;
                ai.loseChaseRange = setting.loseChaseRange;
                ai.attackRange = setting.attackRange;
                ai.enemyId = globalEnemyId++;
                ai.currentHp = setting.maxHp;
                ai.maxHp = setting.maxHp;
                ApplyEnemySetting(ai, setting);
                // 每只怪在自己出生点周围巡逻
                ai.SetupLocalPatrol(spawnPos, setting.patrolRadius, setting.patrolPointCount);
                ai.isDead = false;
                ai.syncEnemyName = setting.enemyName;
                allEnemies.Add(ai);
            }
        }
    }

    // 主机同步所有敌人状态
    void SyncEnemies()
    {
        List<EnemySyncData> dataList = new List<EnemySyncData>();
        foreach (var enemy in allEnemies)
        {
            if (enemy == null) continue;
            dataList.Add(new EnemySyncData
            {
                id = enemy.enemyId,
                posX = enemy.transform.position.x,
                posY = enemy.transform.position.y,
                posZ = enemy.transform.position.z,
                rotY = enemy.transform.eulerAngles.y,
                hp = enemy.currentHp,
                isDead = enemy.isDead,
                animState = enemy.GetAnimStateCode(),
                moveSpeed = enemy.GetSyncMoveSpeed(),
                enemyName = !string.IsNullOrEmpty(enemy.syncEnemyName)
    ? enemy.syncEnemyName
    : GetEnemyNameById(enemy.enemyId),
                          enemyKind = 0
            });
        }
        if (EnemyManager2.Instance != null)
        {
            foreach (var pair in EnemyManager2.Instance.Enemies)
            {
                FixedTurretEnemyAI t = pair.Value;
                if (t == null) continue;
                dataList.Add(new EnemySyncData
                {
                    id = t.enemyId,
                    posX = t.transform.position.x,
                    posY = t.transform.position.y,
                    posZ = t.transform.position.z,
                    rotY = t.transform.eulerAngles.y,
                    hp = t.currentHp,
                    isDead = t.isDead,
                    animState = t.GetAnimState(),
                    enemyName = "Turret",
                    enemyKind = 1
                });
            }
        }
        StringWriter sw = new StringWriter();
        XmlRootAttribute rootAttr = new XmlRootAttribute("ArrayOfEnemySyncData") { Namespace = "" };
        XmlSerializer xs = new XmlSerializer(typeof(List<EnemySyncData>), rootAttr);
        xs.Serialize(sw, dataList);
        sw.Close();

        string sendXml = sw.ToString();

        Dictionary<byte, object> sendData = new Dictionary<byte, object>();
        sendData.Add((byte)ParameterCode.EnemyDataList, sendXml);
        PhotonManager.Instance.Peer.OpCustom((byte)OperationCode.SyncEnemyState, sendData, false);
    }
    private GameObject GetPrefabByEnemyName(string enemyName, int enemyKind)
    {
        if (enemyKind == 1)
        {
            foreach (var set in enemySettings)
                if (set.enemyName == "Turret" && set.enemyPrefab != null)
                    return set.enemyPrefab;
        }
        foreach (var set in enemySettings)
        {
            if (set.enemyName == enemyName && set.enemyPrefab != null)
                return set.enemyPrefab;
        }
        return null;
    }
    // 客户端接收同步数据（重点加调试日志）
    public void OnReceiveEnemyState(string dataXml)
    {
        // 主机绝不应用同步数据（防止覆盖本地权威状态）
        if (isHost || (PhotonManager.Instance != null && PhotonManager.Instance.IsHost))
            return;

        if (string.IsNullOrEmpty(dataXml))
            return;

        List<EnemySyncData> dataList = null;
        try
        {
            using (StringReader reader = new StringReader(dataXml))
            {
                XmlRootAttribute rootAttr = new XmlRootAttribute("ArrayOfEnemySyncData") { Namespace = "" };
                XmlSerializer xs = new XmlSerializer(typeof(List<EnemySyncData>), rootAttr);
                dataList = xs.Deserialize(reader) as List<EnemySyncData>;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[客户端] 敌人 XML 解析失败: {e.Message}");
            return;
        }

        if (dataList == null || dataList.Count == 0)
            return;

        foreach (var syncData in dataList)
        {
            // 炮塔交给 EnemyManager2
            if (syncData.enemyKind == 1)
            {
                if (EnemyManager2.Instance != null &&
                    EnemyManager2.Instance.Enemies.TryGetValue(syncData.id, out FixedTurretEnemyAI turret))
                {
                    Vector3 tPos = new Vector3(syncData.posX, syncData.posY, syncData.posZ);
                    turret.UpdateFromSync(syncData.hp, syncData.isDead, tPos, syncData.rotY, syncData.animState);
                }
                continue;
            }

            Vector3 pos = new Vector3(syncData.posX, syncData.posY, syncData.posZ);
            EnemyAI enemy = FindEnemyById(syncData.id);

            if (enemy == null)
            {
                enemy = SpawnEnemyFromSync(syncData, pos);
                if (enemy != null)
                    allEnemies.Add(enemy);
            }
            else
            {
                enemy.UpdateFromSync(syncData.hp, syncData.isDead, pos, syncData.rotY, syncData.animState, syncData.moveSpeed);
            }
        }

        allEnemies.RemoveAll(e => e == null);
    }
    public EnemyAI FindEnemyById(int id)
    {
        return allEnemies.Find(e => e != null && e.enemyId == id);
    }
    // 主机处理敌人受伤
    public void OnEnemyHit(int enemyId, float damage, string attacker)
    {
        EnemyAI enemy = allEnemies.Find(e => e.enemyId == enemyId);
        if (enemy != null && !enemy.isDead)
        {
            enemy.TakeDamage(damage, attacker);
            ForceSyncEnemies();
        }
    }

    // 敌人死亡移除
    public void OnEnemyDeath(int id)
    {
        allEnemies.RemoveAll(e => e.enemyId == id);
    }
    public void SpawnBossAtBossPoint()
    {

        EnemyTypeSetting bossSetting = null;
        foreach (var s in enemySettings)
        {
            if (s.enemyName == "3")
            {
                bossSetting = s;
                break;
            }
        }
        if (bossSetting == null || bossSetting.enemyPrefab == null)
        {
            Debug.LogWarning("未找到 Boss 配置 enemyName=3");
            return;
        }

        GameObject bossPoint = GameObject.Find("BossPoint");
        Vector3 pos = bossPoint != null ? bossPoint.transform.position : Vector3.zero;

        GameObject enemyObj = Instantiate(bossSetting.enemyPrefab, pos, Quaternion.identity);
        EnemyAI ai = enemyObj.GetComponent<EnemyAI>();
        if (ai == null)
        {
            Destroy(enemyObj);
            return;
        }

        ai.enemyId = allEnemies.Count;
        ai.currentHp = bossSetting.maxHp;
        ai.maxHp = bossSetting.maxHp;
        ApplyEnemySetting(ai, bossSetting);
        ai.SetupLocalPatrol(pos, bossSetting.patrolRadius, bossSetting.patrolPointCount);
        ai.isDead = false;
        allEnemies.Add(ai);

        Debug.Log("Boss 已在 BossPoint 生成");
    }

    /// <summary>
    /// 非主机收到 BossSpawn 同步时调用（与主机生成相同外观，后续靠 SyncEnemyState 同步血量）
    /// </summary>
    /// 

    public void OnSyncBossSpawn()
    {
        Debug.Log("Boss 阶段开始，等待 SyncEnemyState 同步 Boss");
    }
    private string GetEnemyNameById(int id)
    {
        if (id == BOSS_ENEMY_ID) return "3";

        int cursor = 0;
        foreach (var setting in enemySettings)
        {
            for (int i = 0; i < setting.spawnCount; i++)
            {
                if (cursor == id) return setting.enemyName;
                cursor++;
            }
        }
        return "";
    }
    /// <summary>仅主机调用，Key2 启动 Disc2 加载完成后生成 Boss</summary>
    public void SpawnBossOnce()
    {
        if (bossSpawned || !isHost) return;

        EnemyTypeSetting bossSetting = null;
        foreach (var s in enemySettings)
        {
            if (s.enemyName == "3")
            {
                bossSetting = s;
                break;
            }
        }
        if (bossSetting == null || bossSetting.enemyPrefab == null)
        {
            Debug.LogWarning("未找到 Boss 配置 enemyName=3");
            return;
        }

        GameObject bossPoint = GameObject.Find("BossPoint");
        Vector3 pos = bossPoint != null ? bossPoint.transform.position : Vector3.zero;

        GameObject enemyObj = Instantiate(bossSetting.enemyPrefab, pos, Quaternion.identity);
        EnemyAI ai = enemyObj.GetComponent<EnemyAI>();
        if (ai == null)
        {
            Destroy(enemyObj);
            return;
        }

        ai.enemyId = BOSS_ENEMY_ID;   // 固定 1000，不要 allEnemies.Count
        ai.currentHp = bossSetting.maxHp;
        ai.maxHp = bossSetting.maxHp;
        ApplyEnemySetting(ai, bossSetting);
        ai.SetupLocalPatrol(pos, bossSetting.patrolRadius, bossSetting.patrolPointCount);

        ai.isDead = false;
        ai.syncEnemyName = "3";
        allEnemies.Add(ai);
        bossSpawned = true;

        Debug.Log("Boss 已在 BossPoint 生成");
        ForceSyncEnemies();
    }
    public void ForceSyncEnemies()
    {
        if (!isHost) return;
        SyncEnemies();
    }
    private EnemyAI SpawnEnemyFromSync(EnemySyncData syncData, Vector3 pos)
    {
        string name = syncData.enemyName;
        if (string.IsNullOrEmpty(name) && syncData.id == BOSS_ENEMY_ID)
            name = "3";

        GameObject prefab = GetPrefabByEnemyName(name, syncData.enemyKind);
        if (prefab == null)
        {
            Debug.LogWarning($"[客户端] id={syncData.id} 找不到预制体 enemyName={name}");
            return null;
        }

        GameObject enemyObj = Instantiate(prefab, pos, Quaternion.Euler(0, syncData.rotY, 0));
        CharacterController cc = enemyObj.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        EnemyHitUtility.EnsureHitColliders(enemyObj);
        EnemyAI ai = enemyObj.GetComponent<EnemyAI>();
        if (ai == null)
        {
            Destroy(enemyObj);
            return null;
        }

        ai.enemyId = syncData.id;
        ai.syncEnemyName = name;
        ai.currentHp = syncData.hp;
        ai.maxHp = syncData.hp > 0 ? syncData.hp : ai.maxHp;
        ai.isDead = syncData.isDead;
        EnemyTypeSetting setting = GetSettingByName(name);
        Vector3 origin = GetSpawnPosByEnemyId(syncData.id, out EnemyTypeSetting spawnSetting);
        if (spawnSetting != null)
            setting = spawnSetting;

        if (setting != null)
        {
            ApplyEnemySetting(ai, setting);
            Vector3 patrolOrigin = origin != Vector3.zero ? origin : pos;
            ai.SetupLocalPatrol(patrolOrigin, setting.patrolRadius, setting.patrolPointCount);
        }
        // 首帧就同步位置/动画，避免刚生成就站着不动
        ai.UpdateFromSync(syncData.hp, syncData.isDead, pos, syncData.rotY, syncData.animState, syncData.moveSpeed);
      
        Debug.Log($"[客户端] 补生成敌人 id={syncData.id} name={name}");
        return ai;
    }

    private void ApplySettingStats(EnemyAI ai, string enemyName)
    {
        foreach (var s in enemySettings)
        {
            if (s.enemyName == enemyName)
            {
                ai.maxHp = s.maxHp;
                ai.patrolSpeed = s.patrolSpeed;
                ai.chaseSpeed = s.chaseSpeed;
                ai.damage = s.damage;
                return;
            }
        }
    }

    /// <summary>获取某类型的巡逻点：优先专属 → 全局 → null</summary>
    private List<Transform> GetPatrolWaypoints(EnemyTypeSetting setting)
    {
        if (setting != null &&
            setting.patrolWaypoints != null &&
            setting.patrolWaypoints.Count > 0)
        {
            return setting.patrolWaypoints;
        }

        if (globalWaypoints != null && globalWaypoints.Count > 0)
            return globalWaypoints;

        return null;
    }
    /// <summary>根据 enemyId 找回该怪对应的出生点和类型配置（客户端同步生成用）</summary>
    private Vector3 GetSpawnPosByEnemyId(int enemyId, out EnemyTypeSetting outSetting)
    {
        outSetting = null;

        if (enemyId == BOSS_ENEMY_ID)
        {
            outSetting = GetSettingByName("3");
            GameObject bossPoint = GameObject.Find("BossPoint");
            return bossPoint != null ? bossPoint.transform.position : Vector3.zero;
        }

        int cursor = 0;
        foreach (var setting in enemySettings)
        {
            for (int i = 0; i < setting.spawnCount; i++)
            {
                if (cursor == enemyId)
                {
                    outSetting = setting;
                    if (setting.spawnPoints != null && i < setting.spawnPoints.Length)
                        return setting.spawnPoints[i];
                    return Vector3.zero;
                }
                cursor++;
            }
        }
        return Vector3.zero;
    }
    private EnemyTypeSetting GetSettingByName(string enemyName)
    {
        if (string.IsNullOrEmpty(enemyName)) return null;
        foreach (var s in enemySettings)
        {
            if (s.enemyName == enemyName)
                return s;
        }
        return null;
    }

    /// <summary>把类型配置一次性赋给 EnemyAI</summary>
    private void ApplyEnemySetting(EnemyAI ai, EnemyTypeSetting setting)
    {
        if (ai == null || setting == null) return;

        ai.maxHp = setting.maxHp;
        ai.currentHp = setting.maxHp;
        ai.patrolSpeed = setting.patrolSpeed;
        ai.chaseSpeed = setting.chaseSpeed;
        ai.damage = setting.damage;
        ai.chaseRange = setting.chaseRange;
        ai.attackRange = setting.attackRange;
        ai.loseChaseRange = setting.loseChaseRange;
        ai.waypoints = null;
    }
}

public class EnemySyncData
{
    public int id;
    public float posX;
    public float posY;
    public float posZ;
    public float rotY;
    public float hp;
    public bool isDead;
    public int animState;
    public string enemyName;
    public int enemyKind; // 0=EnemyAI, 1=Turret
    public float moveSpeed;
}