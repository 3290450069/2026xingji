using System.IO;
using UnityEngine;

public static class AssetBundleBulletLoader
{
    private static AssetBundle bulletBundle;
    private static GameObject cachedPrefab;

    /// <summary>
    /// 从 StreamingAssets/bullet 加载子弹预制体
    /// 包内资源名 = Bullet
    /// </summary>
    public static GameObject LoadBulletPrefab()
    {
      
        if (cachedPrefab != null)
            return cachedPrefab;
        if (cachedPrefab != null)
            AssetBundleVisualLoader.ApplyBlackMaterial(cachedPrefab);
        string bundlePath = Path.Combine(Application.streamingAssetsPath, "bullet");
        if (File.Exists(bundlePath))
        {
            if (bulletBundle == null)
                bulletBundle = AssetBundle.LoadFromFile(bundlePath);

            if (bulletBundle != null)
            {
                cachedPrefab = bulletBundle.LoadAsset<GameObject>("Bullet");
                if (cachedPrefab != null)
                {
                    Debug.Log("[Bullet] 已从 AssetBundle 加载");
                    return cachedPrefab;
                }
            }
        }

        // 兜底：没 AB 时用 Resources
        Debug.LogWarning("[Bullet] AB 加载失败，回退 Resources/Bullet");
        cachedPrefab = Resources.Load<GameObject>("Bullet");
        return cachedPrefab;

    }

    /// <summary>资源更新后调用，强制重新加载</summary>
    public static void Reload()
    {
        cachedPrefab = null;
        if (bulletBundle != null)
        {
            bulletBundle.Unload(true);
            bulletBundle = null;
        }
    }
}