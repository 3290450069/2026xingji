using UnityEngine;

/// <summary>
/// 非主机客户端：CharacterController 被禁用后，补 CapsuleCollider 供子弹 OnTriggerEnter 检测。
/// </summary>
public static class EnemyHitUtility
{
    public static void EnsureHitColliders(GameObject enemyObj)
    {
        if (enemyObj == null) return;

        // 已有可用碰撞体则跳过
        foreach (var col in enemyObj.GetComponentsInChildren<Collider>())
        {
            if (col != null && col.enabled && col is not CharacterController)
                return;
        }

        CharacterController cc = enemyObj.GetComponent<CharacterController>();
        CapsuleCollider cap = enemyObj.GetComponent<CapsuleCollider>();
        if (cap == null)
            cap = enemyObj.AddComponent<CapsuleCollider>();

        if (cc != null)
        {
            cap.height = cc.height;
            cap.radius = cc.radius;
            cap.center = cc.center;
        }
        else
        {
            cap.height = 2f;
            cap.radius = 0.5f;
            cap.center = new Vector3(0f, 1f, 0f);
        }

        cap.isTrigger = true;

        if (!enemyObj.CompareTag("Enemy"))
            enemyObj.tag = "Enemy";
    }
}