using System;
using System.Collections.Generic;
using XLua;

public static class HotfixCfg
{
    [Hotfix]
    public static List<Type> by_field = new List<Type>()
    {
         typeof(GameManager),   // 游戏场景开始时播放 BGM
         typeof(VideoPopupMgr),
         typeof(UIManager),
         typeof(ChatManager),
         typeof(FriendItemUI),
                  typeof(EnemyManager),
         typeof(InteractiveMechanism),
         typeof(MiniMapManager),
typeof(PlayerManager2),
typeof(PlacementStation),
typeof(ItemPickup),
typeof(QuestProgressManager),
typeof(WorldSyncManager),   // 用于挂钩小游戏/电力系统同步
typeof(Bullet),
typeof(EnemyAI),
typeof(FixedTurretEnemyAI),
    };
}