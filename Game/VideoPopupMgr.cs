using System.Collections;
using System.Collections.Generic;
using Common;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using XLua;

public class VideoPopupMgr : MonoBehaviour
{
    [Header("1.开场视频播放器")]
    public VideoPlayer introVideoPlayer;
    [Header("2.撤离视频播放器")]
    public VideoPlayer escapeVideoPlayer;

    [Header("提示弹窗")]
    public GameObject tipPopup;
    public Text popupText;
    [Header("弹窗自动关闭延迟")]
    public float popupAutoCloseDelay = 3f;

    [Header("撤离触发区域")]
    public Collider exitTriggerArea;
    public string exitSuccessTip = "撤离成功！即将返回主菜单";
    [Header("触发提示文本")]
    public string exitTriggerTip = "按 E 键 登上火箭撤离"; // 改为E键提示
   
    public static VideoPopupMgr Instance;
    // 视频播放完成回调
    private System.Action OnIntroVideoFinish;
    private System.Action OnEscapeVideoFinish;

    // 状态控制
    private bool _isInExitArea = false;
    private bool _exitFlowRunning = false;
    private static bool evacuationStarted = false;  // 全局：整局只触发一次
    private bool isLocalInExitArea = false;         // 仅本地玩家是否在火箭区
    void Awake()
    {
        Instance = this;
    }
    private void Start()
    {
        InitAllVideoState();

        // 关键修复1：校验触发区域赋值
        if (exitTriggerArea != null)
        {
            exitTriggerArea.isTrigger = true;
            Debug.Log("撤离触发区域初始化完成");
        }
        else
        {
            Debug.LogError("exitTriggerArea 未赋值！请在Inspector面板指定Collider");
        }

        // 自动执行开场视频流程
        StartCoroutine(IntroVideoFlow());
    }

