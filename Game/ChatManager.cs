using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using Common;
using UnityEngine;
using UnityEngine.UI;

public class ChatManager : MonoBehaviour
{
    public static ChatManager Instance { get; private set; }

    [Header("主界面按钮")]
    public Button chatBtn;              // ChatBtn 按钮
    public Text globalUnreadTip;       // ChatBtn/UnreadTip 文本

    [Header("聊天面板")]
    public GameObject chatPanel;        // 整个 ChatPanel

    [Header("好友列表页")]
    public GameObject friendListPage;   // ChatFriendListPage
    public Transform friendListContent; // FriendListScrollView/Viewport/Content
    public GameObject friendItemPrefab; // FriendItem 预制体

    [Header("私聊页")]
    public GameObject privateChatPage;  // ChatPrivatePage
    public Text privateChatTitle;       // TitleText
    public InputField inputField;       // InputField
    public Button sendBtn;              // SendBtn
    public Button backBtn;              // BackBtn
    public Transform chatMsgContent;    // MsgScrollView/Viewport/Content
    public GameObject chatMsgPrefab;    // 聊天消息预制体

    // 内部数据
    private Dictionary<string, FriendItemUI> friendItems = new Dictionary<string, FriendItemUI>();
    private Dictionary<string, List<ChatMessageData>> chatHistory = new Dictionary<string, List<ChatMessageData>>();
    private string currentChattingFriend = null;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // 绑定UI事件
        chatBtn.onClick.AddListener(ToggleChatPanel);
        sendBtn.onClick.AddListener(SendChatMessage);
        backBtn.onClick.AddListener(ShowFriendList);

        // 初始隐藏聊天面板
        chatPanel.SetActive(false);
        friendListPage.SetActive(true);
        privateChatPage.SetActive(false);

