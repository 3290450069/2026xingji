using System.Collections;
using System.Collections.Generic;
using Common;
using UnityEngine;

public class BossPhaseManager : MonoBehaviour
{
    public static BossPhaseManager Instance;

    [Header("引用")]
    public SwitchButton key2Switch;              // Key2 上的 SwitchButton
    public InteractiveMechanism disc2Mechanism;  // Disc2 InteractiveMechanism

    private bool phaseStarted;
    private bool storyPlayed;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>服务器广播 ActivateMechanism 后，所有客户端调用</summary>
    public void StartDisc2BossPhase()
    {
        if (phaseStarted) return;
        phaseStarted = true;

        if (key2Switch != null)
            key2Switch.ActivateFromSync();
        else if (disc2Mechanism != null)
            disc2Mechanism.ActivateMechanism();
    }

    /// <summary>LoadingCanvas2 完成后，所有客户端调用</summary>
    public void OnLoadingCanvas2Complete()
    {
        if (storyPlayed) return;
        storyPlayed = true;
        StartCoroutine(BossStorySequence());
    }

    private IEnumerator BossStorySequence()
    {
        // 仅主机生成 Boss
        if (PhotonManager.Instance != null && PhotonManager.Instance.IsHost)
        {
            EnemyManager.Instance?.SpawnBossOnce();
            PhotonManager.Instance.Peer.OpCustom(
                (byte)OperationCode.BossSpawn,
                new Dictionary<byte, object>(),
                true);
        }

        var vpm = FindObjectOfType<VideoPopupMgr>();
        if (vpm == null) yield break;

        // 弹窗 1
        vpm.ShowPopup("Boss已经苏醒，躲避追击");
        yield return new WaitForSeconds(vpm.popupAutoCloseDelay > 0 ? vpm.popupAutoCloseDelay : 3f);
        vpm.HidePopup();

        yield return new WaitForSeconds(0.5f);

        // 弹窗 2
        vpm.ShowPopup("撤离火箭已就位！立刻前往撤离点完成撤离！");
        yield return new WaitForSeconds(vpm.popupAutoCloseDelay > 0 ? vpm.popupAutoCloseDelay : 3f);
        vpm.HidePopup();
    }
}