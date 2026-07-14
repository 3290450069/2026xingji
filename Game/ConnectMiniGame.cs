using System.Collections.Generic;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class ConnectMiniGame : MonoBehaviour
{
    [Header("小游戏画布")]
    public GameObject gameCanvas;

    [Header("节点列表")]
    public List<ConnectNode> leftNodes;
    public List<ConnectNode> rightNodes;

    [Header("UI组件")]
    public Text tipText;
    public Button resetBtn;
    public Button closeBtn;

    [Header("检测设置")]
    public float nodeCheckRadius = 80f;

    [Header("场景灯光设置")]
    public Light mainSceneLight; // 赋值场景主方向光/点光
    private Color _originLightColor; // 记录灯光原始颜色

    [Header("配对配置（重要！）")]
    public int totalPairCount = 5;    // 你的总配对组数 = 5组
    private int _currentPairCount = 0; // 当前已完成配对组数


    public bool IsGameOpen { get; private set; } = false;
    public static ConnectMiniGame Instance;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        gameCanvas.SetActive(false);
        resetBtn.onClick.AddListener(ResetAllConnect);
        closeBtn.onClick.AddListener(CloseMiniGame);
        // 记录灯光初始颜色
        if (mainSceneLight != null)
        {
            _originLightColor = mainSceneLight.color;
        }
        tipText.text = "进入区域按E开启游戏，拖拽左侧节点连线";
    }

    #region 窗口开关
    public void OpenMiniGame()
    {
        gameCanvas.SetActive(true);
        IsGameOpen = true;
        tipText.text = "拖拽左侧彩色节点，连接右侧同色节点";
    }

    public void CloseMiniGame()
    {
        gameCanvas.SetActive(false);
        IsGameOpen = false;
        ResetAllConnect();
    }
    #endregion

    #region 连线检测与判定
    public ConnectNode CheckHoverRightNode(Vector2 mouseWorldPos)
    {
        foreach (var node in rightNodes)
        {
            if (!node.gameObject.activeSelf) continue;

            Vector2 nodeWorldPos = node.gameCanvas.transform.TransformPoint(node.transform.localPosition);
            float distance = Vector2.Distance(mouseWorldPos, nodeWorldPos);

            if (distance < nodeCheckRadius)
            {
                return node;
            }
        }
        return null;
    }

    public void JudgeConnectResult(ConnectNode left, ConnectNode right)
    {
        if (left.nodeColor == right.nodeColor)
        {
            left.CreateSuccessLine(right);
            left.gameObject.SetActive(false);
            right.gameObject.SetActive(false);
            _currentPairCount++;

            if (_currentPairCount >= totalPairCount)
            {
                // 全部完成：灯光变绿 + 提示 + 延迟关界面
                ShowTip("全部配对完成！");
                if (mainSceneLight != null)
                    mainSceneLight.color = Color.green;
                if (PhotonManager.instance != null)
                {
                    PhotonManager.instance.Peer.OpCustom(
                        (byte)OperationCode.SyncMiniGameComplete,
                        new System.Collections.Generic.Dictionary<byte, object>(),
                        true);
                }
                Invoke(nameof(CloseMiniGame), 0.8f);
            }
           
        }
        else
        {
            ShowTip(" 连线失败！颜色不匹配");
        }
    }

    #endregion

    #region 提示与重置
    public void ShowTip(string content)
    {
        tipText.text = content;
        CancelInvoke(nameof(ClearTip));
        Invoke(nameof(ClearTip), 3f);
    }

    private void ClearTip()
    {
        tipText.text = "连接右侧同色节点";
    }

    public void ResetAllConnect()
    {
      
        // 恢复所有节点
        foreach (var node in leftNodes)
        {
            node.gameObject.SetActive(true);
        }
        foreach (var node in rightNodes)
        {
            node.gameObject.SetActive(true);
        }

        ShowTip(" 已重置所有连线，重新开始！");
    }
    #endregion
    public void ApplyRemoteComplete()
    {
        _currentPairCount = totalPairCount;
        if (mainSceneLight != null)
            mainSceneLight.color = Color.green;
        ShowTip("全部配对完成！");
        Invoke(nameof(CloseMiniGame), 0.8f);
    }
}