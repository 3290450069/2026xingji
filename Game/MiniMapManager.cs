using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Common;

public class MiniMapManager : MonoBehaviour
{
    public static MiniMapManager Instance;

    public Camera miniMapCamera;
    public RawImage miniMapRawImage;
    public GameObject arrowPrefab;

    private Dictionary<string, ArrowData> playerArrowDict = new Dictionary<string, ArrowData>();

    private struct ArrowData
    {
        public RectTransform arrowRect;
        public Vector3 worldPos;
        public Vector3 worldEuler;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(RebuildArrowsAfterLoad());
    }

    private IEnumerator RebuildArrowsAfterLoad()
    {
        yield return null; // 等待一帧，确保新场景的 UI 初始化
        ClearAllArrow();
        // 重新获取 GameManager（新场景的实例）
        GameManager gm = GameManager.instance;
        if (gm == null) gm = FindObjectOfType<GameManager>();
        if (gm != null)
        {
            foreach (var kv in gm.AllPlayers)
            {
                AddPlayerArrow(kv.Key);
            }
        }
    }

    private void Update()
    {
        // 动态查找相机和 RawImage
        if (miniMapCamera == null)
            miniMapCamera = GameObject.FindGameObjectWithTag("MiniMapCamera")?.GetComponent<Camera>();
        if (miniMapRawImage == null)
            miniMapRawImage = FindObjectOfType<RawImage>();

        if (miniMapCamera == null || miniMapRawImage == null)
            return;

        RefreshAllArrows();
    }

    public void AddPlayerArrow(string userName)
    {
        if (string.IsNullOrEmpty(userName)) return;
        if (playerArrowDict.ContainsKey(userName)) return;

        if (miniMapRawImage == null)
        {
            Debug.LogError($"无法添加箭头 {userName}：RawImage 未找到");
            return;
        }

        GameObject arrowObj = Instantiate(arrowPrefab, miniMapRawImage.transform);
        arrowObj.name = $"Arrow_{userName}";
        RectTransform rect = arrowObj.GetComponent<RectTransform>();

        Image img = arrowObj.GetComponent<Image>();
        if (PhotonManager.Instance != null)
            img.color = userName == PhotonManager.Instance.CurrentUsername ? Color.blue : Color.white;

        playerArrowDict[userName] = new ArrowData
        {
            arrowRect = rect,
            worldPos = Vector3.zero,
            worldEuler = Vector3.zero
        };
        Debug.Log($"[小地图] 添加箭头：{userName}");
    }

    public void RemovePlayerArrow(string userName)
    {
        if (playerArrowDict.TryGetValue(userName, out ArrowData data))
        {
            if (data.arrowRect != null)
                Destroy(data.arrowRect.gameObject);
            playerArrowDict.Remove(userName);
        }
    }

    public void SetPlayerWorldData(string userName, Vector3 worldPos, Vector3 worldEuler)
    {
        if (playerArrowDict.TryGetValue(userName, out ArrowData data))
        {
            data.worldPos = worldPos;
            data.worldEuler = worldEuler;
            playerArrowDict[userName] = data;
            // 可选：加日志确认更新
            // Debug.Log($"[小地图] 更新 {userName} 位置: {worldPos}");
        }
        else
        {
            Debug.LogWarning($"[小地图] 未找到 {userName} 的箭头，无法更新位置");
        }
    }

    public void ClearAllArrow()
    {
        foreach (var kv in playerArrowDict)
        {
            if (kv.Value.arrowRect != null)
                Destroy(kv.Value.arrowRect.gameObject);
        }
        playerArrowDict.Clear();
    }

    private void RefreshAllArrows()
    {
        if (miniMapCamera == null || miniMapRawImage == null) return;

        Rect rawRect = miniMapRawImage.rectTransform.rect;
        foreach (var kv in playerArrowDict)
        {
            ArrowData data = kv.Value;
            if (data.arrowRect == null) continue;

            Vector3 worldPos = data.worldPos;
            if (worldPos == Vector3.zero) continue;

            Vector3 viewportPos = miniMapCamera.WorldToViewportPoint(worldPos);
            viewportPos.x = Mathf.Clamp01(viewportPos.x);
            viewportPos.y = Mathf.Clamp01(viewportPos.y);

            float localX = (viewportPos.x - 0.5f) * rawRect.width;
            float localY = (viewportPos.y - 0.5f) * rawRect.height;

            // 边界限制
            localX = Mathf.Clamp(localX, -rawRect.width * 0.5f, rawRect.width * 0.5f);
            localY = Mathf.Clamp(localY, -rawRect.height * 0.5f, rawRect.height * 0.5f);

            data.arrowRect.anchoredPosition = new Vector2(localX, localY);
            data.arrowRect.localEulerAngles = new Vector3(0, 0, data.worldEuler.y);
        }
    }
}