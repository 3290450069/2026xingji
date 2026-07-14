using UnityEngine;
using UnityEngine.UI;

public class SpectatorUIManager : MonoBehaviour
{
    public static SpectatorUIManager Instance;

    [Header("可选：Inspector 拖入")]
    public GameObject panelRoot;
    public Text hintText;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void Show(string message = "您已死亡，当前为队友视角")
    {
        EnsureUI(message);
        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void Hide()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
            return;
        }

        // 兜底：场景里手动搭的 SpectatorHintPanel
        var scenePanel = GameObject.Find("SpectatorHintPanel");
        if (scenePanel != null)
            scenePanel.SetActive(false);
    }
    void EnsureUI(string message)
    {
        if (panelRoot != null)
        {
            if (hintText != null) hintText.text = message;
            return;
        }

        // 运行时创建（也可在场景里手动搭 UI）
        panelRoot = new GameObject("SpectatorHintPanel");
        var canvas = panelRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        panelRoot.AddComponent<GraphicRaycaster>();

        var textGo = new GameObject("HintText");
        textGo.transform.SetParent(panelRoot.transform, false);
        var rect = textGo.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -40);
        rect.sizeDelta = new Vector2(900, 80);

        hintText = textGo.AddComponent<Text>();
        hintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hintText.text = message;
        hintText.fontSize = 36;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.color = new Color(1f, 0.85f, 0.3f, 1f);
    }
}