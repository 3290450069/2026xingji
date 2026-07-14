using System.Collections.Generic;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class Bullet : MonoBehaviour
{
    public float speed = 50f;
    public float destroyTime = 2f;
    public float damage = 25f;
    public string ownerUsername; // 谁发射的子弹

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.velocity = transform.forward * speed;
        }
        Destroy(gameObject, destroyTime);
    }
    void OnTriggerEnter(Collider other)
    {
        if (ownerUsername != null && ownerUsername.StartsWith("Turret_"))
        {
            Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Player"))
        {
            PlayerManager2 player = other.GetComponentInParent<PlayerManager2>();
            if (player != null && player.username != ownerUsername)
                player.TakeDamage(damage, ownerUsername);
            Destroy(gameObject);
            return;
        }

        // 炮塔
        FixedTurretEnemyAI turret = other.GetComponentInParent<FixedTurretEnemyAI>();
        if (turret != null && !turret.isDead)
        {
            SendEnemyHit(turret.enemyId);
            Destroy(gameObject);
            return;
        }

        // 普通敌人 / Boss
        EnemyAI enemy = other.GetComponentInParent<EnemyAI>();
        if (enemy != null && !enemy.isDead)
        {
            SendEnemyHit(enemy.enemyId);
            Destroy(gameObject);
        }
    }

    void SendEnemyHit(int enemyId)
    {
        if (PhotonManager.Instance == null || PhotonManager.Instance.Peer == null)
        {
            Debug.LogError("[Bullet] PhotonManager 未就绪，无法发送 EnemyHit");
            return;
        }
        var data = new Dictionary<byte, object>
    {
        { (byte)ParameterCode.EnemyID, enemyId },
        { (byte)ParameterCode.Damage, damage },
        { (byte)ParameterCode.Attacker, ownerUsername ?? "" }
    };
        Debug.Log($"[Bullet] 发送 EnemyHit id={enemyId} dmg={damage} from={ownerUsername}");
        PhotonManager.Instance.Peer.OpCustom((byte)OperationCode.EnemyHit, data, true);
    }
}