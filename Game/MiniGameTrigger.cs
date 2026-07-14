using UnityEngine;

public class MiniGameTrigger : MonoBehaviour
{
    [Header("小游戏管理器")]
    public ConnectMiniGame miniGame;

    [Header("靠近提示")]
    public string tipText = "按E键修复能源线路";

    private bool _playerInRange;
    private PlayerManager2 _localPlayer;
    private bool _showingTip;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out PlayerManager2 pm)) return;
        if (!IsLocalPlayer(pm)) return;
        if (miniGame != null && miniGame.IsGameOpen) return;

        _playerInRange = true;
        _localPlayer = pm;
        ShowTip();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.TryGetComponent(out PlayerManager2 pm)) return;
        if (!IsLocalPlayer(pm)) return;

        _playerInRange = false;
        _localPlayer = null;
        HideTip();
    }

    private void Update()
    {
        if (!_playerInRange || _localPlayer == null) return;
        if (miniGame == null) return;

        if (miniGame.IsGameOpen)
        {
            HideTip();
            return;
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            HideTip();
            miniGame.OpenMiniGame();
        }
    }

    private void ShowTip()
    {
        if (_showingTip) return;
        var vpm = VideoPopupMgr.Instance != null
            ? VideoPopupMgr.Instance
            : FindObjectOfType<VideoPopupMgr>();
        if (vpm == null) return;

        vpm.ShowPopup(tipText);
        _showingTip = true;
    }

    private void HideTip()
    {
        if (!_showingTip) return;
        var vpm = VideoPopupMgr.Instance != null
            ? VideoPopupMgr.Instance
            : FindObjectOfType<VideoPopupMgr>();
        if (vpm != null) vpm.HidePopup();
        _showingTip = false;
    }

    private bool IsLocalPlayer(PlayerManager2 pm)
    {
        if (pm == null || PhotonManager.Instance == null) return false;
        string uname = PhotonManager.Instance.CurrentUsername;
        return !string.IsNullOrEmpty(uname) && pm.username == uname;
    }

    private void OnDrawGizmosSelected()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, box.size);
    }
}