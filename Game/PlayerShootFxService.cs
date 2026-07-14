using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;

/// <summary>玩家射击音效 + 粒子（供 XLua 调用）</summary>
public static class PlayerShootFxService
{
    private static AudioClip shootClip;
    private static GameObject fxPrefab;

    const string AudioPath = "Audio/射击音效06_爱给网_aigei_com";
    const string FxPath = "Prefabs/Hit_fire";

    public static void PlayAt(Vector3 position, Vector3 direction)
    {
        PlaySound(position);
        SpawnFx(position, direction);
    }

    private static void PlaySound(Vector3 position)
    {
        if (shootClip == null)
            shootClip = Resources.Load<AudioClip>(AudioPath);
        if (shootClip == null)
        {
            Debug.LogError("[ShootFx] 找不到音效: Resources/" + AudioPath);
            return;
        }
        if (shootClip != null)
            AudioSource.PlayClipAtPoint(shootClip, position, 0.85f);
    }

    private static void SpawnFx(Vector3 position, Vector3 direction)
    {
        if (fxPrefab == null)
            fxPrefab = Resources.Load<GameObject>(FxPath);

        if (fxPrefab == null)
        {
            Debug.LogError("[ShootFx] 找不到粒子预制体: Resources/" + FxPath);
            return;
        }
        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector3.forward;

        GameObject fx = Object.Instantiate(
            fxPrefab,
            position,
            Quaternion.LookRotation(direction.normalized));

        ParticleSystem ps = fx.GetComponent<ParticleSystem>();
        float life = 2f;
        if (ps != null)
            life = ps.main.duration + ps.main.startLifetime.constantMax;

        Object.Destroy(fx, life);
    }

    /// <summary>其他玩家射击时播 FX（本人已在 Shoot 里播过）</summary>
    public static void TryPlayRemoteShootFx(string shootDataStr, string localUsername)
    {
        if (string.IsNullOrEmpty(shootDataStr)) return;

        ShootData data;
        using (StringReader reader = new StringReader(shootDataStr))
        {
            XmlSerializer xml = new XmlSerializer(typeof(ShootData));
            data = xml.Deserialize(reader) as ShootData;
        }
        if (data == null) return;

        if (data.shooterName != null && data.shooterName.StartsWith("Turret_"))
            return;

        if (!string.IsNullOrEmpty(localUsername) && data.shooterName == localUsername)
            return;

        Vector3 origin = new Vector3(data.originX, data.originY, data.originZ);
        Vector3 dir = new Vector3(data.dirX, data.dirY, data.dirZ);
        PlayAt(origin, dir);
    }
}