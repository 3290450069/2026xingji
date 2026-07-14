using UnityEngine;

/// <summary>子弹命中特效（供 XLua 调用）</summary>
public static class BulletHitFxService
{
    private static GameObject hitStonePrefab;
    const string FxPath = "Prefabs/Hit_stone";

    public static void PlayHitStone(Vector3 position, Vector3 direction)
    {
        if (hitStonePrefab == null)
            hitStonePrefab = Resources.Load<GameObject>(FxPath);

        if (hitStonePrefab == null)
        {
            Debug.LogError("[BulletHitFx] 找不到: Resources/" + FxPath);
            return;
        }

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;

        GameObject fx = Object.Instantiate(
            hitStonePrefab,
            position,
            Quaternion.LookRotation(direction.normalized));

        ParticleSystem ps = fx.GetComponent<ParticleSystem>();
        float life = 2f;
        if (ps != null)
            life = ps.main.duration + ps.main.startLifetime.constantMax;

        Object.Destroy(fx, life);
    }
}