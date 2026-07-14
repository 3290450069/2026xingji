using UnityEngine;

public class MechanismInteraction : MonoBehaviour
{
    public SwitchButton button;
    public string interactAnimTrigger = "Pick";

    [Header("靠近提示")]
    public string tipText = "按E键启动机关";

    private bool _playerInRange;
    private PlayerManager2 _localPlayer;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out PlayerManager2 pm)) return;
        if (!IsLocalPlayer(pm)) return;

        _playerInRange = true;
        _localPlayer = pm;

        var vpm = FindObjectOfType<VideoPopupMgr>();
        if (vpm != null)
            vpm.ShowPopup(tipText);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.TryGetComponent(out PlayerManager2 pm)) return;
        if (!IsLocalPlayer(pm)) return;

        _playerInRange = false;
        _localPlayer = null;

        var vpm = FindObjectOfType<VideoPopupMgr>();
        if (vpm != null)
            vpm.HidePopup();
    }

    private void Update()
    {
        if (!_playerInRange || _localPlayer == null) return;
        if (!Input.GetKeyDown(KeyCode.E)) return;

        var vpm = FindObjectOfType<VideoPopupMgr>();
        if (vpm != null) vpm.HidePopup();

        _localPlayer.PlayInteractAnimation(interactAnimTrigger);
        _localPlayer.StartDisableInput(0.5f);

        if (button != null)
            button.RequestActivate();  // 只发网络，等全员同步
    }

    private bool IsLocalPlayer(PlayerManager2 pm)
    {
        if (pm == null || PhotonManager.Instance == null) return false;
        string uname = PhotonManager.Instance.CurrentUsername;
        return !string.IsNullOrEmpty(uname) && pm.username == uname;
    }
}