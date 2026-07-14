using System.Collections.Generic;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class InteractiveMechanism : MonoBehaviour
{
    [Header("旋转设置")]
    public float targetRotateX = -30f;
    public float rotateSpeed = 4f;

    [Header("音效 & 特效")]
    public AudioClip activateAudio;
    public GameObject effectPrefab;
    public Transform effectSpawnPoint;

    [Header("加载画布设置")]
    public GameObject loadCanvas; // 加载进度画布
    public Image progressBar;     // Filled类型的进度条Image
    public float loadDuration = 2f; // 加载总时长（秒）

    [HideInInspector] public bool isActivated = false;
    private bool _isRotatingComplete = false; // 旋转是否完成
    private bool _isLoading = false;          // 是否正在加载
    private float _loadTimer = 0f;            // 加载计时器

    private AudioSource _audioSource;
    private Quaternion _originRot;
    private Quaternion _targetRot;

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
        _originRot = transform.rotation;
        _targetRot = Quaternion.Euler(targetRotateX, transform.eulerAngles.y, transform.eulerAngles.z);
        // 初始化加载画布状态
        if (loadCanvas != null)
        {
            loadCanvas.SetActive(false);
        }
        // 初始化进度条
        if (progressBar != null)
        {
            progressBar.fillAmount = 0;
            // 确保进度条是Filled类型（防止配置错误）
            progressBar.type = Image.Type.Filled;
            progressBar.fillMethod = Image.FillMethod.Horizontal; // 水平填充，可根据需求修改
        }
    }

    public void ActivateMechanism()
    {
        if (isActivated) return;
        isActivated = true;

       // 播放音效
        if (activateAudio != null)
        {
            _audioSource.PlayOneShot(activateAudio);
        }

        // 生成特效
        if (effectPrefab != null && effectSpawnPoint != null)
        {
            Instantiate(effectPrefab, effectSpawnPoint.position, effectSpawnPoint.rotation);
        }
    }

    private void Update()
    {
        if (isActivated && !_isRotatingComplete)
        {
            transform.rotation = Quaternion.Lerp(transform.rotation, _targetRot, rotateSpeed * Time.deltaTime);
            // 检测旋转是否完成（使用四元数近似相等判断，避免浮点精度问题）
            if (Quaternion.Angle(transform.rotation, _targetRot) < 0.1f)
            {
                transform.rotation = _targetRot; // 强制设置为目标旋转，避免微小偏差
                _isRotatingComplete = true;
                Debug.Log("机关旋转完成，准备弹出加载画布");
                StartLoadProgress(); // 旋转完成后启动加载进度
            }
        }
        // 加载进度逻辑
        if (_isLoading)
        {
            _loadTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(_loadTimer / loadDuration);
            if (progressBar != null)
            {
                progressBar.fillAmount = progress;
            }

            // 加载完成
            if (progress >= 1f)
            {
                _isLoading = false;
                if (loadCanvas != null)
                {
                    loadCanvas.SetActive(false);
                    Debug.Log("加载完成，关闭画布");
                }
                // 加载完成后的额外逻辑可在此扩展
                OnLoadComplete();
            }
        }
    }
    private void StartLoadProgress()
    {
        if (loadCanvas != null)
        {
            loadCanvas.SetActive(true);
        }
        _loadTimer = 0f;
        _isLoading = true;
        if (progressBar != null)
        {
            progressBar.fillAmount = 0;
        }
    }

    /// <summary>
    /// 加载完成后的回调（可扩展）
    /// </summary>
    private void OnLoadComplete()
    {
        Debug.Log("LoadingCanvas2 加载完成");

        if (loadCanvas != null && loadCanvas.name == "LoadingCanvas2")
        {
            if (BossPhaseManager.Instance != null)
                BossPhaseManager.Instance.OnLoadingCanvas2Complete();
        }
    }
    public void ResetMechanism()
    {
        isActivated = false;
        _isRotatingComplete = false;
        _isLoading = false;
        _loadTimer = 0f;
        transform.rotation = _originRot;

        if (loadCanvas != null)
            loadCanvas.SetActive(false);
        if (progressBar != null)
            progressBar.fillAmount = 0;
    }
}