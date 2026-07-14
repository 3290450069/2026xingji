using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CamManager : MonoBehaviour
{
    private Transform player;
    //定义鼠标灵敏度的变量
    [SerializeField]
    [Header("鼠标灵敏度")]
    private float mouseSensitivity = 10f;
    //左右旋转的轴
    private float rotationY = 0;
    //上下翻转的轴
    private float rotationX = 10f;

    //偏移量
    [SerializeField]
    private float distance = 3f;
    [SerializeField]
    private float height = 0.5f;

    public bool followEnabled = true;
    public void InitPlayer(Transform player)
    {
        this.player = player;
    }

    public void SetFollowEnabled(bool enabled)
    {
        followEnabled = enabled;
    }
    private void LateUpdate()
    {
        if (!followEnabled || player == null) return;

        //获得鼠标移动输入的轴值
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        //左右旋转
        rotationY += mouseX;
        //上下翻转  限制翻转的角度
        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, -30, 70);
        //计算相机和玩家的偏移量
        Quaternion rotation = Quaternion.Euler(rotationX, rotationY, 0);
        Vector3 offset = rotation * new Vector3(0, 0, -distance);
        transform.position = player.position + offset + height * Vector3.up;
        //相机始终看下玩家
        transform.LookAt(player.position + 2f * Vector3.up + Vector3.right * 0.1f);
    }

}