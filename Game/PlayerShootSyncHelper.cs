using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;

/// <summary>射击网络同步（C# 序列化，避免 Lua 使用 XmlSerializer）</summary>
public static class PlayerShootSyncHelper
{
    public static void BroadcastShoot(Vector3 origin, Vector3 dir, string shooterName)
    {
        ShootData data = new ShootData
        {
            shooterName = shooterName,
            originX = origin.x,
            originY = origin.y,
            originZ = origin.z,
            dirX = dir.x,
            dirY = dir.y,
            dirZ = dir.z
        };

        StringWriter sw = new StringWriter();
        XmlSerializer xml = new XmlSerializer(typeof(ShootData));
        xml.Serialize(sw, data);
        sw.Close();

        Dictionary<byte, object> param = new Dictionary<byte, object>();
        param.Add((byte)ParameterCode.ShootData, sw.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncShoot, param, false);
    }

    /// <summary>处理 SyncShoot（炮塔 + 其他玩家动画 + 远程 FX）</summary>
    public static void HandleOnSyncShoot(GameManager gm, string shootDataStr)
    {
        if (gm == null || string.IsNullOrEmpty(shootDataStr)) return;

        PlayerShootFxService.TryPlayRemoteShootFx(
            shootDataStr, PhotonManager.instance.CurrentUsername);

        using (StringReader reader = new StringReader(shootDataStr))
        {
            XmlSerializer xml = new XmlSerializer(typeof(ShootData));
            ShootData data = xml.Deserialize(reader) as ShootData;
            if (data == null) return;

            Vector3 origin = new Vector3(data.originX, data.originY, data.originZ);
            Vector3 dir = new Vector3(data.dirX, data.dirY, data.dirZ).normalized;

            // 炮塔
            if (data.shooterName != null && data.shooterName.StartsWith("Turret_"))
            {
                string idStr = data.shooterName.Substring("Turret_".Length);
                if (int.TryParse(idStr, out int turretId) &&
                    EnemyManager2.Instance != null &&
                    EnemyManager2.Instance.Enemies.TryGetValue(turretId, out FixedTurretEnemyAI turret))
                {
                    turret.PlayShootVisual(dir);
                }

                if (!PhotonManager.instance.IsHost)
                {
                    GameObject bulletPrefab = AssetBundleBulletLoader.LoadBulletPrefab();
                    if (bulletPrefab != null)
                    {
                        GameObject bullet = Object.Instantiate(bulletPrefab, origin, Quaternion.LookRotation(dir));
                        Bullet bs = bullet.GetComponent<Bullet>();
                        if (bs != null)
                        {
                            bs.ownerUsername = data.shooterName;
                            bs.damage = 15f;
                            Rigidbody rb = bullet.GetComponent<Rigidbody>();
                            if (rb != null) rb.velocity = dir * 30f;
                        }
                    }
                }
                return;
            }

            // 其他玩家射击动画
            if (gm.TryGetPlayerGo(data.shooterName, out GameObject shooterGo))
            {
                Animator anim = shooterGo.GetComponent<Animator>();
                if (anim != null) anim.SetTrigger("Shoot");
            }
        }
    }
}