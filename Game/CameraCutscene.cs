using UnityEngine;
using System.Collections;

public class CameraCutscene : MonoBehaviour
{
    [Header("过场动画参数")]
    public Transform startPoint;
    public Transform endPoint;
    public float moveTime = 4f;

    [Tooltip("过场动画是否自动销毁，false则仅禁用")]
    public bool destroyOnComplete = false;

    [Header("切换目标")]
    public GameObject playerCamera; // 玩家主相机（挂载CamManager的对象）
    public Transform playerTransform; // 玩家对象Transform

    // 全局输入锁定（防止过场时玩家操作）
    private bool isCutscenePlaying = true;
    // 新增：确保脚本启用时立刻禁用玩家相机
    private void OnEnable()
    {
        if (playerCamera != null)
        {
            playerCamera.SetActive(false);
        }
    }

    private void Start()
    {
        // 确保玩家相机初始关闭
        if (playerCamera != null)
        {
            playerCamera.SetActive(false);
        }

        // 锁定玩家输入
        isCutscenePlaying = true;

        StartCoroutine(CameraMoveCutscene());
    }

    private void Update()
    {
        // 过场期间屏蔽所有玩家输入
        if (isCutscenePlaying)
        {
            Input.ResetInputAxes();
        }
    }

    IEnumerator CameraMoveCutscene()
    {
        // 初始化过场相机位置
        transform.SetPositionAndRotation(startPoint.position, startPoint.rotation);

        float time = 0;
        while (time < moveTime)
        {
            time += Time.deltaTime;
            float t = time / moveTime;
            // 平滑插值移动+旋转（改用曲线优化过渡）
            t = Mathf.SmoothStep(0, 1, t);

            transform.position = Vector3.Lerp(startPoint.position, endPoint.position, t);
            transform.rotation = Quaternion.Lerp(startPoint.rotation, endPoint.rotation, t);
            yield return null;
        }

        // 强制设置到终点（避免插值误差）
        transform.SetPositionAndRotation(endPoint.position, endPoint.rotation);

        // 切换到玩家相机
        SwitchToPlayerCamera();
    }

    void SwitchToPlayerCamera()
    {
        // 过场相机禁用/销毁
        if (destroyOnComplete)
        {
            Destroy(gameObject);
        }
        else
        {
            gameObject.SetActive(false);
        }
        // 激活并初始化玩家相机
        if (playerCamera != null)
        {
            playerCamera.SetActive(true);
            // 获取CamManager并绑定玩家
            CamManager camManager = playerCamera.GetComponent<CamManager>();
            if (camManager != null && playerTransform != null)
            {
                camManager.InitPlayer(playerTransform);
            }
            else
            {
                Debug.LogError("CamManager组件缺失或玩家Transform未赋值！");
            }
        }
        else
        {
            Debug.LogError("请在Inspector面板中指定Player Camera对象！");
        }

        // 解锁玩家输入
        isCutscenePlaying = false;
    }

    // 外部获取过场状态（可选）
    public bool IsCutscenePlaying()
    {
        return isCutscenePlaying;
    }
}