using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 任务进度空壳：具体逻辑由 XLua 热更注入。
/// </summary>
public class QuestProgressManager : MonoBehaviour
{
    public static QuestProgressManager Instance;

    [Header("任务 UI（可不填，Lua 可动态创建）")]
    public GameObject taskPanel;
    public Text taskTitleText;
    public Text taskDescText;

    /// <summary>当前任务步 1~5，Lua 读写</summary>
    public int currentStep = 1;

    public const int MaxStep = 5;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start() { }

    /// <summary>服务器广播后，全员同步进度（Lua 热更实现）</summary>
    public void ApplySyncedStep(int step) { }

    /// <summary>本地检测到当前步完成，请求服务器推进（Lua 热更实现）</summary>
    public void TryRequestAdvance() { }

    /// <summary>刷新任务面板（Lua 热更实现）</summary>
    public void RefreshTaskUI() { }

    /// <summary>当前步骤对应场景目标名，供小地图指引（Lua 热更实现）</summary>
    public string GetCurrentTargetName()
    {
        return "Key1";
    }
}