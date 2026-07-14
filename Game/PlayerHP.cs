using UnityEngine;
using UnityEngine.UI;

public class PlayerHP : MonoBehaviour
{
    [Header("血条引用（可在 Inspector 拖入）")]
    public Image fillImage;          // 拖入 HP/Image（Filled 类型）
    public Text hpText;              // 可选：血量数字
    public GameObject hpRoot;        // 拖入 HP 父物体

    private void Awake()
    {
        if (fillImage == null)
            fillImage = GetComponent<Image>();

        if (hpRoot == null && transform.parent != null)
            hpRoot = transform.parent.gameObject;

        if (hpText == null)
            hpText = GetComponentInChildren<Text>();
    }

    private void Update()
    {
        if (GameManager.instance == null || GameManager.instance.localPlayerManager == null)
        {
            if (hpRoot != null)
                hpRoot.SetActive(false);
            return;
        }

        if (hpRoot != null && !hpRoot.activeSelf)
            hpRoot.SetActive(true);

        PlayerManager2 pm = GameManager.instance.localPlayerManager;
        float ratio = pm.maxHp > 0 ? pm.currentHp / pm.maxHp : 0;

        if (fillImage != null)
            fillImage.fillAmount = ratio;

        if (hpText != null)
            hpText.text = $"{pm.currentHp:F0} / {pm.maxHp:F0}";
    }
}
