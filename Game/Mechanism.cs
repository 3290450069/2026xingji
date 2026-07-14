using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class Mechanism : MonoBehaviour
{
    [Header("旋转配置")]
    public float rotateDuration = 2f; // 旋转总时长
    public Vector3 rotateAxis = Vector3.up; // 旋转轴（默认Y轴）
    public float targetAngle = 90f; // 目标旋转角度

    [Header("特效配置")]
    public ParticleSystem activateEffect; // 机关激活特效
    public AudioClip activateSound; // 机关激活音效
    public float effectDelay = 0.5f; // 特效延迟播放时间

    [Header("加载画布设置")]
    public Canvas loadingCanvas; // 加载进度画布
    public Image loadingProgressBar; // 进度条Image(Filled类型)
    public float loadingDuration = 3f; // 加载总时长

    private bool isActivated = false;
    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        // 初始化加载画布状态
        if (loadingCanvas != null)
        {
            loadingCanvas.enabled = false; // 默认隐藏加载画布
        }
        if (loadingProgressBar != null)
        {
            loadingProgressBar.fillAmount = 0; // 进度条初始值为0
        }
    }

    // 激活机关
    public void Activate()
    {
        if (isActivated) return;
        isActivated = true;

        StartCoroutine(RotateMechanism());
        StartCoroutine(PlayEffectsDelayed());
    }

    // 平滑旋转协程
    private IEnumerator RotateMechanism()
    {
        Quaternion startRot = transform.rotation;
        Quaternion endRot = startRot * Quaternion.Euler(rotateAxis * targetAngle);
        float elapsed = 0f;

        while (elapsed < rotateDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / rotateDuration;
            t = Mathf.SmoothStep(0f, 1f, t); // 平滑插值
            transform.rotation = Quaternion.Lerp(startRot, endRot, t);
            yield return null;
        }

        // 强制设置到最终角度
        transform.rotation = endRot;
        Debug.Log("机关旋转完成！");
        // 旋转完成后启动加载进度流程
        if (loadingCanvas != null && loadingProgressBar != null)
        {
            StartCoroutine(ShowLoadingProgress());
        }
        else
        {
            Debug.LogWarning("未设置加载画布或进度条Image");
        }
    }

    // 延迟播放特效和音效
    private IEnumerator PlayEffectsDelayed()
    {
        yield return new WaitForSeconds(effectDelay);

        if (activateEffect != null)
        {
            activateEffect.Play();
        }

        if (activateSound != null)
        {
            audioSource.PlayOneShot(activateSound);
        }
    }
    private IEnumerator ShowLoadingProgress()
    {
        // 显示加载画布
        loadingCanvas.enabled = true;
        float elapsed = 0f;
        loadingProgressBar.fillAmount = 0;

        // 进度条填充动画
        while (elapsed < loadingDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / loadingDuration;
            // 平滑的进度条动画
            loadingProgressBar.fillAmount = Mathf.SmoothStep(0f, 1f, progress);
            yield return null;
        }

        // 强制设置进度条为100%
        loadingProgressBar.fillAmount = 1f;
        Debug.Log("加载完成");

        // 加载完成后隐藏画布
        yield return new WaitForSeconds(0.5f); // 短暂停留显示100%进度
        loadingCanvas.enabled = false;
    }
    // 重置机关（可选）
    public void ResetMechanism()
    {
        isActivated = false;
        transform.rotation = Quaternion.identity;
    }
}