using UnityEngine;
using System.Collections;
public class WorldSyncManager : MonoBehaviour
{
    public static WorldSyncManager Instance;

    public SwitchButton disc2Switch;
    public InteractiveMechanism disc2Mechanism;
    public ConnectMiniGame miniGame;

    private bool disc2Activated = false;
    private bool miniGameCompleted = false;
    private bool miniGameStoryPlayed = false;
    void Awake()
    {
        Instance = this;
    }

    public void OnSyncActivateDisc2()
    {
        if (disc2Activated) return;
        disc2Activated = true;

        if (BossPhaseManager.Instance != null)
            BossPhaseManager.Instance.StartDisc2BossPhase();
        else if (disc2Switch != null)
            disc2Switch.ActivateFromSync();
        else if (disc2Mechanism != null)
            disc2Mechanism.ActivateMechanism();
    }
   
    public void OnSyncMiniGameComplete()
    {
        if (miniGameCompleted) return;
        miniGameCompleted = true;

        if (miniGame != null)
            miniGame.ApplyRemoteComplete();

        if (!miniGameStoryPlayed)
        {
            miniGameStoryPlayed = true;
            StartCoroutine(MiniGameStorySequence());
        }
    }

    private IEnumerator MiniGameStorySequence()
    {
        // 等小游戏界面关掉（ConnectMiniGame 里 0.8s 后 CloseMiniGame）
        yield return new WaitForSeconds(1f);

        var vpm = VideoPopupMgr.Instance != null
            ? VideoPopupMgr.Instance
            : FindObjectOfType<VideoPopupMgr>();
        if (vpm == null) yield break;

        float delay = vpm.popupAutoCloseDelay > 0 ? vpm.popupAutoCloseDelay : 3f;

        vpm.ShowPopup("能源线路修复完成！电力系统局部恢复");
        yield return new WaitForSeconds(delay);
        vpm.HidePopup();

        yield return new WaitForSeconds(0.5f);

        vpm.ShowPopup("前往重启总控平台");
        yield return new WaitForSeconds(delay);
        vpm.HidePopup();
    }
}