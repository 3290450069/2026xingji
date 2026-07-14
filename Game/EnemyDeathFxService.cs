using UnityEngine;

/// <summary>敌人死亡特效（供 XLua 调用）</summary>
public static class EnemyDeathFxService
{
    private static GameObject burstSharpPrefab;
    const string FxPath = "Prefabs/Burst_sharp";

    public static void PlayBurstSharp(Vector3 position)
    {
        if (burstSharpPrefab == null)
            burstSharpPrefab = Resources.Load<GameObject>(FxPath);

        if (burstSharpPrefab == null)
        {
            Debug.LogError("[EnemyDeathFx] 找不到: Resources/" + FxPath);
            return;
        }

        // 稍微抬高，避免陷地
        Vector3 spawnPos = position + Vector3.up * 1.0f;

        GameObject fx = Object.Instantiate(
            burstSharpPrefab,
            spawnPos,
            Quaternion.identity);

        float life = CalcLife(fx);
        Object.Destroy(fx, life);
    }

    private static float CalcLife(GameObject fx)
    {
        float life = 2f;
        ParticleSystem[] systems = fx.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in systems)
        {
            var main = ps.main;
            float t = main.duration + main.startLifetime.constantMax;
            if (t > life) life = t;
        }
        return life;
    }
}