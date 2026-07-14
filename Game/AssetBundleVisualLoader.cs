using System.IO;
using UnityEngine;

public static class AssetBundleVisualLoader
{
    private static AssetBundle arrowBundle;
    private static GameObject cachedArrowPrefab;

    private static AssetBundle blackBundle;
    private static Material cachedBlackMat;

    // ========== 小地图箭头预制体 ==========
    public static GameObject LoadPlayerArrowPrefab()
    {
        if (cachedArrowPrefab != null)
            return cachedArrowPrefab;

        string path = Path.Combine(Application.streamingAssetsPath, "playerarrow");
        if (File.Exists(path))
        {
            if (arrowBundle == null)
                arrowBundle = AssetBundle.LoadFromFile(path);

            if (arrowBundle != null)
            {
                cachedArrowPrefab = arrowBundle.LoadAsset<GameObject>("PlayerArrow");
                if (cachedArrowPrefab != null)
                {
                    Debug.Log("[Visual] PlayerArrow 已从 AB 加载");
                    return cachedArrowPrefab;
                }
            }
        }

        Debug.LogWarning("[Visual] PlayerArrow AB 失败，回退 Resources");
        cachedArrowPrefab = Resources.Load<GameObject>("PlayerArrow");
        return cachedArrowPrefab;
    }

    // ========== Black 材质 ==========
    public static Material LoadBlackMaterial()
    {
        if (cachedBlackMat != null)
            return cachedBlackMat;

        string path = Path.Combine(Application.streamingAssetsPath, "black");
        if (File.Exists(path))
        {
            if (blackBundle == null)
                blackBundle = AssetBundle.LoadFromFile(path);

            if (blackBundle != null)
            {
                cachedBlackMat = blackBundle.LoadAsset<Material>("Black");
                if (cachedBlackMat != null)
                {
                    Debug.Log("[Visual] Black 材质已从 AB 加载");
                    return cachedBlackMat;
                }
            }
        }

        Debug.LogWarning("[Visual] Black AB 失败，回退 Resources");
        cachedBlackMat = Resources.Load<Material>("Material/Black");
        return cachedBlackMat;
    }

    /// <summary>给子弹等物体换上 AB 里的 Black 材质</summary>
    public static void ApplyBlackMaterial(GameObject go)
    {
        if (go == null) return;
        Material mat = LoadBlackMaterial();
        if (mat == null) return;

        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
            r.material = mat;
    }

    /// <summary>换箭头预制体并重建小地图箭头</summary>
    public static void RefreshPlayerArrows()
    {
        MiniMapManager mm = MiniMapManager.Instance;
        if (mm == null) return;

        GameObject prefab = LoadPlayerArrowPrefab();
        if (prefab != null)
            mm.arrowPrefab = prefab;

        mm.ClearAllArrow();

        GameManager gm = GameManager.instance;
        if (gm == null) return;

        foreach (var kv in gm.AllPlayers)
            mm.AddPlayerArrow(kv.Key);

        Debug.Log("[Visual] 小地图箭头已刷新");
    }

    public static void ReloadAll()
    {
        cachedArrowPrefab = null;
        cachedBlackMat = null;

        if (arrowBundle != null) { arrowBundle.Unload(true); arrowBundle = null; }
        if (blackBundle != null) { blackBundle.Unload(true); blackBundle = null; }
    }
}