using ExitGames.Client.Photon;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>设置面板：退出游戏（供 XLua 调用）</summary>
public static class GameSettingService
{
    const string MainSceneName = "Main";

    /// <summary>当前玩家主动退出：断线 + 通知其他玩家 + 回主菜单</summary>
    public static void RequestExitGame()
    {
        Time.timeScale = 1f;

        PhotonManager pm = PhotonManager.Instance;
        if (pm != null && pm.Peer != null
            && pm.Peer.PeerState == PeerStateValue.Connected)
        {
            // 断开连接后，服务器会向所有人发 SyncExitGame
            pm.Peer.Disconnect();
        }

        // 回主菜单（场景名按你 Build Settings 里的 Main 场景）
        SceneManager.LoadScene(MainSceneName);
    }
}