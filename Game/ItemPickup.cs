// ItemPickup.cs （挂载到物品预制体上）
using System.Collections.Generic;
using Common;
using UnityEngine;
using System.IO;
using System.Xml.Serialization;

[System.Serializable]
public class ItemData
{
    public string itemName; // 物品名称（如"子弹"、"医疗包"）
    public Sprite itemIcon; // 物品图标（用于UI显示）
    public ItemType itemType; // 物品类型（枚举）
}

public enum ItemType
{
    Ammo,    // 子弹
    MedKit,  // 医疗包
    Weapon,   // 武器（扩展用）
        Key,
        Gem,
}

public class ItemPickup : MonoBehaviour
{
    [Header("靠近提示")]
    public string proximityTip = "按E键拾取权限卡";
    public bool showProximityTip = true;

    private bool _showingTip;
    public ItemData itemData; // 物品数据（Inspector赋值）
    private bool isInPickRange = false; // 是否在玩家拾取范围内
    private PlayerManager2 targetPlayer; // 进入范围的玩家

    // 碰撞体设置：勾选IsTrigger，大小适配物品
    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out PlayerManager2 player)) return;

        isInPickRange = true;
        targetPlayer = player;

        if (showProximityTip && IsLocalPlayer(player))
            ShowProximityTip();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.TryGetComponent(out PlayerManager2 player)) return;
        if (!IsLocalPlayer(player)) return;

        isInPickRange = false;
        targetPlayer = null;
        HideProximityTip();
    }

    private void Update()
    {
        // 玩家在范围内 + 按E键 + 玩家是本地玩家（避免多端重复拾取）
        if (isInPickRange && Input.GetKeyDown(KeyCode.E)
            && targetPlayer.username == PhotonManager.Instance.CurrentUsername)
        {
            PickUpItem();
        }
    }

    // 拾取核心逻辑
    private void PickUpItem()
    {
        HideProximityTip();
        if (targetPlayer == null || itemData == null) return;

        if (PhotonManager.Instance == null ||
            string.IsNullOrEmpty(PhotonManager.Instance.CurrentUsername) ||
            targetPlayer.username != PhotonManager.Instance.CurrentUsername)
            return;

        Vector3 pos = transform.position;
        string pickupId = "Item";   // 固定用 Item，不是 Key1Item
        string itemName = itemData.itemName;
        int itemType = (int)itemData.itemType;
        string picker = targetPlayer.username;

        targetPlayer.OnPickItem(itemData);

        SyncPickItemToOtherPlayers(pos, pickupId);
        Destroy(gameObject);
    }

    private void SyncPickItemToOtherPlayers(Vector3 pos, string pickupId)
    {
        PickItemSyncData sync = new PickItemSyncData
        {
            pickerUsername = targetPlayer.username,
            itemName = itemData.itemName,
            itemType = (int)itemData.itemType,
            posX = pos.x,
            posY = pos.y,
            posZ = pos.z,
            pickupId = pickupId
        };

        StringWriter sw = new StringWriter();
        XmlSerializer xml = new XmlSerializer(typeof(PickItemSyncData));
        xml.Serialize(sw, sync);
        sw.Close();

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.ItemData, sw.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.PickItem, data, true);
    }
    private bool IsLocalPlayer(PlayerManager2 pm)
    {
        if (pm == null || PhotonManager.Instance == null) return false;
        string uname = PhotonManager.Instance.CurrentUsername;
        return !string.IsNullOrEmpty(uname) && pm.username == uname;
    }

    private void ShowProximityTip()
    {
        if (_showingTip || !showProximityTip) return;
        var vpm = VideoPopupMgr.Instance != null
            ? VideoPopupMgr.Instance
            : FindObjectOfType<VideoPopupMgr>();
        if (vpm == null) return;

        vpm.ShowPopup(proximityTip);
        _showingTip = true;
    }

    private void HideProximityTip()
    {
        if (!_showingTip) return;
        var vpm = VideoPopupMgr.Instance != null
            ? VideoPopupMgr.Instance
            : FindObjectOfType<VideoPopupMgr>();
        if (vpm != null) vpm.HidePopup();
        _showingTip = false;
    }
}