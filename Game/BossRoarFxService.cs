using UnityEngine;

/// <summary>Boss 吼叫音效（供 XLua 调用）</summary>
public static class BossRoarFxService
{
    private static AudioClip roarClip;
    const string AudioPath = "Audio/怪物吼叫";

    public static void PlayAt(Vector3 position)
    {
        if (roarClip == null)
            roarClip = Resources.Load<AudioClip>(AudioPath);

        if (roarClip == null)
        {
            Debug.LogError("[BossRoar] 找不到音效: Resources/" + AudioPath);
            return;
        }

        AudioSource.PlayClipAtPoint(roarClip, position, 1f);
    }

    /// <summary>在 BossPoint 位置播放（客户端 Boss 尚未同步时也有效）</summary>
    public static void PlayAtBossPoint()
    {
        GameObject bossPoint = GameObject.Find("BossPoint");
        Vector3 pos = bossPoint != null
            ? bossPoint.transform.position
            : Vector3.zero;

        PlayAt(pos);
    }
}