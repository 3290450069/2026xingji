using UnityEngine;
using XLua;

public class MiniMapController : MonoBehaviour
{
    [Header("核心引用")]
    public Camera miniMapCamera;      // 小地图相机（在 Inspector 拖拽赋值）
    public RectTransform playerArrow; // 玩家箭头UI（在 Inspector 拖拽赋值）

    [Header("小地图相机设置")]
    public float miniMapCameraHeight = 50f; // 小地图相机固定高度
    public bool lockCameraRotation = true;  // 锁定相机为纯俯拍

    private Transform playerTransform; // 玩家Transform（动态获取）

    void Start()
    {
        // 游戏启动时，先找一次玩家
        FindPlayer();
    }

    void LateUpdate()
    {
        // 如果还没找到玩家，每一帧都尝试找一次
        if (playerTransform == null)
        {
            FindPlayer();
            // 如果还是没找到，直接返回，不执行后续逻辑
            if (playerTransform == null) return;
        }

        // 找到玩家后，执行逻辑
        SyncMiniMapCameraPos();
        SyncPlayerArrowRotation();
    }

    /// <summary>
    /// 查找场景中的玩家对象
    /// </summary>

    void FindPlayer()
    {
        // 通过Tag查找，你也可以用名字或特定组件查找
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
            Debug.Log("小地图成功找到玩家：" + playerObj.name);
        }
        else
        {
            // 没找到玩家时，打印警告
            Debug.LogWarning("小地图未找到玩家，请检查玩家Tag是否设置为Player");
        }
    }

    /// <summary>
    /// 同步小地图相机位置：跟随玩家XY，高度固定
    /// </summary>

    void SyncMiniMapCameraPos()
    {
        Vector3 targetPos = playerTransform.position;
        targetPos.y = miniMapCameraHeight; // 固定相机高度
        miniMapCamera.transform.position = targetPos;

        // 锁定相机为纯俯拍
        if (lockCameraRotation)
        {
            miniMapCamera.transform.rotation = Quaternion.Euler(90, 0, 0);
        }
    }

    /// <summary>
    /// 同步玩家箭头旋转：仅随玩家Y轴朝向转动
    /// </summary>
    void SyncPlayerArrowRotation()
    {
        float playerYRot = playerTransform.eulerAngles.y;
        // 箭头方向如果反了，调整这里的正负号
        playerArrow.rotation = Quaternion.Euler(0, 0, -playerYRot);
    }
}