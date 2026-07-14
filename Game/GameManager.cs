using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    private Dictionary<string, GameObject> playerDict = new Dictionary<string, GameObject>();

    private GameObject playerPrefab;
    public static GameManager instance;
    public PlayerManager2 localPlayerManager;
    private bool gameOverShown = false;
    private bool isSpectating = false;

    public event System.Action<string> OnPlayerJoined;
    public event System.Action<string> OnPlayerLeft;
    private void Awake() { instance = this; if (PhotonManager.instance != null)
            PhotonManager.instance.InitGameManager(this);
    }
    public IReadOnlyDictionary<string, GameObject> AllPlayers => playerDict;
    private void Start()
    {
        gameOverShown = false;
        isSpectating = false;
        SpectatorUIManager.Instance?.Hide();
        //对单例模式里面的gameManager赋值
        PhotonManager.instance.InitGameManager(this);
        //向服务器发出同步生成在线用户的请求
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncSpawnPlayer, null, true);
        //得到玩家的预制体
        playerPrefab = Resources.Load("Player") as GameObject;
        if (playerPrefab == null)
        {
            Debug.LogError("玩家预制体加载失败！检查Resources/Player.prefab");
        }
    }
    public void SpawnPlayer(string usernameListStr)
    {
        List<string> usernameList;
        //对服务器响应数据,反序列化
        using (StringReader reader = new StringReader(usernameListStr))
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(List<string>));
            usernameList = xmlSerializer.Deserialize(reader) as List<string>;
        }
        //生成玩家
        foreach (var item in usernameList)
            SpawnNewPlayer(item);

        // IsHost 已在 PhotonManager 由服务器 HostUsername 设好
        if (PhotonManager.Instance != null && PhotonManager.Instance.IsHost)
        {
            StartCoroutine(DelayedStartHost());
        }
    }
    IEnumerator DelayedStartHost()
    {
        yield return null;
        if (EnemyManager.Instance != null)
            EnemyManager.Instance.StartAsHost();
    }
    public void SpawnNewPlayer(string name)
    {

        //  生成玩家
        Vector3 startPos = new Vector3(UnityEngine.Random.Range(260f, 263f), 79, UnityEngine.Random.Range(360f, 370f));
        GameObject go = GameObject.Instantiate(playerPrefab, startPos, Quaternion.identity);
        //  设置头顶名字
        Transform nameTextTrans = go.transform.Find("Canvas/Name");
        if (nameTextTrans != null && nameTextTrans.GetComponent<Text>() != null)
        {
            nameTextTrans.GetComponent<Text>().text = name;
        }
        else
        {
            Debug.LogError("玩家预制体中找不到Canvas/Name下的Text组件！");
        }
        //go.transform.GetChild(0).GetChild(0).GetComponent<Text>().text = name;
        //  存入字典
        playerDict.Add(name, go);
        // 5. 启用/禁用PlayerManager2（加组件存在性校验）
        PlayerManager2 playerManager = go.GetComponent<PlayerManager2>();
        playerManager.username = name;

        if (PhotonManager.instance != null && !string.IsNullOrEmpty(PhotonManager.instance.CurrentUsername))
        {
            if (PhotonManager.instance.CurrentUsername.Equals(name))
            {
                playerManager.enabled = true;
                localPlayerManager = playerManager;
            }
            else
            {
                playerManager.enabled = false;
            }
        }
        else
        {
            playerManager.enabled = false;
        }
        // ① 隐藏玩家预制体自带的血条（所有玩家都隐藏）
        Transform playerCanvas = go.transform.Find("Canvas");
        if (playerCanvas != null)
        {
            Transform prefabHp = playerCanvas.Find("HP");
            if (prefabHp != null)
                prefabHp.gameObject.SetActive(false);
            // 预制体 Canvas scale 若是 0，拾取 UI 也会看不见，顺便修复
            if (playerCanvas.localScale == Vector3.zero)
                playerCanvas.localScale = Vector3.one;
        }
        // ② 本地玩家：把场景血条绑定给 PlayerManager2（受伤/死亡时会用到）
        bool isLocal = PhotonManager.instance != null
            && !string.IsNullOrEmpty(PhotonManager.instance.CurrentUsername)
            && PhotonManager.instance.CurrentUsername.Equals(name);
        if (isLocal)
        {
            playerManager.enabled = true;
            localPlayerManager = playerManager;
            // 找场景里的血条（Game 场景 Canvas 下）
            GameObject sceneCanvas = GameObject.Find("Canvas");
            if (sceneCanvas != null)
            {
                Transform hpImage = sceneCanvas.transform.Find("HP/Image");
                if (hpImage != null)
                {
                    Image fill = hpImage.GetComponent<Image>();
                    if (fill != null)
                        playerManager.hpFillImage = fill;
                    Transform hpRoot = sceneCanvas.transform.Find("HP");
                    if (hpRoot != null)
                        hpRoot.gameObject.SetActive(true);
                }
            }
            // 6. 相机初始化（核心：修复视角不动+空引用）
            if (PhotonManager.instance != null && !string.IsNullOrEmpty(PhotonManager.instance.CurrentUsername)
            && PhotonManager.instance.CurrentUsername.Equals(name))
            {
                // 直接初始化摄像机
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    CamManager camManager = mainCam.GetComponent<CamManager>();
                    if (camManager != null)
                    {
                        camManager.InitPlayer(go.transform);
                        Debug.Log("找到主摄像机，初始化完成");
                    }
                    else
                    {
                        Debug.LogError("主摄像机缺少CamManager组件");
                    }
                }
                else
                {
                    Debug.LogError("场景中没有MainCamera标签的摄像机");
                }
            }
            else
            {
                playerManager.enabled = false;
                playerManager.hpFillImage = null;  // 远端玩家不更新 UI
            }
            Debug.Log($"玩家{name}生成，调用添加箭头");
            if (MiniMapManager.Instance != null)
            {
                MiniMapManager.Instance.AddPlayerArrow(name);
            }

            OnPlayerJoined?.Invoke(name);

        }
    }
    public void OnSyncShoot(string shootDataStr)
    {
        using (StringReader reader = new StringReader(shootDataStr))
        {
            XmlSerializer xml = new XmlSerializer(typeof(ShootData));
            ShootData data = xml.Deserialize(reader) as ShootData;
            if (data == null) return;

            Vector3 origin = new Vector3(data.originX, data.originY, data.originZ);
            Vector3 dir = new Vector3(data.dirX, data.dirY, data.dirZ).normalized;

            // ========== 炮塔射击同步 ==========
            if (data.shooterName != null && data.shooterName.StartsWith("Turret_"))
            {
                string idStr = data.shooterName.Substring("Turret_".Length);
                if (int.TryParse(idStr, out int turretId) &&
                    EnemyManager2.Instance != null &&
                    EnemyManager2.Instance.Enemies.TryGetValue(turretId, out FixedTurretEnemyAI turret))
                {
                    turret.PlayShootVisual(dir);
                }

                // 客户端生成子弹（主机已在 Shoot 里生成过）
                if (!PhotonManager.instance.IsHost)
                {
                    GameObject bulletPrefab = AssetBundleBulletLoader.LoadBulletPrefab();
                    if (bulletPrefab != null)
                    {
                        GameObject bullet = Instantiate(bulletPrefab, origin, Quaternion.LookRotation(dir));
                        Bullet bs = bullet.GetComponent<Bullet>();
                        if (bs != null)
                        {
                            bs.ownerUsername = data.shooterName;
                            bs.damage = 15f; // 或与炮塔 damage 一致
                            Rigidbody rb = bullet.GetComponent<Rigidbody>();
                            if (rb != null) rb.velocity = dir * 30f;
                        }
                    }
                }
                return;
            }

            // ========== 玩家射击（原有逻辑）==========
            if (data.shooterName != PhotonManager.instance.CurrentUsername)
            {
                // ... 原有玩家子弹生成 ...
            }

            if (playerDict.TryGetValue(data.shooterName, out GameObject shooterGo))
            {
                // ... 原有玩家 Shoot 动画 ...
            }
        }
    }
    public void PlayerExitGame(string name)
    {
        GameObject go;
        playerDict.TryGetValue(name, out go);
        playerDict.Remove(name);
        go.SetActive(false);
        OnPlayerLeft?.Invoke(name);

        if (MiniMapManager.Instance != null)
        {
            MiniMapManager.Instance.RemovePlayerArrow(name);
        }

        OnPlayerLeft?.Invoke(name);
    }
    public void OnSyncPlayerInfo(string playerInfoListStr)
    {
        //反序列化
        List<PlayerData> playerInfoList;
        //对服务器响应数据，反序列化
        using (StringReader reader = new StringReader(playerInfoListStr))
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(List<PlayerData>));
            playerInfoList = xmlSerializer.Deserialize(reader) as List<PlayerData>;
        }
 
        //数据同步  对玩家的字典获取玩家的游戏物体
        foreach (var item in playerInfoList)
        {
            if (playerDict.TryGetValue(item.Username, out GameObject go))
            {
                
                go.transform.position = new Vector3(item.Pos.X, item.Pos.Y, item.Pos.Z);
                go.transform.eulerAngles = new Vector3(item.Rot.X, item.Rot.Y, item.Rot.Z);

              
                PlayerManager2 pm = go.GetComponent<PlayerManager2>();
                if (pm != null)
                {
                    pm.currentHp = item.HP;
                    if (pm.hpFillImage != null)
                        pm.hpFillImage.fillAmount = pm.currentHp / pm.maxHp;
                }
                if (MiniMapManager.Instance != null)
                {
                    Vector3 worldPos = new Vector3(item.Pos.X, item.Pos.Y, item.Pos.Z);
                    Vector3 worldRot = new Vector3(item.Rot.X, item.Rot.Y, item.Rot.Z);
                    MiniMapManager.Instance.SetPlayerWorldData(item.Username, worldPos, worldRot);
                }
                   }        
        }
    }
    public void OnSyncAnimation(string animStateStr)
    {
        // 1. 反序列化动画状态数据
        using (StringReader reader = new StringReader(animStateStr))
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(AnimStateData));
            AnimStateData animState = xmlSerializer.Deserialize(reader) as AnimStateData;

            // 2. 找到对应玩家的GameObject
            if (playerDict.TryGetValue(animState.Username, out GameObject playerGo))
            {
                // 3. 获取Animator组件并更新参数
                Animator anim = playerGo.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.SetBool("IsMoving", animState.IsMoving);
                    anim.SetBool("IsRunning", animState.IsRunning);
                    anim.SetFloat("Speed", animState.Speed);

                    // 处理跳跃（用你的Jump Trigger）
                    if (animState.TriggerJump)
                    {
                        anim.SetTrigger("Jump");
                    }
                }
            }
        }
    }
    public void OnSyncPickItem(string itemDataStr)
    {
        PickItemSyncData data;
        using (StringReader reader = new StringReader(itemDataStr))
        {
            XmlSerializer xml = new XmlSerializer(typeof(PickItemSyncData));
            data = xml.Deserialize(reader) as PickItemSyncData;
        }
        if (data == null) return;

        // 拾取者本地已经处理过背包，只让其他客户端销毁场景物体
        if (data.pickerUsername == PhotonManager.instance.CurrentUsername)
            return;

        GameObject targetGo = GameObject.Find("Item");

        if (targetGo != null)
        {
            ItemPickup pickup = targetGo.GetComponent<ItemPickup>();
            if (pickup != null)
                Destroy(pickup.gameObject);
            return;
        }

        Vector3 itemPos = new Vector3(data.posX, data.posY, data.posZ);
        Collider[] colliders = Physics.OverlapSphere(itemPos, 1.5f);
        foreach (var col in colliders)
        {
            if (col.TryGetComponent<ItemPickup>(out ItemPickup item))
            {
                if (item.itemData != null && item.itemData.itemName == data.itemName)
                {
                    Destroy(item.gameObject);
                    break;
                }
            }
        }
    }
    public void OnSyncPlayerDeath(string deathDataStr)
    {
        using (StringReader reader = new StringReader(deathDataStr))
        {
            XmlSerializer xml = new XmlSerializer(typeof(DeathData));
            DeathData data = xml.Deserialize(reader) as DeathData;
            if (data == null) return;

            // 找到对应玩家并执行死亡逻辑
            if (playerDict.TryGetValue(data.deadUsername, out GameObject deadPlayerGo))
            {
                PlayerManager2 pm = deadPlayerGo.GetComponent<PlayerManager2>();
                if (pm != null)
                {
                    pm.OnSyncDeath(data.killerName);
                }
            }
        }
    }
    public void OnSyncPlaceItem(int stationId, string itemName)
    {
        PlacementStation[] stations = FindObjectsOfType<PlacementStation>();
        foreach (var station in stations)
        {
            if (station.stationId != stationId) continue;
            if (station.isActivated) return;

            ItemData fakeItem = new ItemData
            {
                itemName = itemName,
                itemType = station.acceptItemType
            };
            station.OnItemPlaced(fakeItem);
            return;
        }
    }
    public int GetAlivePlayerCount()
    {
        int alive = 0;
        foreach (var kv in playerDict)
        {
            if (kv.Value == null) continue;
            var pm = kv.Value.GetComponent<PlayerManager2>();
            if (pm != null && !pm.IsDead)
                alive++;
        }
        return alive;
    }
    public void HandlePlayerDeath(string deadUsername)
    {
        if (gameOverShown) return;
        int aliveCount = GetAlivePlayerCount();
        // ① 全员死亡 → 失败（单人或多人都走这里）
        if (aliveCount <= 0)
        {
            ShowGameOverUI();
            return;
        }
        // ② 只有「本地玩家」死亡时，才切观战视角
        string localName = PhotonManager.instance?.CurrentUsername;
        if (string.IsNullOrEmpty(localName) || deadUsername != localName)
            return;
        // ③ 多人：还有人活 → 切相机
        if (playerDict.Count > 1)
            SwitchCameraToAlivePlayer();
    }
    private void SwitchCameraToAlivePlayer()
    {
        if (isSpectating) return;

        foreach (var kv in playerDict)
        {
            if (kv.Value == null) continue;
            var pm = kv.Value.GetComponent<PlayerManager2>();
            if (pm == null || pm.IsDead) continue;

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                var camMgr = mainCam.GetComponent<CamManager>();
                if (camMgr != null)
                {
                    camMgr.InitPlayer(kv.Value.transform);
                    camMgr.SetFollowEnabled(true);
                    isSpectating = true;

                    // 观战提示（仅本地死者看到）
                    if (SpectatorUIManager.Instance != null)
                        SpectatorUIManager.Instance.Show("您已死亡，当前为队友视角");

                    Debug.Log($"已切换到存活玩家视角: {kv.Key}");
                }
            }
            return;
        }
    }
    /// <summary>全员撤离成功时调用：死者关观战 UI，所有人准备播撤离视频</summary>
    public void PrepareForVictoryFlow()
    {
        isSpectating = false;

        // 关掉观战提示画布
        if (SpectatorUIManager.Instance != null)
            SpectatorUIManager.Instance.Hide();

        // 停止跟随队友相机（死者尤其需要）
        var cam = Camera.main?.GetComponent<CamManager>();
        if (cam != null)
            cam.SetFollowEnabled(false);
    }
    private void ShowGameOverUI()
    {
        if (gameOverShown) return;
        gameOverShown = true;
        SpectatorUIManager.Instance?.Hide();
        if (GameOverManager.Instance != null)
            GameOverManager.Instance.ShowGameOver("任务失败");
        else
            Debug.LogError("GameOverManager 未挂载！");
    }
    public bool TryGetPlayerGo(string name, out GameObject go)
    {
        return playerDict.TryGetValue(name, out go);
    }
}