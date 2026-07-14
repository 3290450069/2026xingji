using System;
using System.Collections;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>后台版本检测 + MD5 校验（失败不影响游戏）</summary>
public class VersionCheckService : MonoBehaviour
{
    public static VersionCheckService Instance { get; private set; }

    [Header("服务器 version.json 地址")]
    public string versionUrl = "http://localhost/AssetBundles/version.json";

    [Header("可选：Lua 更新地址前缀")]
    public string downloadBaseUrl = "http://localhost/AssetBundles/";

    [Header("Lua 下载后保存路径")]
    public string luaSavePath = @"D:\HotFix\shoot.lua.txt";

    [Header("检测超时(秒)")]
    public int timeoutSeconds = 5;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        StartCoroutine(CheckInBackground());
    }

    /// <summary>可在进 Game 场景、完成任务后手动再调</summary>
    public void CheckLater()
    {
        StartCoroutine(CheckInBackground());
    }

    IEnumerator CheckInBackground()
    {
        using (var req = UnityWebRequest.Get(versionUrl))
        {
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[Version] 跳过检测(网络): " + req.error);
                yield break;
            }

            VersionManifest remote = null;
            try
            {
                remote = JsonUtility.FromJson<VersionManifest>(req.downloadHandler.text);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Version] 跳过检测(JSON): " + e.Message);
                yield break;
            }

            if (remote?.items == null) yield break;

            foreach (var item in remote.items)
            {
                if (string.IsNullOrEmpty(item.name)) continue;

                // AB：只告警，不下载、不替换
                if (item.name != "Shoot.lua.txt")
                {
                    CheckAbWarningOnly(item);
                    continue;
                }

                // Lua：可选更新（MD5 通过才写入）
                yield return TryUpdateLua(item);
            }
        }
    }

    void CheckAbWarningOnly(VersionItem remote)
    {
        string localPath = Path.Combine(Application.streamingAssetsPath, remote.name);
        if (!File.Exists(localPath))
        {
            Debug.LogWarning($"[Version] AB 缺失: {remote.name}，请更新 StreamingAssets");
            return;
        }

        string localMd5 = CalcMd5(localPath);
        if (!string.Equals(localMd5, remote.md5, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning(
                $"[Version] AB 版本过期: {remote.name}\n" +
                $"  本地 MD5: {localMd5}\n" +
                $"  服务器:   {remote.md5} (ver={remote.version})\n" +
                $"  → 请重新打包并复制到 StreamingAssets（游戏仍用本地旧包）");
        }
        else
        {
            Debug.Log($"[Version] AB 一致: {remote.name}");
        }
    }

    IEnumerator TryUpdateLua(VersionItem remote)
    {
        string localPath = luaSavePath;
        if (File.Exists(localPath))
        {
            string localMd5 = CalcMd5(localPath);
            if (string.Equals(localMd5, remote.md5, StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("[Version] Lua 已是最新");
                yield break;
            }
        }

        string url = downloadBaseUrl + remote.name;
        using (var req = UnityWebRequest.Get(url))
        {
            req.timeout = timeoutSeconds;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[Version] Lua 下载失败，沿用旧脚本: " + req.error);
                yield break;
            }

            byte[] bytes = req.downloadHandler.data;
            string downloadedMd5 = CalcMd5(bytes);
            if (!string.Equals(downloadedMd5, remote.md5, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError(
                    $"[Version] Lua MD5 校验失败，拒绝写入\n" +
                    $"  期望: {remote.md5}\n  实际: {downloadedMd5}");
                yield break;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(localPath));
            File.WriteAllBytes(localPath, bytes);
            Debug.Log("[Version] Lua 已更新并通过 MD5 校验: " + localPath);
        }
    }

    static string CalcMd5(string path)
    {
        return CalcMd5(File.ReadAllBytes(path));
    }

    static string CalcMd5(byte[] data)
    {
        using (var md5 = MD5.Create())
        {
            byte[] hash = md5.ComputeHash(data);
            var sb = new StringBuilder(32);
            foreach (byte b in hash) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }
    }

    [Serializable]
    public class VersionManifest
    {
        public string buildTime;
        public VersionItem[] items;
    }

    [Serializable]
    public class VersionItem
    {
        public string name;
        public string version;
        public string md5;
        public long size;
    }
}