[System.Serializable]
public class PickItemSyncData
{
    public string pickerUsername;
    public string itemName;
    public int itemType;   // ItemType 枚举值
    public float posX, posY, posZ;
    public string pickupId; // 场景物体唯一名，如 "Key1Item"
}