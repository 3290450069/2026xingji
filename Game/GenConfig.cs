using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using XLua;
using UnityEngine.UI;
public static class GenConfig
{
    [LuaCallCSharp]
    public static List<Type> LuaCallCSharp = new List<Type>()
    {
        typeof(AssetBundleBGMLoader),
        typeof(AssetBundleBulletLoader),
        typeof(AssetBundleVisualLoader),
        typeof(AssetBundleChatLoader),
//typeof(UnityEngine.AudioSource),  
        typeof(UnityEngine.Object),
        typeof(GameObject),
        typeof(Component),
        typeof(MonoBehaviour),
        typeof(Transform),
        typeof(Resources),
        typeof(AudioClip),
        //typeof(AudioSource),
        typeof(Debug),
        typeof(UIManager),
        typeof(VideoPopupMgr),
typeof(UnityEngine.UI.InputField),
typeof(GameUI),
typeof(Common.ReturnCode),
        typeof(UnityEngine.UI.Image),
        typeof(UnityEngine.UI.Text),
        typeof(UnityEngine.UI.Button),
        typeof(UnityEngine.RectTransform),
        typeof(UnityEngine.CanvasGroup),
        typeof(UnityEngine.Vector2),
        typeof(UnityEngine.Color),
        typeof(UnityEngine.Canvas),
        typeof(CanvasScaler),
        typeof(GraphicRaycaster),
typeof(UnityEngine.Font),
typeof(UnityEngine.SceneManagement.SceneManager),
typeof(UnityEngine.Application),
typeof(UnityEngine.WaitUntil),
typeof(UnityEngine.WaitForSeconds),
typeof(UnityEngine.TextAnchor),
typeof(UnityEngine.HorizontalWrapMode),
typeof(UnityEngine.VerticalWrapMode),
typeof(ChatManager),
typeof(FriendItemUI),
typeof(AsyncOperation),
typeof(WaitForEndOfFrame),
typeof(EnemyManager),
typeof(InteractiveMechanism),
typeof(EnemyTypeSetting),
typeof(EnemyAI),
typeof(PhotonManager),
typeof(System.Collections.Generic.List<EnemyAI>),
typeof(MiniMapManager),
typeof(GameManager),
typeof(PlayerManager2),
typeof(PlacementStation),
typeof(ItemPickup),
typeof(ItemData),
typeof(ItemType),
typeof(Mechanism),
typeof(Mathf),
typeof(IReadOnlyDictionary<string, GameObject>),
typeof(QuestProgressManager),
typeof(WorldSyncManager),
typeof(Common.OperationCode),
typeof(Common.ParameterCode),
typeof(System.Collections.Generic.Dictionary<System.Byte, object>),
typeof(PlayerShootFxService),
typeof(Common.ShootData),
typeof(Bullet),
typeof(UnityEngine.Rigidbody),
typeof(UnityEngine.Quaternion),
typeof(FixedTurretEnemyAI),
typeof(EnemyManager2),
typeof(PlayerShootSyncHelper),
typeof(BulletHitFxService),
typeof(MiniMapPlayerDotService),
typeof(EnemyDeathFxService),
typeof(BossRoarFxService),
typeof(GameSettingService),
    };
    [BlackList]
    public static List<List<string>> BlackList = new List<List<string>>()
{

    new List<string>() { "UnityEngine.AudioSource", "PlayOnGamepad" },
    new List<string>() { "UnityEngine.AudioSource", "DisableGamepadOutput" },
    new List<string>() { "UnityEngine.AudioSource", "SetGamepadSpeakerMixLevel" },
    new List<string>() { "UnityEngine.AudioSource", "SetGamepadSpeakerMixLevelDefault" },
    new List<string>() { "UnityEngine.AudioSource", "SetGamepadSpeakerRestrictedAudio" },
    new List<string>() { "UnityEngine.AudioSource", "GamepadSpeakerSupportsOutputType" },
    new List<string>() { "UnityEngine.AudioSource", "gamepadSpeakerOutputType" },


    new List<string>() { "UnityEngine.UI.Text", "OnRebuildRequested" },


    new List<string>() { "UnityEngine.CanvasRenderer", "onRequestRebuild" },
};
    [CSharpCallLua]
    public static List<Type> CSharpCallLua = new List<Type>()
    {
        typeof(Func<bool>),
        typeof(UnityAction),
        typeof(UnityAction<Scene, LoadSceneMode>),
       
    };
}