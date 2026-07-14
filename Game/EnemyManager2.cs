using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;

public class EnemyManager2 : MonoBehaviour
{
    public static EnemyManager2 Instance;
    private Dictionary<int, FixedTurretEnemyAI> enemies = new Dictionary<int, FixedTurretEnemyAI>();
    public Dictionary<int, FixedTurretEnemyAI> Enemies => enemies;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    public void RegisterEnemy(FixedTurretEnemyAI enemy)
    {
        if (!enemies.ContainsKey(enemy.enemyId))
            enemies.Add(enemy.enemyId, enemy);
        else
            Debug.LogWarning($"Enemy ID {enemy.enemyId} already exists!");
    }

    public void SyncAllEnemies()
    {
        List<EnemySyncData> syncDataList = new List<EnemySyncData>();
        foreach (var enemyKvp in enemies)
        {
            FixedTurretEnemyAI enemy = enemyKvp.Value;
            if (enemy == null) continue;

            EnemySyncData data = new EnemySyncData
            {
                id = enemy.enemyId,
                hp = enemy.currentHp,
                isDead = enemy.isDead,
                posX = enemy.transform.position.x,
                posY = enemy.transform.position.y,
                posZ = enemy.transform.position.z,
                rotY = enemy.transform.eulerAngles.y,
                animState = enemy.GetAnimState()
            };
            syncDataList.Add(data);
        }

        // 序列化：统一根节点 + 空命名空间
        StringWriter sw = new StringWriter();
        XmlRootAttribute rootAttr = new XmlRootAttribute("ArrayOfEnemySyncData")
        {
            Namespace = "" // 关键：避免xmlns不匹配
        };
        XmlSerializer xml = new XmlSerializer(typeof(List<EnemySyncData>), rootAttr);
        xml.Serialize(sw, syncDataList);
        sw.Close();

        // 发送到Photon网络
        Dictionary<byte, object> param = new Dictionary<byte, object>();
        param.Add((byte)ParameterCode.EnemyDataList, sw.ToString());
        PhotonManager.Instance.Peer.OpCustom((byte)OperationCode.SyncEnemyState, param, true);
    }

    // 接收同步数据并更新敌人状态
    public void OnReceiveEnemyState(string xmlData)
    {
        if (PhotonManager.Instance != null && PhotonManager.Instance.IsHost)
            return;
        List<EnemySyncData> dataList = null;
        using (var reader = new StringReader(xmlData))
        {
            XmlRootAttribute rootAttr = new XmlRootAttribute("ArrayOfEnemySyncData")
            {
                Namespace = "" // 与序列化端完全一致
            };
            var xml = new XmlSerializer(typeof(List<EnemySyncData>), rootAttr);
            dataList = xml.Deserialize(reader) as List<EnemySyncData>;
        }
        foreach (var data in dataList)
        {
            // 只处理炮塔，忽略普通敌人（避免 id 冲突）
            if (data.enemyKind != 1) continue;
            if (enemies.TryGetValue(data.id, out FixedTurretEnemyAI enemy))
            {
                Vector3 pos = new Vector3(data.posX, data.posY, data.posZ);
                enemy.UpdateFromSync(data.hp, data.isDead, pos, data.rotY, data.animState);
            }
        }
    }
}