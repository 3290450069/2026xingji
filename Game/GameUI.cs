using UnityEngine;
using UnityEngine.UI;
using Common;

/// <summary>
/// 全局玩家名字显示脚本（挂载到GlobalCanvas）
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("名字文本框")]
    public Text nameText; // 若用TMP则替换为TextMeshProUGUI

    private void Awake()
    {
        // 确保GlobalCanvas全局唯一且不销毁
        if (FindObjectsOfType<GameUI>().Length > 1)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // 初始化检查
        if (nameText == null)
        {
            nameText = transform.Find("NameText")?.GetComponent<Text>();
            if (nameText == null)
            {
                Debug.LogError("GlobalCanvas下未找到NameText文本框！");
                return;
            }
        }

        // 监听登录成功事件（或直接读取已登录的用户名）
        UpdatePlayerName();
    }

    /// <summary>
    /// 更新显示当前登录玩家的名字
    /// </summary>
    public void UpdatePlayerName()
    {
        if (PhotonManager.instance != null && !string.IsNullOrEmpty(PhotonManager.instance.CurrentUsername))
        {
            nameText.text = $"ID：{PhotonManager.instance.CurrentUsername}";
        }
        else
        {
            nameText.text = "未登录";
        }
    }
}