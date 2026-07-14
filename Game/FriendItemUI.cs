using UnityEngine;
using UnityEngine.UI;

public class FriendItemUI : MonoBehaviour
{
    public Text nameText;          // 对应 FriendItem/NameText
    public Text unreadTip;         // 对应 FriendItem/UnreadTip
    public Button clickBtn;        // 建议直接挂载在FriendItem根物体上，或自行添加Button组件

    public void Setup(string username, int unreadCount, System.Action onClick)
    {
        if (nameText != null)
            nameText.text = username;

        bool show = unreadCount > 0;

        // 隐藏/显示整个 UnreadTip 节点（红点 Image + 数字 Text）
        Transform unreadRoot = transform.Find("UnreadTip");
        if (unreadRoot != null)
            unreadRoot.gameObject.SetActive(show);
        else if (unreadTip != null)
            unreadTip.gameObject.SetActive(show);  // 兜底

        if (show && unreadTip != null)
            unreadTip.text = unreadCount > 99 ? "99+" : unreadCount.ToString();

        if (clickBtn != null)
        {
            clickBtn.onClick.RemoveAllListeners();
            clickBtn.onClick.AddListener(() => onClick?.Invoke());
        }
    }
}