using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class VictoryManager : MonoBehaviour
{
    public static VictoryManager Instance;

    [Header("Inspector 拖入（可选）")]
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

    public void ShowVictory(string message = "撤离成功！任务完成。")
    {
        if (shown) return;
        shown = true;

        Time.timeScale = 1f;   // 先恢复，再暂停（避免死者 timeScale 异常）

        SpectatorUIManager.Instance?.Hide();
        if (GameManager.instance != null)
            GameManager.instance.PrepareForVictoryFlow();

        EnsureRuntimeUI(message);

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);

            // 确保盖住观战 UI（SpectatorHintPanel sortingOrder=500）
            var canvas = panelRoot.GetComponent<Canvas>();
            if (canvas != null)
                canvas.sortingOrder = 2000;
        }

        if (GameManager.instance?.localPlayerManager != null)
            GameManager.instance.localPlayerManager.enabled = false;

        var cam = Camera.main?.GetComponent<CamManager>();
        if (cam != null) cam.SetFollowEnabled(false);

        Time.timeScale = 0f;
    }

    void EnsureRuntimeUI(string message)
    {
        if (panelRoot != null)
        {
            if (titleText != null) titleText.text = message;
            return;
        }

        // 没拖 UI 时动态创建
        panelRoot = new GameObject("VictoryPanel");
        var canvas = panelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        panelRoot.AddComponent<GraphicRaycaster>();

        var bg = new GameObject("Bg");
        bg.transform.SetParent(panelRoot.transform, false);
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0, 0, 0, 0.85f);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        var textGo = new GameObject("Title");
        textGo.transform.SetParent(panelRoot.transform, false);
        titleText = textGo.AddComponent<Text>();
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 48;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        titleText.text = message;
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0.1f, 0.4f);
        textRt.anchorMax = new Vector2(0.9f, 0.7f);
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        restartBtn = CreateButton(panelRoot.transform, "RestartBtn", "重新开始", new Vector2(-200, -120), OnRestart);
        exitBtn = CreateButton(panelRoot.transform, "ExitBtn", "退出游戏", new Vector2(200, -120), OnExit);
    }

    Button CreateButton(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.2f, 0.2f, 1f);
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(260, 70);
        rt.anchoredPosition = pos;

        var btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        var txtGo = new GameObject("Text");
        txtGo.transform.SetParent(go.transform, false);
        var txt = txtGo.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 28;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.text = label;
        var txtRt = txt.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        return btn;
    }

    void OnRestart()
    {
        Time.timeScale = 1f;
        shown = false;
        SceneManager.LoadScene(1);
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