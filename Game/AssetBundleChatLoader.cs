using System.IO;
using UnityEngine;

public static class AssetBundleChatLoader
{
    private static AssetBundle chatBundle;
    private static GameObject cachedPrefab;

    /// <summary>
    /// 从 StreamingAssets/chatmsg 加载聊天消息预制体
    /// 包内资源名 = ChatMsgPrefab
    /// </summary>
    public static GameObject LoadChatMsgPrefab()
    {
        if (cachedPrefab != null)
            return cachedPrefab;

        string bundlePath = Path.Combine(Application.streamingAssetsPath, "chatmsg");
        if (File.Exists(bundlePath))
        {
            if (chatBundle == null)
                chatBundle = AssetBundle.LoadFromFile(bundlePath);

            if (chatBundle != null)
            {
                cachedPrefab = chatBundle.LoadAsset<GameObject>("ChatMsgPrefab");
                if (cachedPrefab != null)
                {
                    Debug.Log("[Chat] 已从 AssetBundle 加载 ChatMsgPrefab");
                    return cachedPrefab;
                }
            }
        }

        Debug.LogWarning("[Chat] AB 加载失败，回退 Resources/ChatMsgPrefab");
        cachedPrefab = Resources.Load<GameObject>("ChatMsgPrefab");
        return cachedPrefab;
    }

    public static void Reload()
    {
        cachedPrefab = null;
        if (chatBundle != null)
        {
            chatBundle.Unload(true);
            chatBundle = null;
        }
    }
}