using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class ConnectNode : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("节点设置")]
    public NodeColor nodeColor;
    public bool isLeftNode;

    [Header("线条设置")]
    public float lineWidth = 10f; // 线条宽度（像素）
    public GameObject linePrefab; // 刚才创建的LinePrefab预制体

    [Header("UI引用")]
    public Canvas gameCanvas;

    private ConnectMiniGame _gameMgr;
    private GameObject _tempLine;
    private RectTransform _tempLineRt;
    private Image _tempLineImg;
    private Vector2 _startPos;

    private void Awake()
    {
        _gameMgr = FindObjectOfType<ConnectMiniGame>();
    }

    // 鼠标按下，开始拖拽
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isLeftNode || !gameObject.activeSelf) return;

        // 实例化临时线条
        _tempLine = Instantiate(linePrefab, gameCanvas.transform);
        _tempLineRt = _tempLine.GetComponent<RectTransform>();
        _tempLineImg = _tempLine.GetComponent<Image>();

        // 设置线条颜色
        _tempLineImg.color = GetColorByEnum(nodeColor);
        _tempLine.SetActive(true);

        // 记录起点
        _startPos = transform.position;
        UpdateLine(eventData.position);
    }

    // 拖拽中，实时更新线条
    public void OnDrag(PointerEventData eventData)
    {
        if (_tempLine == null || !_tempLine.activeSelf) return;
        UpdateLine(eventData.position);
    }

    // 鼠标抬起，结束拖拽并判定结果
    public void OnPointerUp(PointerEventData eventData)
    {
        if (_tempLine == null || !_tempLine.activeSelf) return;

        // 销毁临时线条
        Destroy(_tempLine);
        _tempLine = null;

        // 检测是否命中右侧节点
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            gameCanvas.transform as RectTransform,
            eventData.position,
            null,
            out Vector2 mouseLocalPos);
        Vector2 mouseWorldPos = gameCanvas.transform.TransformPoint(mouseLocalPos);

        ConnectNode targetNode = _gameMgr.CheckHoverRightNode(mouseWorldPos);

        if (targetNode == null)
        {
            _gameMgr.ShowTip("未连接到右侧节点！");
            return;
        }

        // 交给管理器判定颜色是否匹配
        _gameMgr.JudgeConnectResult(this, targetNode);
    }

    // 更新线条的位置、长度和角度
    private void UpdateLine(Vector2 endPos)
    {
        Vector2 dir = endPos - _startPos;
        float distance = dir.magnitude;

        // 线条中点位置
        _tempLineRt.position = (_startPos + endPos) / 2;
        // 线条长度
        _tempLineRt.sizeDelta = new Vector2(distance, lineWidth);
        // 线条角度
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        _tempLineRt.rotation = Quaternion.Euler(0, 0, angle);
    }

    // 颜色枚举转Color
    private Color GetColorByEnum(NodeColor colorType)
    {
        switch (colorType)
        {
            case NodeColor.Red: return Color.red;
            case NodeColor.Green: return Color.green;
            case NodeColor.Blue: return Color.blue;
            case NodeColor.Yellow: return Color.yellow;
            case NodeColor.Purple: return new Color(0.6f, 0f, 0.8f);
            default: return Color.white;
        }
    }

    // 创建永久成功连线（用Image实现）
    public void CreateSuccessLine(ConnectNode rightNode)
    {
        GameObject successLine = Instantiate(linePrefab, gameCanvas.transform);
        RectTransform lineRt = successLine.GetComponent<RectTransform>();
        Image lineImg = successLine.GetComponent<Image>();

        lineImg.color = GetColorByEnum(nodeColor);
        lineRt.sizeDelta = new Vector2(0, lineWidth * 1.2f);

        // 更新线条位置和角度
        Vector2 startPos = transform.position;
        Vector2 endPos = rightNode.transform.position;
        Vector2 dir = endPos - startPos;
        float distance = dir.magnitude;

        lineRt.position = (startPos + endPos) / 2;
        lineRt.sizeDelta = new Vector2(distance, lineWidth * 1.2f);
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        lineRt.rotation = Quaternion.Euler(0, 0, angle);

        Destroy(successLine, 0.1f);
    }
}