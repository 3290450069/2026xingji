using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class PlayerManager2 : MonoBehaviour
{
    [Header("移动设置")]
    [Tooltip("行走速度")] public float walkSpeed = 6f;
    [Tooltip("奔跑速度")] public float runSpeed = 15f;
    [Tooltip("奔跑按键")] public KeyCode runInput = KeyCode.LeftShift;
    private float currentMoveSpeed; // 当前实际移动速度
    private Vector3 moveDir; // 修正拼写错误：moveDic → moveDir

    [Header("跳跃设置")]
    [Tooltip("跳跃力度")] public float jumpForce = 8f;
    [Tooltip("重力值")] public float gravity = -9.8f;
    private Vector3 velocity; // 垂直方向速度（跳跃+重力）
    private bool isJumping = false;
    private bool isInJumpAnimation = false;

    [Header("组件引用")]
    private Animator anim;
    private CharacterController characterController;

    [Header("射击设置")]
    public GameObject bulletPrefab;        // 子弹预制体（在 Inspector 中拖入）
    public Transform shootPoint;           // 枪口/射击点位置（可选，没有则用相机位置）
    public float shootCooldown = 0.2f;     // 射击冷却
    private float lastShootTime = 0f;
    [Header("血量UI")]
    public Image hpFillImage;             // 血条 Image（Filled 类型）
    public float maxHp = 100f;
    public string username;

    public float currentHp = 100f;

    [Header("拾取系统")]
    public GameObject pickUIPanel; // 左下角拾取UI面板（Inspector赋值）
    public Image itemIconImage; // 物品图标显示Image
    public Text itemNameText; // 物品名称显示Text
    private List<ItemData> inventory = new List<ItemData>(); // 玩家背包

    [Header("机关放置系统")]
    public KeyCode placeKey = KeyCode.F; // 放置按键（F键，不与原有E键冲突）
    public float placeRange = 2f;        // 放置交互距离

    [Header("受伤/死亡配置")]
    public AnimatorOverrideController hitOverrideController; // 受伤动画重写器（可选）
    public float hitAnimationDuration = 0.5f; // 受伤动画时长
    private bool isDead = false; // 死亡状态标记
    private RuntimeAnimatorController originalRuntimeController;
    [Header("死亡表现")]
    public float deathHideDelay = 2.5f;   // 与 Animator 里 Die 动画时长一致
    private bool deathSequenceStarted = false;
    public bool IsDead => isDead;
    // 新增：当前手持物品（索引，-1表示无）
    private int currentHeldItemIndex = -1;
    // 新增：最近的可放置台
    private PlacementStation currentNearStation;
    private bool _showingDisc1PlaceTip;
    private const string Disc1PlaceTip = "按F键放置权限卡启动机关";
    // 同步相关
    private Vector3 lastPosition;
    private Vector3 lastRotation;

    private Camera currentActiveCamera;

    private AnimStateData currentAnimState; // 当前动画状态
    private float lastSyncAnimTime;         // 上次同步动画的时间
    private float syncAnimInterval = 0.2f;  // 动画同步间隔（100ms一次）
    private bool canControl = true;

    private void Start()
    {
        // 获取组件（如果Inspector没赋值，自动查找）
        characterController = GetComponent<CharacterController>();
        anim = GetComponent<Animator>();
        // 初始化动画状态数据
        currentAnimState = new AnimStateData();
        lastPosition = transform.position;
        lastSyncAnimTime = Time.time;
        // 初始化同步参数
        InvokeRepeating(nameof(SyncPosition), 1f, 0.2f);
        if (anim != null)
        {
            originalRuntimeController = anim.runtimeAnimatorController;
        }
        // 初始化死亡状态
        isDead = false;
        GameObject abBullet = AssetBundleBulletLoader.LoadBulletPrefab();
        if (abBullet != null)
            bulletPrefab = abBullet;
    }

    private void Update()
    {
        if (!canControl) return;
        DetectPlacementStations();
        UpdateDisc1PlaceTip();   // 新增
        if (isDead || !canControl) return;
        //if (canControl && shootPoint != null && currentActiveCamera != null)
        //{
        //    shootPoint.forward = currentActiveCamera.transform.forward;
        //}
        MoveLogic(); // 移动核心逻辑（包含走/跑区分）
        JumpLogic(); // 跳跃逻辑
        UpdateAnimator(); // 同步动画参数（适配你的IsMoving/IsRunning/Speed）
        // 新增：定时同步动画状态到服务端
        if (Time.time - lastSyncAnimTime >= syncAnimInterval)
        {
            SyncAnimationState();
            lastSyncAnimTime = Time.time;
        }
        if (Input.GetButtonDown("Fire1") && Time.time - lastShootTime >= shootCooldown)
        {
            Shoot();
            lastShootTime = Time.time;
        }
        if (Input.GetKeyDown(KeyCode.K))
        {
            currentHp -= 10;
            // 发给服务器
            Dictionary<byte, object> data = new Dictionary<byte, object>();
            data.Add((byte)ParameterCode.PlayerHPValue, currentHp.ToString());
            PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncHP, data, true);
        }
        //if (hpFillImage != null)
        //    hpFillImage.fillAmount = currentHp / maxHp;
        if (currentHeldItemIndex != -1 && Input.GetKeyDown(placeKey))
        {
            TryPlaceItem();
        }
    }
    private void DetectPlacementStations()
    {
        currentNearStation = null;
        Collider[] cols = Physics.OverlapSphere(transform.position, placeRange);
        foreach (var col in cols)
        {
            PlacementStation station = col.GetComponent<PlacementStation>();
            if (station != null && !station.isActivated)
            {
                currentNearStation = station;
                break;
            }
        }
    }
    // 在 PlayerManager2 类里添加这两个方法
    public void PlayInteractAnimation(string triggerName)
    {
        if (anim != null)
        {
            anim.SetTrigger(triggerName);
        }
    }

    public void StartDisableInput(float duration)
    {
        if (!gameObject.activeInHierarchy || !enabled)
        {
            Debug.LogWarning($"[{name}] Player对象未激活，无法启动禁用输入的协程");
            return;
        }
        StartCoroutine(DisableInputTemporarily(duration));
    }
    // 尝试放置物品
    private void TryPlaceItem()
    {
        Debug.Log($"F键按下：手持索引={currentHeldItemIndex}，附近站台={currentNearStation?.gameObject.name ?? "无"}");

        if (currentNearStation == null || currentHeldItemIndex == -1) return;

        ItemData heldItem = inventory[currentHeldItemIndex];

        // 验证放置台是否接受该物品类型
        if (currentNearStation.acceptItemType == heldItem.itemType)
        {
            // 播放放置动画（复用你原有的Pick动画，可替换为Place）
            if (anim != null)
            {
                anim.SetTrigger("Pick");
                StartCoroutine(DisableInputTemporarily(0.3f));
            }

            // 从背包移除物品
            inventory.RemoveAt(currentHeldItemIndex);
            currentHeldItemIndex = -1;

            // 通知放置台放置成功
            currentNearStation.OnItemPlaced(heldItem);

            // 联机同步：广播物品放置事件
            SyncItemPlacement(currentNearStation.stationId, heldItem.itemName);

            Debug.Log($"成功放置{heldItem.itemName}，触发机关！");
        }
        else
        {
            Debug.Log($"该放置台不接受{heldItem.itemName}！");
        }
    }
    // 联机同步：物品放置事件
    private void SyncItemPlacement(int stationId, string itemName)
    {
        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.StationID, stationId);
        data.Add((byte)ParameterCode.ItemName, itemName);
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.PlaceItem, data, true);
    }

    // 修改原有OnPickItem方法，添加手持逻辑
    public void OnPickItem(ItemData itemData)
    {
        Debug.Log("【OnPickItem】方法被调用了！物品名：" + itemData.itemName);
        // 原有逻辑保持不变
        if (anim != null)
        {
            anim.SetTrigger("Pick");
            StartCoroutine(DisableInputTemporarily(0.5f));
        }
        inventory.Add(itemData);
        UpdatePickUIShow(itemData);

        Debug.Log("【OnPickItem】物品类型：" + itemData.itemType);
        // 新增：自动手持刚拾取的机关类物品
        if (itemData.itemType == ItemType.Key || itemData.itemType == ItemType.Gem)
        {
            currentHeldItemIndex = inventory.Count - 1;
            Debug.Log($"已自动手持{itemData.itemName}，按F键放置");
        }

        // 原有物品效果逻辑保持不变
        if (itemData.itemType == ItemType.MedKit)
        {
            currentHp += 20;
            if (currentHp > maxHp) currentHp = maxHp;
            hpFillImage.fillAmount = currentHp / maxHp;
            SyncMyHP();
        }
        else if (itemData.itemType == ItemType.Ammo)
        {
            Debug.Log($"拾取{itemData.itemName}，子弹+30");
        }
    }
    public void SyncMyHP()
    {
        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, username);
        data.Add((byte)ParameterCode.PlayerHPValue, currentHp.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncHP, data, true);
    }
    public void TakeDamage(float damage, string attackerName)
    {
        if (isDead) return;
        currentHp -= damage;
        if (currentHp < 0) currentHp = 0;

        // 立即更新本地血条
        if (hpFillImage != null)
            hpFillImage.fillAmount = currentHp / maxHp;
        PlayHitAnimation();
        // 同步给服务器（广播给所有人）
        SyncMyHP();

        // 可选：死亡处理
        if (currentHp <= 0)
        {
            Die(attackerName);
            // 例如：禁用 CharacterController，播放死亡动画
            Debug.Log($"{username} 已被 {attackerName} 击杀");
        }
    }
    // 播放受伤动画
    private void PlayHitAnimation()
    {
        if (anim == null) return;

        // 临时禁用移动输入（避免动画被打断）
        StartCoroutine(DisableInputTemporarily(hitAnimationDuration));

        // 触发受伤Trigger（需在Animator中创建"Hit" Trigger）
        anim.SetTrigger("Hit");

        // 可选：使用动画重写器播放指定受伤动画
        if (hitOverrideController != null)
        {
            StartCoroutine(UseHitOverrideTemporarily());
        }

        Debug.Log($"{username} 受到攻击，播放受伤动画");
    }
    // 临时使用受伤动画重写器（可选）
    private IEnumerator UseHitOverrideTemporarily()
    {
        anim.runtimeAnimatorController = hitOverrideController;
        yield return new WaitForSeconds(hitAnimationDuration);
        anim.runtimeAnimatorController = originalRuntimeController;
    }

    // 死亡逻辑
    private void Die(string killerName)
    {
        if (deathSequenceStarted) return;
        deathSequenceStarted = true;

        isDead = true;
        canControl = false;

        if (anim != null)
        {
            anim.SetTrigger("Die");
            anim.applyRootMotion = false;
        }

        if (characterController != null)
            characterController.enabled = false;

        if (hpFillImage != null)
            hpFillImage.transform.parent.gameObject.SetActive(false);

        SyncDeathState(killerName);
        Debug.Log($"{username} 被{killerName}击杀！");

        // 关键：走统一死亡序列，不要在这里 HandlePlayerDeath
        StartCoroutine(DeathSequence());
    }

    // 同步死亡状态到其他客户端
    private void SyncDeathState(string killerName)
    {
        DeathData deathData = new DeathData
        {
            deadUsername = username,
            killerName = killerName
        };

        StringWriter sw = new StringWriter();
        new XmlSerializer(typeof(DeathData)).Serialize(sw, deathData);
        sw.Close();

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.DeathData, sw.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncPlayerDeath, data, true);
    }

    // 处理其他客户端的死亡同步（供GameManager调用）
    public void OnSyncDeath(string killerName)
    {
        if (isDead) return;
        deathSequenceStarted = true;

        isDead = true;
        canControl = false;

        if (anim != null)
        {
            anim.SetTrigger("Die");
            anim.applyRootMotion = false;
        }

        if (characterController != null)
            characterController.enabled = false;

        if (hpFillImage != null)
            hpFillImage.transform.parent.gameObject.SetActive(false);

        Debug.Log($"{username} 被{killerName}击杀（同步）");

        StartCoroutine(DeathSequence());
    }

    public void ApplyDamageFromNetwork(float newHp, string attackerName)
    {
        if (isDead) return;

        float oldHp = currentHp;
        currentHp = Mathf.Clamp(newHp, 0, maxHp);

        if (hpFillImage != null)
            hpFillImage.fillAmount = currentHp / maxHp;

        if (currentHp < oldHp)
            PlayHitAnimation();

        if (currentHp <= 0)
            Die(attackerName);
    }
    // 可选：隐藏死亡玩家
    private void HideDeadPlayer()
    {
        gameObject.SetActive(false);
    }

    private void Shoot()
    {
        if (anim != null)
            anim.SetTrigger("Shoot");

        if (shootPoint == null)
        {
            Debug.LogError("shootPoint未设置，无法射击");
            return;
        }

        Vector3 shootOrigin = shootPoint.position;
        Vector3 shootDir = shootPoint.forward;   // 关键：沿枪口方向

        // 生成子弹（本地）
        GameObject bullet = Instantiate(bulletPrefab, shootOrigin, Quaternion.LookRotation(shootDir));
        Bullet bulletScript = bullet.GetComponent<Bullet>();
        if (bulletScript != null)
        {
            bulletScript.ownerUsername = PhotonManager.instance.CurrentUsername;
            bulletScript.damage = 25f;
        }

        // 广播给其他客户端（方向也是枪口方向）
        ShootData data = new ShootData();
        data.shooterName = PhotonManager.instance.CurrentUsername;
        data.originX = shootOrigin.x;
        data.originY = shootOrigin.y;
        data.originZ = shootOrigin.z;
        data.dirX = shootDir.x;
        data.dirY = shootDir.y;
        data.dirZ = shootDir.z;

        StringWriter sw = new StringWriter();
        XmlSerializer xml = new XmlSerializer(typeof(ShootData));
        xml.Serialize(sw, data);
        sw.Close();

        Dictionary<byte, object> param = new Dictionary<byte, object>();
        param.Add((byte)ParameterCode.ShootData, sw.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncShoot, param, false);
    }
    private IEnumerator DeathSequence()
    {
        // ① 等待死亡动画播完
        yield return new WaitForSeconds(deathHideDelay);

        // ② 所有客户端都隐藏该玩家（解决「队友视角尸体不消失」）
        HidePlayerVisual();

        // ③ 再处理观战 / 全员失败（动画结束后再切视角）
        if (GameManager.instance != null)
            GameManager.instance.HandlePlayerDeath(username);
    }

    /// <summary>
    /// 隐藏死亡玩家：所有客户端都会执行，队友视角里尸体才会消失
    /// </summary>
    private void HidePlayerVisual()
    {
        // 隐藏头顶名字
        Transform nameCanvas = transform.Find("Canvas/Name");
        if (nameCanvas != null)
            nameCanvas.parent.gameObject.SetActive(false);

        // 隐藏模型（保留根物体，避免破坏网络引用）
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.enabled = false;

        foreach (var c in GetComponentsInChildren<Collider>(true))
            c.enabled = false;

        enabled = false;

        // 若希望彻底移除，可改用下面这行（二选一）：
        // gameObject.SetActive(false);
    }
    private void SyncAnimationState()
    {
        // 1. 填充动画数据（和你的Animator参数完全对应）
        currentAnimState.Username = PhotonManager.instance.CurrentUsername;
        currentAnimState.IsMoving = anim.GetBool("IsMoving");
        currentAnimState.IsRunning = anim.GetBool("IsRunning");
        currentAnimState.Speed = anim.GetFloat("Speed");
        // 标记是否刚执行了跳跃，用于触发Jump Trigger
        currentAnimState.TriggerJump = Input.GetButtonDown("Jump") || isJumping;

        // 2. 序列化发送到服务端（和之前一样）
        StringWriter sw = new StringWriter();
        XmlSerializer xmlSerializer = new XmlSerializer(typeof(AnimStateData));
        xmlSerializer.Serialize(sw, currentAnimState);
        sw.Close();

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Vector, sw.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncAnimation, data, false);
    }
    // 移动逻辑：区分走/跑，处理方向和位移
    private void MoveLogic()
    {
        if (currentActiveCamera == null || !currentActiveCamera.gameObject.activeInHierarchy)
        {
            // 找场景中所有激活的相机，取第一个（过场/玩家相机都适用）
            currentActiveCamera = FindObjectOfType<Camera>(includeInactive: false);

            // 兜底：如果还是找不到，直接退出方法，避免报错
            if (currentActiveCamera == null)
            {
                Debug.LogWarning("场景中没有激活的相机，跳过移动逻辑");
                return;
            }
        }
        // 1. 获取输入（水平/垂直轴）
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        bool hasMoveInput = Mathf.Abs(horizontal) > 0.1f || Mathf.Abs(vertical) > 0.1f;

        // 2. 确定当前移动速度（走/跑）
        bool isRunning = Input.GetKey(runInput) && hasMoveInput;
        currentMoveSpeed = isRunning ? runSpeed : walkSpeed;

        // 3. 计算移动方向（跟随相机视角）
        Vector3 camForward = Camera.main.transform.forward;
        Vector3 camRight = Camera.main.transform.right;
        camForward.y = 0; // 忽略垂直方向，避免上坡/下坡影响
        camRight.y = 0;
        camForward.Normalize();
        camRight.Normalize();
        moveDir = (horizontal * camRight + vertical * camForward).normalized;

        // 4. 执行移动
        if (hasMoveInput)
        {
            // 移动角色
            characterController.Move(moveDir * currentMoveSpeed * Time.deltaTime);
            // 旋转角色朝向移动方向（平滑过渡）
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, 10f * Time.deltaTime);
        }
    }

    // 跳跃逻辑：直接触发，无层级检测
    private void JumpLogic()
    {
        // 1. 地面检测：确保角色在地面
        if (characterController.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // 轻微下压力，防止浮空
            isJumping = false;
            isInJumpAnimation = false; // 重置动画状态
        }

        // 2. 跳跃输入：按下空格时，先触发动画，再执行物理（关键！）
        if (Input.GetButtonDown("Jump") && characterController.isGrounded && !isJumping)
        {
            // 先触发动画，再执行物理，这样动画和位移同步
            anim.SetTrigger("Jump");
            // 再执行物理位移
            velocity.y = jumpForce;
            isJumping = true;
            isInJumpAnimation = true; // 标记进入跳跃动画状态

        }

        // 3. 应用重力
        velocity.y += gravity * Time.deltaTime;

        // 4. 应用位移
        characterController.Move(velocity * Time.deltaTime);
    }

    // 动画参数更新：完全适配你的Animator面板（IsMoving/IsRunning/Speed）
    private void UpdateAnimator()
    {
        if (anim == null) return;

        float moveMagnitude = moveDir.magnitude;
        // 跳跃时依然允许移动动画播放，避免动画卡顿
        bool isMoving = moveMagnitude > 0.1f;

        // 基础走/跑动画参数
        anim.SetBool("IsMoving", isMoving);
        anim.SetBool("IsRunning", Input.GetKey(runInput) && isMoving);
        anim.SetFloat("Speed", isMoving ? (Input.GetKey(runInput) ? 2f : 1f) : 0f);

        // 新增：当跳跃动画结束后，重置状态
        if (isInJumpAnimation && anim.GetCurrentAnimatorStateInfo(0).IsName("IdleBreatheUnarmed"))
        {
            isInJumpAnimation = false;
        }
    }

    // 同步逻辑（保留原有功能，无修改）
    private void SyncPosition()
    {
        // 位置同步
        if (Vector3.Distance(lastPosition, transform.position) >= 0.1f)
        {
            lastPosition = transform.position;
            Dictionary<byte, object> data = new Dictionary<byte, object>();
            VectorData pos = new VectorData()
            {
                X = transform.position.x,
                Y = transform.position.y,
                Z = transform.position.z
            };

            StringWriter sw = new StringWriter();
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(VectorData));
            xmlSerializer.Serialize(sw, pos);
            sw.Close();

            data.Add((byte)ParameterCode.Vector, sw.ToString());
            PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncPosition, data, false);
        }

        // 旋转同步
        if (Vector3.Distance(lastRotation, transform.eulerAngles) >= 0.1f)
        {
            lastRotation = transform.eulerAngles;
            Dictionary<byte, object> data = new Dictionary<byte, object>();
            VectorData pos = new VectorData()
            {
                X = transform.eulerAngles.x,
                Y = transform.eulerAngles.y,
                Z = transform.eulerAngles.z
            };

            StringWriter sw = new StringWriter();
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(VectorData));
            xmlSerializer.Serialize(sw, pos);
            sw.Close();

            data.Add((byte)ParameterCode.Vector, sw.ToString());
            PhotonManager.instance.Peer.OpCustom((byte)OperationCode.SyncRotation, data, false);
        }
    }
    // 拾取物品回调（由ItemPickup调用）
    //public void OnPickItem(ItemData itemData)
    //{
    //    // 1. 触发拾取动画（需在Animator中创建"Pick" Trigger）
    //    if (anim != null)
    //    {
    //        anim.SetTrigger("Pick");
    //        // 可选：暂时禁用移动/射击，避免动画中断
    //        StartCoroutine(DisableInputTemporarily(0.5f));
    //    }

    //    // 2. 添加物品到背包
    //    inventory.Add(itemData);

    //    // 3. 更新左下角UI显示
    //    UpdatePickUIShow(itemData);

    //    // 4. 物品效果（示例：医疗包回血）
    //    if (itemData.itemType == ItemType.MedKit)
    //    {
    //        currentHp += 20;
    //        if (currentHp > maxHp) currentHp = maxHp;
    //        hpFillImage.fillAmount = currentHp / maxHp;
    //        SyncMyHP(); // 同步血量
    //    }
    //    else if (itemData.itemType == ItemType.Ammo)
    //    {
    //        // 示例：增加子弹数量（需扩展子弹管理逻辑）
    //        Debug.Log($"拾取{itemData.itemName}，子弹+30");
    //    }
    //}

    // 临时禁用输入（避免拾取动画被打断）
    private IEnumerator DisableInputTemporarily(float duration)
    {
        canControl = false;
        yield return new WaitForSeconds(duration);
        canControl = true;
    }

    // 更新左下角拾取UI
    private void UpdatePickUIShow(ItemData itemData)
    {
        if (pickUIPanel == null || itemIconImage == null || itemNameText == null)
        {
            Debug.LogError("拾取UI组件未赋值");
            return;
        }

        // 显示UI
        pickUIPanel.SetActive(true);
        itemIconImage.sprite = itemData.itemIcon;
        itemNameText.text = $"拾取：{itemData.itemName}";

        // 3秒后自动隐藏UI（可选）
        Invoke(nameof(HidePickUI), 3f);
    }

    // 隐藏拾取UI
    private void HidePickUI()
    {
        if (pickUIPanel != null)
            pickUIPanel.SetActive(false);
    }
    private void UpdateDisc1PlaceTip()
    {
        bool shouldShow = currentNearStation != null
            && !currentNearStation.isActivated
            && IsDisc1Station(currentNearStation)
            && IsHoldingKeyItem();

        if (shouldShow && !_showingDisc1PlaceTip)
        {
            var vpm = GetVideoPopupMgr();
            if (vpm != null)
            {
                vpm.ShowPopup(Disc1PlaceTip);
                _showingDisc1PlaceTip = true;
            }
        }
        else if (!shouldShow && _showingDisc1PlaceTip)
        {
            HideDisc1PlaceTip();
        }
    }

    private void HideDisc1PlaceTip()
    {
        if (!_showingDisc1PlaceTip) return;
        var vpm = GetVideoPopupMgr();
        if (vpm != null) vpm.HidePopup();
        _showingDisc1PlaceTip = false;
    }

    private bool IsHoldingKeyItem()
    {
        if (currentHeldItemIndex < 0 || currentHeldItemIndex >= inventory.Count)
            return false;
        return inventory[currentHeldItemIndex].itemType == ItemType.Key;
    }

    private bool IsDisc1Station(PlacementStation station)
    {
        if (station == null) return false;

        if (station.targetMechanism != null && station.targetMechanism.loadingCanvas != null)
            return station.targetMechanism.loadingCanvas.name == "LoadingCanvas1";

        return station.gameObject.name.Contains("Key1Item")
            || station.gameObject.name.Contains("Disc1");
    }

    private VideoPopupMgr GetVideoPopupMgr()
    {
        return VideoPopupMgr.Instance != null
            ? VideoPopupMgr.Instance
            : FindObjectOfType<VideoPopupMgr>();
    }
}