
using System;

[Serializable]
public class EnemyData
{
    public float x, y, z;       // 位置坐标
    public float rotY;          // Y轴旋转角度
    public float hp;            // 当前血量
    public bool isDead;         // 是否死亡
    public int animState;       // 动画状态编码
}