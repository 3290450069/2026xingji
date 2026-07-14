using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>联机小地图玩家白点（供 XLua 调用）</summary>
public static class MiniMapPlayerDotService
{
    private static readonly Dictionary<string, RectTransform> dots = new Dictionary<string, RectTransform>();
    private static Sprite whiteSprite;

    const float DotSize = 10f;
    const float LocalDotSize = 12f;

    public static void Clear()
    {
        foreach (var kv in dots)
        {
            if (kv.Value != null)
                Object.Destroy(kv.Value.gameObject);
        }
        dots.Clear();
    }

    /// <summary>每帧调用：创建/更新/移除小地图白点</summary>
    public static void Tick()
    {
        MiniMapManager mm = MiniMapManager.Instance;
        GameManager gm = GameManager.instance;
        if (mm == null || gm == null) return;

        if (mm.miniMapCamera == null)
        {
            GameObject camGo = GameObject.FindGameObjectWithTag("MiniMapCamera");
            if (camGo != null)
                mm.miniMapCamera = camGo.GetComponent<Camera>();
        }
        if (mm.miniMapRawImage == null)
            mm.miniMapRawImage = Object.FindObjectOfType<RawImage>();

        if (mm.miniMapCamera == null || mm.miniMapRawImage == null)
            return;

        string localName = PhotonManager.Instance != null
            ? PhotonManager.Instance.CurrentUsername
            : null;

        Rect rawRect = mm.miniMapRawImage.rectTransform.rect;
        HashSet<string> alive = new HashSet<string>();

        foreach (var kv in gm.AllPlayers)
        {
            string userName = kv.Key;
            GameObject go = kv.Value;
            if (go == null || !go.activeInHierarchy) continue;

            alive.Add(userName);
            bool isLocal = !string.IsNullOrEmpty(localName) && userName == localName;
            RectTransform dot = EnsureDot(mm, userName, isLocal);
            UpdateDotPosition(mm, dot, go.transform.position, rawRect);
        }

        // 移除已离开的玩家
        List<string> toRemove = new List<string>();
        foreach (var userName in dots.Keys)
        {
            if (!alive.Contains(userName))
                toRemove.Add(userName);
        }
        foreach (var userName in toRemove)
            RemoveDot(userName);
    }

    private static RectTransform EnsureDot(MiniMapManager mm, string userName, bool isLocal)
    {
        if (dots.TryGetValue(userName, out RectTransform rt) && rt != null)
            return rt;

        GameObject go = new GameObject("PlayerDot_" + userName);
        go.transform.SetParent(mm.miniMapRawImage.transform, false);

        rt = go.AddComponent<RectTransform>();
        float size = isLocal ? LocalDotSize : DotSize;
        rt.sizeDelta = new Vector2(size, size);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);

        Image img = go.AddComponent<Image>();
        img.sprite = GetWhiteSprite();
        img.raycastTarget = false;
        // 其他玩家：白点；自己：蓝点
        img.color = isLocal ? new Color(0.3f, 0.7f, 1f, 1f) : Color.white;

        dots[userName] = rt;
        return rt;
    }

    private static void UpdateDotPosition(MiniMapManager mm, RectTransform dot, Vector3 worldPos, Rect rawRect)
    {
        Vector3 vp = mm.miniMapCamera.WorldToViewportPoint(worldPos);
        if (vp.z < 0)
        {
            dot.gameObject.SetActive(false);
            return;
        }
        dot.gameObject.SetActive(true);

        float x = Mathf.Clamp01(vp.x);
        float y = Mathf.Clamp01(vp.y);
        float localX = (x - 0.5f) * rawRect.width;
        float localY = (y - 0.5f) * rawRect.height;
        localX = Mathf.Clamp(localX, -rawRect.width * 0.5f, rawRect.width * 0.5f);
        localY = Mathf.Clamp(localY, -rawRect.height * 0.5f, rawRect.height * 0.5f);
        dot.anchoredPosition = new Vector2(localX, localY);
    }

    private static void RemoveDot(string userName)
    {
        if (dots.TryGetValue(userName, out RectTransform rt))
        {
            if (rt != null)
                Object.Destroy(rt.gameObject);
            dots.Remove(userName);
        }
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite != null) return whiteSprite;

        Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        Color[] cols = new Color[64];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        whiteSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
        return whiteSprite;
    }
}