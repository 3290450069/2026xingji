using System.Collections;
using System.Collections.Generic;
using Common;
using ExitGames.Client.Photon;
using UnityEngine;

public class PhotonManager : MonoBehaviour, IPhotonPeerListener
{
    public static PhotonManager instance;
    public static PhotonManager Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<PhotonManager>();
            return instance;
        }
    }
    private PhotonPeer peer;
    private UIManager UIManager;
    private string currentUsername = "";
    private GameManager gameManager;

    public bool IsHost { get; set; } = false;
    public PhotonPeer Peer { get => peer; set => peer = value; }
    public string CurrentUsername { get => currentUsername; set => currentUsername = value; }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        peer = new PhotonPeer(this, ConnectionProtocol.Udp);
        peer.Connect("127.0.0.1:7777", "Shoot");
        UIManager = FindObjectOfType<UIManager>();
    }

    private void Update()
    {
        if (peer != null) peer.Service();
    }

    private void OnDestroy()
    {
        if (peer != null && peer.PeerState == PeerStateValue.Connected) peer.Disconnect();
        if (MiniMapManager.Instance != null)
        {
            MiniMapManager.Instance.ClearAllArrow();
        }
    }
    public void SetAsHostIfFirst()
    {
        // 简单方案：第一个进入游戏的玩家（本地）就是主机
        // 可以通过服务器返回的玩家列表顺序判断，这里假设本地玩家就是第一个
        IsHost = true;
        Debug.Log("I am the Host!");
    }
    public void DebugReturn(DebugLevel level, string message) { }
    public void OnEvent(EventData eventData) 
    {
        switch (eventData.Code)
        {
            case (byte)EventCode.SyncNewPlayer:
                object username1;
                eventData.Parameters.TryGetValue((byte)ParameterCode.Username, out username1);
                //Debug.Log(username1.ToString());
                gameManager.SpawnNewPlayer(username1.ToString());
                break;
            case (byte)EventCode.SyncExitGame:
                object username2;
                eventData.Parameters.TryGetValue((byte)ParameterCode.Username, out username2);
                //Debug.Log(username2.ToString());
                gameManager.PlayerExitGame(username2.ToString());
                break;
            case (byte)EventCode.SyncPlayerInfo:
                object playerInfoList;
                eventData.Parameters.TryGetValue((byte)ParameterCode.PlayerInfoList, out playerInfoList);
                gameManager.OnSyncPlayerInfo(playerInfoList.ToString());
                break;
            case (byte)EventCode.SyncAnimation: // 新增：处理动画同步事件
                object animStateObj;
                eventData.Parameters.TryGetValue((byte)ParameterCode.Vector, out animStateObj);
                gameManager.OnSyncAnimation(animStateObj.ToString());
                break;
            case (byte)EventCode.SyncShoot:
                object shootData;
                eventData.Parameters.TryGetValue((byte)ParameterCode.ShootData, out shootData);
                gameManager.OnSyncShoot(shootData.ToString());
                break;
            case (byte)EventCode.ChatMessage:
                object chatMsgObj;
                eventData.Parameters.TryGetValue((byte)ParameterCode.ChatData, out chatMsgObj);
                ChatManager.Instance?.OnReceiveChatMessage(chatMsgObj.ToString());
                break;
            case (byte)EventCode.SyncEnemyState:
                if (eventData.Parameters == null) break;
                object enemyXml;
                if (!eventData.Parameters.TryGetValue((byte)ParameterCode.EnemyDataList, out enemyXml)
                    || enemyXml == null) break;
                string enemyXmlStr = enemyXml.ToString();
                EnemyManager.Instance?.OnReceiveEnemyState(enemyXmlStr);
                EnemyManager2.Instance?.OnReceiveEnemyState(enemyXmlStr);
                break;
            case (byte)EventCode.TakeDamage:
                object hpObj, attackerObj;
                eventData.Parameters.TryGetValue((byte)ParameterCode.PlayerHPValue, out hpObj);
                eventData.Parameters.TryGetValue((byte)ParameterCode.Attacker, out attackerObj);
                float newHp = float.Parse(hpObj.ToString());
                string attacker = attackerObj.ToString();
                var pm = GameManager.instance.localPlayerManager;
                if (pm != null)
                {
                    float damage = pm.currentHp - newHp;
                    if (damage > 0)
                        pm.ApplyDamageFromNetwork(newHp, attacker);  // 走完整受伤/死亡逻辑
                    else
                    {
                        pm.currentHp = newHp;
                        if (pm.hpFillImage != null)
                            pm.hpFillImage.fillAmount = newHp / pm.maxHp;
                    }
                }
                break;
            case (byte)EventCode.SyncPlayerHP:
                object hpUserObj, hpValObj;
                eventData.Parameters.TryGetValue((byte)ParameterCode.Username, out hpUserObj);
                eventData.Parameters.TryGetValue((byte)ParameterCode.PlayerHPValue, out hpValObj);
                string hpUsername = hpUserObj.ToString();
                float hpValue = float.Parse(hpValObj.ToString());
                if (GameManager.instance.AllPlayers.TryGetValue(hpUsername, out GameObject go))
                {
                    PlayerManager2 syncPm = go.GetComponent<PlayerManager2>();
                    if (syncPm != null)
                    {
                        syncPm.currentHp = hpValue;
                        //if (syncPm.hpFillImage != null)
                        //    syncPm.hpFillImage.fillAmount = hpValue / syncPm.maxHp;
                    }
                }
                break;
            case (byte)EventCode.SyncPlayerDeath:
                object deathDataObj;
                eventData.Parameters.TryGetValue((byte)ParameterCode.DeathData, out deathDataObj);
                gameManager.OnSyncPlayerDeath(deathDataObj.ToString());
                break;
            default:
                break;
        }
    }
   
    public void OnOperationResponse(OperationResponse operationResponse)
    {
        switch (operationResponse.OperationCode)
        {
            case (byte)OperationCode.Login:
                
                UIManager.OnHandleLogin((ReturnCode)operationResponse.ReturnCode);
                break;
            case (byte)OperationCode.Register:
                UIManager.OnHandleRegister((ReturnCode)operationResponse.ReturnCode);
                break;
            case (byte)OperationCode.ChangePassword: // 新增
                UIManager.OnHandleChangePwd((ReturnCode)operationResponse.ReturnCode);
                break;
            case (byte)OperationCode.DeleteAccount: // 新增
                UIManager.OnHandleDelete((ReturnCode)operationResponse.ReturnCode);
                break;
            case (byte)OperationCode.SyncSpawnPlayer:
                object usernameListObj;
                operationResponse.Parameters.TryGetValue((byte)ParameterCode.UsernameList, out usernameListObj);
                string usernameListXml = usernameListObj.ToString();

                // ① 先用服务器指定的主机（不要本地猜）
                object hostObj;
                if (operationResponse.Parameters.TryGetValue((byte)ParameterCode.HostUsername, out hostObj)
                    && hostObj != null)
                {
                    IsHost = (currentUsername == hostObj.ToString());
                }
                else
                {
                    List<string> names = DeserializeStringList(usernameListXml);
                    IsHost = names.Count > 0 && currentUsername == names[0];
                }

                Debug.Log(IsHost ? $"我是主机({currentUsername})" : $"我是客户端({currentUsername})");

                // ② 再生成玩家
                gameManager.SpawnPlayer(usernameListXml);

                object questStepObj;
                if (operationResponse.Parameters.TryGetValue((byte)ParameterCode.QuestStep, out questStepObj)
                    && questStepObj != null)
                {
                    QuestProgressManager.Instance?.ApplySyncedStep(System.Convert.ToInt32(questStepObj));
                }
                break;
            case (byte)OperationCode.GetFriendList:
                object friendListObj;
                operationResponse.Parameters.TryGetValue((byte)ParameterCode.FriendListData, out friendListObj);
                ChatManager.Instance?.OnReceiveFriendList(friendListObj.ToString());
                break;
            case (byte)OperationCode.SyncEnemyState:
                if (operationResponse.Parameters == null) break;
                object enemyXml;
                if (!operationResponse.Parameters.TryGetValue((byte)ParameterCode.EnemyDataList, out enemyXml)
                    || enemyXml == null) break;
                string enemyXmlStr = enemyXml.ToString();
                EnemyManager.Instance?.OnReceiveEnemyState(enemyXmlStr);
                EnemyManager2.Instance?.OnReceiveEnemyState(enemyXmlStr);
                break;
            case (byte)OperationCode.EnemyHit:
                // 非主机不处理；空 ack 也不处理
                if (!IsHost) break;
                if (operationResponse.Parameters == null) break;

                object idObj, dmgObj, attackerObj;
                if (!operationResponse.Parameters.TryGetValue((byte)ParameterCode.EnemyID, out idObj)) break;
                if (!operationResponse.Parameters.TryGetValue((byte)ParameterCode.Damage, out dmgObj)) break;
                operationResponse.Parameters.TryGetValue((byte)ParameterCode.Attacker, out attackerObj);

                int enemyId = System.Convert.ToInt32(idObj);
                float dmg = System.Convert.ToSingle(dmgObj);
                string atk = attackerObj?.ToString() ?? "";

                EnemyAI enemy = EnemyManager.Instance?.FindEnemyById(enemyId);
                if (enemy != null && !enemy.isDead)
                {
                    EnemyManager.Instance.OnEnemyHit(enemyId, dmg, atk);
                    break;
                }

                if (enemyId >= 100 &&
                    EnemyManager2.Instance != null &&
                    EnemyManager2.Instance.Enemies.TryGetValue(enemyId, out FixedTurretEnemyAI turret) &&
                    !turret.isDead)
                {
                    turret.TakeDamage(dmg, atk);
                }
                break;
            case (byte)OperationCode.PickItem:
                object itemDataObj;
                operationResponse.Parameters.TryGetValue((byte)ParameterCode.ItemData, out itemDataObj);
                gameManager.OnSyncPickItem(itemDataObj.ToString());
                break;
            case (byte)OperationCode.SyncPlayerDeath:
                Debug.Log("死亡状态同步成功");
                break;
            case (byte)OperationCode.PlaceItem:
                {
                    object stationObj, itemNameObj;
                    operationResponse.Parameters.TryGetValue((byte)ParameterCode.StationID, out stationObj);
                    operationResponse.Parameters.TryGetValue((byte)ParameterCode.ItemName, out itemNameObj);
                    int stationId = (int)stationObj;
                    string itemName = itemNameObj.ToString();
                    gameManager.OnSyncPlaceItem(stationId, itemName);
                    break;
                }
            case (byte)OperationCode.ActivateMechanism:
                WorldSyncManager.Instance?.OnSyncActivateDisc2();
                break;
            case (byte)OperationCode.SyncMiniGameComplete:
                WorldSyncManager.Instance?.OnSyncMiniGameComplete();
                break;
            case (byte)OperationCode.BossSpawn:
                EnemyManager.Instance?.OnSyncBossSpawn();
                break;
            case (byte)OperationCode.SyncEvacuationSuccess:   // 新增
                VideoPopupMgr.Instance?.OnSyncEvacuationSuccess();
                break;
            case (byte)OperationCode.SyncQuestStep:
                {
                    object stepObj;
                    operationResponse.Parameters.TryGetValue((byte)ParameterCode.QuestStep, out stepObj);
                    int step = System.Convert.ToInt32(stepObj);
                    QuestProgressManager.Instance?.ApplySyncedStep(step);
                    break;
                }
            default: 
                break;
        }
    }
    private List<string> DeserializeStringList(string xml)
    {
        if (string.IsNullOrEmpty(xml)) return new List<string>();
        using (var reader = new System.IO.StringReader(xml))
        {
            var serializer = new System.Xml.Serialization.XmlSerializer(typeof(List<string>));
            return (List<string>)serializer.Deserialize(reader);
        }
    }
    public void SetHostIfFirstPlayer(string firstPlayerName)
    {
        IsHost = !string.IsNullOrEmpty(currentUsername)
             && currentUsername == firstPlayerName;
    }
    public void OnStatusChanged(StatusCode statusCode)
    {
        if (statusCode == StatusCode.SendError)
            return; // 发送队列满时会高频触发，忽略即可
        Debug.Log(statusCode);
    }

    public void InitGameManager(GameManager gameManager)
    {
        this.gameManager = gameManager;
    }
}