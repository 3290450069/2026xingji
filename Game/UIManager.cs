using Common;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    // --- 面板引用 ---
    private Transform startPanel;
    private Transform loginPanel;
    private Transform registerPanel;
    private Transform loadingPanel;
    private Transform changePwdPanel; // 新增
    private Transform deletePanel;     // 新增

    // --- 输入框引用 ---
    private InputField loginUsernameIF;
    private InputField loginPasswordIF;
    private InputField registerUsernameIF;
    private InputField registerPasswordIF;
    private InputField oldPwdIF;       // 新增
    private InputField newPwdIF;       // 新增

    // --- 按钮引用 ---
    private Button startBtn;
    private Button loginBtn;
    private Button loginToRegisterBtn;
    private Button registerBtn;
    private Button registerReturnBtn;
    private Button enterGameBtn;
    private Button changePwdBtn;        // 新增
    private Button deleteBtn;          // 新增
    private Button changePwdConfirmBtn;// 新增
    private Button changePwdCancelBtn; // 新增
    private Button deleteConfirmBtn;   // 新增
    private Button deleteCancelBtn;    // 新增

    // --- 其他UI元素 ---
    private Image fillImg;
    private Text tipsText;

    // --- 加载进度控制 ---
    private float timer = 0;
    private readonly float allTime = 1f;

    private void Start()
    {
        // 1. 绑定所有面板
        startPanel = transform.Find("StartPanel");
        loginPanel = transform.Find("LoginPanel");
        registerPanel = transform.Find("RegisterPanel");
        loadingPanel = transform.Find("LoadingPanel");
        changePwdPanel = transform.Find("ChangePwdPanel"); // 新增
        deletePanel = transform.Find("DeletePanel");         // 新增
        tipsText = transform.Find("Tips").GetComponent<Text>();

        // 2. 绑定输入框
        loginUsernameIF = loginPanel.Find("UsernameIF").GetComponent<InputField>();
        loginPasswordIF = loginPanel.Find("PasswordIF").GetComponent<InputField>();
        registerUsernameIF = registerPanel.Find("UsernameIF").GetComponent<InputField>();
        registerPasswordIF = registerPanel.Find("PasswordIF").GetComponent<InputField>();
        oldPwdIF = changePwdPanel.Find("OldPwdIF").GetComponent<InputField>(); // 新增
        newPwdIF = changePwdPanel.Find("NewPwdIF").GetComponent<InputField>(); // 新增

        // 3. 绑定按钮
        startBtn = startPanel.Find("StartBtn").GetComponent<Button>();
        loginBtn = loginPanel.Find("LoginBtn").GetComponent<Button>();
        loginToRegisterBtn = loginPanel.Find("RegisterBtn").GetComponent<Button>();
        registerBtn = registerPanel.Find("RegisterBtn").GetComponent<Button>();
        registerReturnBtn = registerPanel.Find("ReturnBtn").GetComponent<Button>();
        enterGameBtn = startPanel.Find("EnterGameBtn").GetComponent<Button>();
        changePwdBtn = startPanel.Find("ChangePwdBtn").GetComponent<Button>(); // 新增
        deleteBtn = startPanel.Find("DeleteBtn").GetComponent<Button>();         // 新增
        changePwdConfirmBtn = changePwdPanel.Find("ConfirmBtn").GetComponent<Button>(); // 新增
        changePwdCancelBtn = changePwdPanel.Find("CancelBtn").GetComponent<Button>();   // 新增
        deleteConfirmBtn = deletePanel.Find("ConfirmBtn").GetComponent<Button>(); // 新增
        deleteCancelBtn = deletePanel.Find("CancelBtn").GetComponent<Button>();   // 新增

        // 4. 绑定加载进度条
        fillImg = loadingPanel.Find("Fill").GetComponent<Image>();

        // 5. 初始化面板状态
        startPanel.gameObject.SetActive(true);
        loginPanel.gameObject.SetActive(false);
        registerPanel.gameObject.SetActive(false);
        loadingPanel.gameObject.SetActive(false);
        changePwdPanel.gameObject.SetActive(false); // 新增
        deletePanel.gameObject.SetActive(false);     // 新增
        changePwdBtn.gameObject.SetActive(false);
        deleteBtn.gameObject.SetActive(false);
        tipsText.gameObject.SetActive(false);
        enterGameBtn.gameObject.SetActive(false);
        startBtn.gameObject.SetActive(true);

        // 6. 绑定按钮事件
        startBtn.onClick.AddListener(OnStartBtnClick);
        loginBtn.onClick.AddListener(OnLoginBtnClick);
        loginToRegisterBtn.onClick.AddListener(OnLoginToRegisterBtnClick);
        registerBtn.onClick.AddListener(OnRegisterBtnClick);
        registerReturnBtn.onClick.AddListener(OnRegisterReturnBtnClick);
        enterGameBtn.onClick.AddListener(OnEnterGameBtnClick);
        changePwdBtn.onClick.AddListener(OnChangePwdBtnClick);       // 新增
        deleteBtn.onClick.AddListener(OnDeleteBtnClick);               // 新增
        changePwdConfirmBtn.onClick.AddListener(OnChangePwdConfirm); // 新增
        changePwdCancelBtn.onClick.AddListener(OnChangePwdCancel);    // 新增
        deleteConfirmBtn.onClick.AddListener(OnDeleteConfirm);         // 新增
        deleteCancelBtn.onClick.AddListener(OnDeleteCancel);           // 新增
    }

    private void Update()
    {
        if (loadingPanel.gameObject.activeSelf)
        {
            if (timer >= allTime)
            {
                timer = allTime;
                SceneManager.LoadScene(1);
                return;
            }
            timer += Time.deltaTime;
            fillImg.fillAmount = timer / allTime;
        }
    }

    private void OnStartBtnClick()
    {
        ShowTip("开始游戏请先登录");
        startPanel.gameObject.SetActive(false);
        loginPanel.gameObject.SetActive(true);
    }

    private void OnLoginToRegisterBtnClick()
    {
        loginPanel.gameObject.SetActive(false);
        registerPanel.gameObject.SetActive(true);
    }

    private void OnRegisterReturnBtnClick()
    {
        registerPanel.gameObject.SetActive(false);
        loginPanel.gameObject.SetActive(true);
    }

    private void OnRegisterBtnClick()
    {
        if (string.IsNullOrEmpty(registerUsernameIF.text))
        {
            ShowTip("用户名不能为空！");
            return;
        }
        if (string.IsNullOrEmpty(registerPasswordIF.text))
        {
            ShowTip("密码不能为空！");
            return;
        }
        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, registerUsernameIF.text);
        data.Add((byte)ParameterCode.Password, registerPasswordIF.text);
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.Register, data, true);
    }

    private void OnLoginBtnClick()
    {
        if (string.IsNullOrEmpty(loginUsernameIF.text))
        {
            ShowTip("用户名不能为空！");
            return;
        }
        if (string.IsNullOrEmpty(loginPasswordIF.text))
        {
            ShowTip("密码不能为空！");
            return;
        }
        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, loginUsernameIF.text);
        data.Add((byte)ParameterCode.Password, loginPasswordIF.text);
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.Login, data, true);
    }

    private void OnEnterGameBtnClick()
    {
        startPanel.gameObject.SetActive(false);
        loadingPanel.gameObject.SetActive(true);
        timer = 0;
    }

    // -------------------- 新增：修改密码 --------------------
    private void OnChangePwdBtnClick()
    {
        startPanel.gameObject.SetActive(false);
        changePwdPanel.gameObject.SetActive(true);
    }
    private void OnChangePwdCancel()
    {
        changePwdPanel.gameObject.SetActive(false);
        startPanel.gameObject.SetActive(true);
    }
    private void OnChangePwdConfirm()
    {
        string user = PhotonManager.instance.CurrentUsername;
        string oldPwd = oldPwdIF.text;
        string newPwd = newPwdIF.text;

        if (string.IsNullOrEmpty(oldPwd) || string.IsNullOrEmpty(newPwd))
        {
            ShowTip("旧密码/新密码不能为空！");
            return;
        }

        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, user);
        data.Add((byte)ParameterCode.Password, oldPwd);
        data.Add((byte)ParameterCode.NewPassword, newPwd);
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.ChangePassword, data, true);
    }

    // -------------------- 新增：注销账号 --------------------
    private void OnDeleteBtnClick()
    {
        startPanel.gameObject.SetActive(false);
        deletePanel.gameObject.SetActive(true);
    }
    private void OnDeleteCancel()
    {
        deletePanel.gameObject.SetActive(false);
        startPanel.gameObject.SetActive(true);
    }
    private void OnDeleteConfirm()
    {
        string user = PhotonManager.instance.CurrentUsername;
        Dictionary<byte, object> data = new Dictionary<byte, object>();
        data.Add((byte)ParameterCode.Username, user);
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.DeleteAccount, data, true);
    }

    // --- 服务器回调 ---
    public void OnHandleRegister(ReturnCode returnCode)
    {
        if (returnCode == ReturnCode.Success)
        {
            ShowTip("注册成功！请登录");
            registerPanel.gameObject.SetActive(false);
            loginPanel.gameObject.SetActive(true);
        }
        else
        {
            ShowTip("注册失败！用户名已存在");
        }
        registerUsernameIF.text = "";
        registerPasswordIF.text = "";
    }

    public void OnHandleLogin(ReturnCode returnCode)
    {
        if (returnCode == ReturnCode.Success)
        {
            PhotonManager.instance.CurrentUsername = loginUsernameIF.text;
            ShowTip("登录成功！");
            loginPanel.gameObject.SetActive(false);
            startPanel.gameObject.SetActive(true);
            changePwdBtn.gameObject.SetActive(true);
            deleteBtn.gameObject.SetActive(true);
            enterGameBtn.gameObject.SetActive(true);
            startBtn.gameObject.SetActive(false);
            GameUI nameDisplay = FindObjectOfType<GameUI>();
            if (nameDisplay != null)
            {
            nameDisplay.UpdatePlayerName();
            }
        }       
        else
        {
            ShowTip("登录失败！账号或密码错误");
        }
        loginUsernameIF.text = "";
        loginPasswordIF.text = "";
    }

    // 新增：修改密码回调
    public void OnHandleChangePwd(ReturnCode returnCode)
    {
        if (returnCode == ReturnCode.Success)
        {
            ShowTip("密码修改成功！");
            changePwdPanel.gameObject.SetActive(false);
            startPanel.gameObject.SetActive(true);
        }
        else
        {
            ShowTip("旧密码错误！");
        }
        oldPwdIF.text = "";
        newPwdIF.text = "";
    }

    // 新增：注销账号回调
    public void OnHandleDelete(ReturnCode returnCode)
    {
        if (returnCode == ReturnCode.Success)
        {
            ShowTip("账号已注销！");
            deletePanel.gameObject.SetActive(false);
            PhotonManager.instance.CurrentUsername = "";
            changePwdBtn.gameObject.SetActive(false);
            deleteBtn.gameObject.SetActive(false);

            loginPanel.gameObject.SetActive(true);
        }
        else
        {
            ShowTip("注销失败！");
        }
    }

    private void ShowTip(string msg)
    {
        tipsText.text = msg;
        tipsText.gameObject.SetActive(true);
        Invoke(nameof(HideTip), 2.5f);
    }

    private void HideTip()
    {
        tipsText.gameObject.SetActive(false);
    }
}