using UnityEngine;
using System.Collections;

public class PlacementStation : MonoBehaviour
{
    [Header("基础配置")]
    public int stationId; // 唯一ID（用于联机同步）
    public ItemType acceptItemType; // 接受的物品类型
    public Transform placePoint; // 物品放置的精确位置
    public bool isActivated = false; // 是否已激活

    [Header("视觉反馈")]
    public GameObject placedItemPrefab; // 放置后显示的物品模型
    public ParticleSystem placeSuccessEffect; // 放置成功特效
    public Light indicatorLight; // 指示灯（可选）

    [Header("关联机关")]
    public Mechanism targetMechanism; // 要触发的机关

    private void Start()
    {
        // 初始化指示灯（红色=未激活）
        if (indicatorLight != null)
        {
            indicatorLight.color = Color.red;
            indicatorLight.enabled = true;
        }
    }

    // 物品放置成功回调
    public void OnItemPlaced(ItemData itemData)
    {
        if (isActivated) return;

        isActivated = true;

        // 在放置点生成物品模型
        if (placedItemPrefab != null && placePoint != null)
        {
            Instantiate(placedItemPrefab, placePoint.position, placePoint.rotation, transform);
        }

        // 播放放置特效
        if (placeSuccessEffect != null)
        {
            placeSuccessEffect.Play();
        }

        // 指示灯变绿
        if (indicatorLight != null)
        {
            indicatorLight.color = Color.green;
        }

        // 触发关联机关
        if (targetMechanism != null)
        {
            targetMechanism.Activate();
        }
    }

    // 编辑器调试：绘制放置点
    private void OnDrawGizmosSelected()
    {
        if (placePoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(placePoint.position, 0.1f);
            Gizmos.DrawWireSphere(transform.position, 2f); // 交互范围
        }
    }
}