    private void Update()
    {
        if (isLocalInExitArea && !evacuationStarted && exitTriggerArea != null)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                Debug.Log("本地玩家按 E，请求全员撤离");
                RequestEvacuation();
            }
        }
    }

    /// <summary>初始化所有视频播放器默认状态</summary>
    private void InitAllVideoState()
    {
        // 开场视频初始化
        if (introVideoPlayer != null)
        {
            introVideoPlayer.gameObject.SetActive(false);
            introVideoPlayer.loopPointReached -= IntroVideoEnd;
            introVideoPlayer.loopPointReached += IntroVideoEnd;
        }
        else
        {
            Debug.LogError("introVideoPlayer 未赋值！");
        }

        // 撤离视频初始化
        if (escapeVideoPlayer != null)
        {
            escapeVideoPlayer.gameObject.SetActive(false);
            escapeVideoPlayer.loopPointReached -= EscapeVideoEnd;
            escapeVideoPlayer.loopPointReached += EscapeVideoEnd;
        }
        else
        {
            Debug.LogError("escapeVideoPlayer 未赋值！");
        }

        if (tipPopup != null) tipPopup.SetActive(false);
        if (popupText == null) Debug.LogError("popupText 未赋值！");
    }

    #region 开场视频+提示文本逻辑
    private IEnumerator IntroVideoFlow()
    {
        if (introVideoPlayer == null) yield break;

        // 播放开场视频
        introVideoPlayer.gameObject.SetActive(true);
        introVideoPlayer.Play();
        Debug.Log("播放开场视频");

        bool videoFinish = false;
        OnIntroVideoFinish = () => videoFinish = true;
        yield return new WaitUntil(() => videoFinish);

        // 关闭开场视频
        introVideoPlayer.Stop();
        introVideoPlayer.gameObject.SetActive(false);

        // 依次弹出提示文本
        ShowPopup("星环危机·紧急抢修任务启动");
        yield return new WaitForSeconds(popupAutoCloseDelay);
        HidePopup();
        ShowPopup("警告：星环都市中央遭遇未知病毒入侵，全城安保系统彻底失控。");
        yield return new WaitForSeconds(popupAutoCloseDelay);
        HidePopup();

        ShowPopup("请找到权限卡，启动区域机关！");
        yield return new WaitForSeconds(popupAutoCloseDelay);
        HidePopup();

        OnIntroVideoFinish = null;
    }

    private void IntroVideoEnd(VideoPlayer vp)
    {
        OnIntroVideoFinish?.Invoke();
        vp.loopPointReached -= IntroVideoEnd;
    }
    #endregion

    #region 触发区域逻辑
    private void OnTriggerEnter(Collider other)
    {
        if (exitTriggerArea == null) return;
        if (!other.TryGetComponent(out PlayerManager2 pm)) return;
        if (!IsLocalPlayer(pm)) return;

        isLocalInExitArea = true;
        if (!evacuationStarted)
            ShowPopup(exitTriggerTip);
    }

    private void OnTriggerExit(Collider other)
    {
        if (exitTriggerArea == null) return;
        if (!other.TryGetComponent(out PlayerManager2 pm)) return;
        if (!IsLocalPlayer(pm)) return;

        isLocalInExitArea = false;
        HidePopup();
    }

    private bool IsLocalPlayer(PlayerManager2 pm)
    {
        if (pm == null || PhotonManager.Instance == null) return false;
        string uname = PhotonManager.Instance.CurrentUsername;
        return !string.IsNullOrEmpty(uname) && pm.username == uname;
    }

    /// <summary>本地玩家按 E：只发服务器，不本地先播</summary>
    public void RequestEvacuation()
    {
        if (evacuationStarted) return;

        HidePopup();

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, PhotonManager.Instance.CurrentUsername);
        PhotonManager.Instance.Peer.OpCustom(
            (byte)OperationCode.SyncEvacuationSuccess,
            data,
            true);
    }

    /// <summary>服务器广播后，所有客户端（含按 E 的那位）执行</summary>
    public void OnSyncEvacuationSuccess()
    {
        if (evacuationStarted) return;
        evacuationStarted = true;

        isLocalInExitArea = false;
        HidePopup();

        // 死者客户端也要能跑协程、播视频、弹胜利
        Time.timeScale = 1f;

        if (GameManager.instance != null)
            GameManager.instance.PrepareForVictoryFlow();

        SpectatorUIManager.Instance?.Hide();

        StartCoroutine(EscapeRocketFlow());
    }
    #endregion

    #region 撤离视频+游戏结束逻辑
    private IEnumerator EscapeRocketFlow()
    {
        _exitFlowRunning = true;
        HidePopup();
        SpectatorUIManager.Instance?.Hide();

        if (escapeVideoPlayer != null)
        {
            escapeVideoPlayer.gameObject.SetActive(true);
            escapeVideoPlayer.Play();
            Debug.Log("开始播放撤离视频");

            bool videoFinish = false;
            OnEscapeVideoFinish = () => videoFinish = true;

            // 关键：加超时，防止死者/观战客户端 loopPointReached 不触发
            float timeout = 15f;
            float elapsed = 0f;
            while (!videoFinish && elapsed < timeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            escapeVideoPlayer.Stop();
            escapeVideoPlayer.gameObject.SetActive(false);
            OnEscapeVideoFinish = null;
        }
        else
        {
            Debug.LogWarning("escapeVideoPlayer 为空，跳过视频直接胜利");
        }

        // 无论视频是否播完，都显示胜利画布
        ShowVictoryForAll(exitSuccessTip);

        _exitFlowRunning = false;
        Debug.Log("撤离流程完成");
    }

    private void ShowVictoryForAll(string tip)
    {
        Time.timeScale = 1f;
        SpectatorUIManager.Instance?.Hide();

        if (GameManager.instance != null)
            GameManager.instance.PrepareForVictoryFlow();

        if (VictoryManager.Instance != null)
        {
            VictoryManager.Instance.ShowVictory(tip);
            return;
        }

        // 场景没挂 VictoryManager 时兜底查找
        var vm = FindObjectOfType<VictoryManager>();
        if (vm != null)
        {
            vm.ShowVictory(tip);
            return;
        }

        Debug.LogWarning("未找到 VictoryManager，使用弹窗代替");
        ShowPopup(tip);
    }
    private void EscapeVideoEnd(VideoPlayer vp)
    {
        OnEscapeVideoFinish?.Invoke();
        vp.loopPointReached -= EscapeVideoEnd;
    }
    #endregion

    #region 通用弹窗接口
    public void ShowPopup(string content)
    {
        if (tipPopup == null || popupText == null)
        {
            Debug.LogError("弹窗/文本组件未赋值！");
            return;
        }
        popupText.text = content;
        tipPopup.SetActive(true);
    }

    public void HidePopup()
    {
        if (tipPopup != null) tipPopup.SetActive(false);
    }
    #endregion
}