        // 监听玩家进出，刷新好友列表
        if (GameManager.instance != null)
        {
            GameManager.instance.OnPlayerJoined += (username) => RefreshFriendList();
            GameManager.instance.OnPlayerLeft += (username) => RefreshFriendList();
        }
        UpdateGlobalUnreadBadge(0);
        // 首次拉取好友列表
        RefreshFriendList();
    }

    private void ToggleChatPanel()
    {
        bool isActive = !chatPanel.activeSelf;
        chatPanel.SetActive(isActive);
        if (isActive)
        {
            ShowFriendList();
            RefreshFriendList(); // 打开时更新未读
        }
    }

    private void ShowFriendList()
    {
        friendListPage.SetActive(true);
        privateChatPage.SetActive(false);
        currentChattingFriend = null;
    }

    public void OpenPrivateChat(string friendName)
    {
        currentChattingFriend = friendName;
        privateChatTitle.text = $"{friendName}";
        friendListPage.SetActive(false);
        privateChatPage.SetActive(true);

        RefreshChatHistory();
        MarkMessagesAsRead(friendName);
        RefreshFriendList(); // 更新该好友的红点
    }

    private void RefreshChatHistory()
    {
        foreach (Transform child in chatMsgContent)
            Destroy(child.gameObject);

        if (string.IsNullOrEmpty(currentChattingFriend)) return;

        if (chatHistory.ContainsKey(currentChattingFriend))
        {
            foreach (var msg in chatHistory[currentChattingFriend])
                CreateMessageUI(msg);
        }
        // 滚动到底部
        ScrollRect scrollRect = chatMsgContent.parent.parent.GetComponent<ScrollRect>();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 0f;
    }

    private void CreateMessageUI(ChatMessageData msg)
    {
        GameObject go = Instantiate(chatMsgPrefab, chatMsgContent);
        Text text = go.GetComponent<Text>();
        if (text != null)
        {
            string prefix = (msg.Sender == PhotonManager.instance.CurrentUsername) ? "我" : msg.Sender;
            text.text = $"[{msg.Timestamp:HH:mm}] {prefix}: {msg.Content}";
        }
    }

    public void SendChatMessage()
    {
        string content = inputField.text.Trim();
        if (string.IsNullOrEmpty(content) || string.IsNullOrEmpty(currentChattingFriend))
            return;

        ChatMessageData msg = new ChatMessageData(
            PhotonManager.instance.CurrentUsername,
            currentChattingFriend,
            content
        );

        AddLocalMessage(msg);
        inputField.text = "";

        // 发送到服务器
        StringWriter sw = new StringWriter();
        XmlSerializer xml = new XmlSerializer(typeof(ChatMessageData));
        xml.Serialize(sw, msg);
        sw.Close();

        Dictionary<byte, object> parameters = new Dictionary<byte, object>();
        parameters.Add((byte)ParameterCode.ChatData, sw.ToString());
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.ChatPrivate, parameters, true);
    }

    private void AddLocalMessage(ChatMessageData msg)
    {
        string other = (msg.Sender == PhotonManager.instance.CurrentUsername) ? msg.Receiver : msg.Sender;
        if (!chatHistory.ContainsKey(other))
            chatHistory[other] = new List<ChatMessageData>();
        chatHistory[other].Add(msg);

        if (currentChattingFriend == other)
            CreateMessageUI(msg);
    }

    public void OnReceiveChatMessage(string chatDataXml)
    {
        StringReader reader = new StringReader(chatDataXml);
        XmlSerializer xml = new XmlSerializer(typeof(ChatMessageData));
        ChatMessageData msg = xml.Deserialize(reader) as ChatMessageData;
        if (msg == null) return;

        string other = msg.Sender;
        if (!chatHistory.ContainsKey(other))
            chatHistory[other] = new List<ChatMessageData>();
        chatHistory[other].Add(msg);

        if (currentChattingFriend == other)
        {
            CreateMessageUI(msg);
            MarkMessagesAsRead(other);
        }
        else
        {
            // 更新全局未读红点
            RefreshFriendList();
        }
    }
    /// <summary>更新 ChatBtn 红点：无未读时隐藏 Image + 数字</summary>
    private void UpdateGlobalUnreadBadge(int totalUnread)
    {
        bool show = totalUnread > 0;

        // ChatBtn/Image（红点容器，含 UnreadTip 文字）
        if (chatBtn != null)
        {
            Transform badgeImage = chatBtn.transform.Find("Image");
            if (badgeImage != null)
                badgeImage.gameObject.SetActive(show);
        }

        if (globalUnreadTip != null)
        {
            globalUnreadTip.gameObject.SetActive(show);
            if (show)
                globalUnreadTip.text = totalUnread > 99 ? "99+" : totalUnread.ToString();
        }
    }
    private void MarkMessagesAsRead(string friendName)
    {
        Dictionary<byte, object> parameters = new Dictionary<byte, object>();
        parameters.Add((byte)ParameterCode.TargetUser, friendName);
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.MarkChatRead, parameters, true);
    }

    public void RefreshFriendList()
    {
        PhotonManager.instance.Peer.OpCustom((byte)OperationCode.GetFriendList, null, true);
    }

    public void OnReceiveFriendList(string friendListXml)
    {
        StringReader reader = new StringReader(friendListXml);
        XmlSerializer xml = new XmlSerializer(typeof(List<FriendData>));
        List<FriendData> friendList = xml.Deserialize(reader) as List<FriendData>;

        // 清空旧列表
        foreach (Transform child in friendListContent)
            Destroy(child.gameObject);
        friendItems.Clear();

        int totalUnread = 0;
        foreach (var fd in friendList)
        {
            GameObject item = Instantiate(friendItemPrefab, friendListContent);
            FriendItemUI itemUI = item.GetComponent<FriendItemUI>();
            itemUI.Setup(fd.Username, fd.UnreadCount, () => OpenPrivateChat(fd.Username));
            friendItems[fd.Username] = itemUI;
            totalUnread += fd.UnreadCount;
        }
        UpdateGlobalUnreadBadge(totalUnread);
    }
}