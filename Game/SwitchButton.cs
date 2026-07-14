using System.Collections.Generic;
using Common;
using UnityEngine;

public class SwitchButton : MonoBehaviour
{
    public Color defaultColor = Color.red;
    public Color activatedColor = Color.green;
    public InteractiveMechanism targetMechanism;

    private MeshRenderer _renderer;
    private bool _isActivated = false;

    private void Awake()
    {
        _renderer = GetComponent<MeshRenderer>();
        if (_renderer != null)
            _renderer.material.color = defaultColor;
    }

    /// <summary>本地玩家按 E：只发服务器，不本地先激活</summary>
    public void RequestActivate()
    {
        if (_isActivated) return;

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.StationID, 2); // Disc2
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.ActivateMechanism, data, true);
    }

    /// <summary>服务器广播后，所有客户端执行（含按 E 的那位）</summary>
    public void ActivateFromSync()
    {
        if (_isActivated) return;
        _isActivated = true;

        if (_renderer != null)
            _renderer.material.color = activatedColor;

        if (targetMechanism != null)
            targetMechanism.ActivateMechanism();

        Debug.Log("Key2/Disc2 机关已同步启动");
    }

    // 兼容旧代码，内部转 RequestActivate
    public void Activate()
    {
        RequestActivate();
    }
}