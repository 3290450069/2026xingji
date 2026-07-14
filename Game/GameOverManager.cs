using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance;

    [Header("可选：Inspector 拖入")]
    public GameObject panelRoot;
    public Text titleText;
    public Button restartBtn;
    public Button exitBtn;

    private bool shown;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (panelRoot != null) panelRoot.SetActive(false);
        BindButtons();
    }

    void BindButtons()
    {
        if (restartBtn != null)
            restartBtn.onClick.AddListener(OnRestart);
        if (exitBtn != null)
            exitBtn.onClick.AddListener(OnExit);
    }

    public void ShowGameOver(string message = "任务失败")
    {
        if (shown) return;
        shown = true;

        EnsureRuntimeUI(message);
        if (panelRoot != null) panelRoot.SetActive(true);

        // 禁止操作
        if (GameManager.instance?.localPlayerManager != null)
            GameManager.instance.localPlayerManager.enabled = false;

        var cam = Camera.main?.GetComponent<CamManager>();
        if (cam != null) cam.SetFollowEnabled(false);

        Time.timeScale = 0f; // 可选：暂停游戏
    }

    void EnsureRuntimeUI(string message)
    {
        if (panelRoot != null)
        {
            if (titleText != null) titleText.text = message;
            return;
        }

        // 没拖 UI 时动态创建（结构与 Settlement 类似）
        panelRoot = new GameObject("GameOverPanel");
        var canvas = panelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        panelRoot.AddComponent<GraphicRaycaster>();

        // 遮罩 + 文字 + 两个按钮（略，按 Settlement 样式建即可）
        // titleText.text = message
        // restartBtn / exitBtn 绑定 OnRestart / OnExit
    }

    void OnRestart()
    {
        Time.timeScale = 1f;
        shown = false;
        SceneManager.LoadScene(1); // 与 UIManager / Settlement 一致，重载 Game 场景
    }

    void OnExit()
    {
        Time.timeScale = 1f;
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}