using UnityEngine;
using UnityEngine.UI;

public class Crosshair : MonoBehaviour
{
    [Header("准星设置")]
    public Image crosshairImage; // 准星图片
    public static Crosshair instance;

    private void Awake()
    {
        // 单例确保准星全局唯一
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // 确保准星默认显示
        if (crosshairImage != null)
            crosshairImage.enabled = true;
    }

    // 可选：准星显隐控制
    public void SetCrosshairActive(bool isActive)
    {
        if (crosshairImage != null)
            crosshairImage.enabled = isActive;
    }
}