using UnityEngine;
using UnityEngine.EventSystems;

public class WireDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Tooltip("Position from top to bottom: 0 = top wire")]
    public int wireIndex;
    [SerializeField] private RectTransform plug;
    [SerializeField] private RectTransform cable;
    [SerializeField] private WirePuzzle puzzle;
    [SerializeField] private float thickness = 12f;

    [Header("Ограничение зоны")]
    [SerializeField] private RectTransform dragArea; // Перетащите сюда PanelCloseup (или BackGround)

    [Header("Привязка к гнезду")]
    [Tooltip("Дополнительный сдвиг штекера после подключения (подбирается на глаз)")]
    [SerializeField] private Vector2 snapOffset;

    private RectTransform parentRect;
    private CanvasGroup plugGroup;
    private Vector2 startPos;
    private bool dragging;

    private void Awake()
    {
        parentRect = (RectTransform)plug.parent;
        plugGroup = plug.GetComponent<CanvasGroup>();
        startPos = plug.anchoredPosition;
        cable.anchoredPosition = startPos;
        UpdateCable(startPos);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        // После решения головоломки провода не трогаем
        dragging = puzzle == null || !puzzle.IsSolved;
        if (!dragging) return;

        // Отключаем провод от текущего сокета (если он был подключен)
        if (puzzle != null)
        {
            puzzle.DisconnectWire(wireIndex);
        }

        plugGroup.blocksRaycasts = false;
    }
    public void OnDrag(PointerEventData e)
    {
        if (!dragging) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, e.position, e.pressEventCamera, out var local))
        {
            // Ограничиваем позицию
            local = ClampToArea(local);

            plug.anchoredPosition = local;
            UpdateCable(local);
        }
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (!dragging) return;
        dragging = false;
        plugGroup.blocksRaycasts = true;

        var hit = e.pointerCurrentRaycast.gameObject;
        var socket = hit != null ? hit.GetComponentInParent<WireSocket>() : null;

        // Если сокета нет или подключение не удалось
        if (socket == null || !puzzle.TryConnect(wireIndex, socket.symbol))
        {
            // Возвращаем на стартовую позицию
            plug.anchoredPosition = startPos;
            UpdateCable(startPos);
        }
        else
        {
            // Успешно подключились.
            // Если у гнезда задан SnapPoint, ставим штекер центром в эту точку.
            // Иначе штекер встаёт вплотную к левому краю гнезда, символ остаётся виден.
            Vector2 snap;
            if (socket.snapPoint != null)
            {
                Vector3 worldCenter = socket.snapPoint.TransformPoint(socket.snapPoint.rect.center);
                snap = parentRect.InverseTransformPoint(worldCenter);
            }
            else
            {
                snap = GetDockPosition((RectTransform)socket.transform);
            }

            snap += snapOffset;
            plug.anchoredPosition = snap;
            UpdateCable(snap);
        }
    }

    // Позиция штекера, при которой его правый край касается левого края гнезда,
    // а по высоте он стоит по центру гнезда. Учитывает поворот и пивот штекера.
    private Vector2 GetDockPosition(RectTransform socketRect)
    {
        Vector3[] sc = new Vector3[4];
        socketRect.GetWorldCorners(sc);
        Vector2 leftMid = parentRect.InverseTransformPoint((sc[0] + sc[1]) * 0.5f);

        Vector3[] pc = new Vector3[4];
        plug.GetWorldCorners(pc);

        float minY = float.MaxValue, maxY = float.MinValue, maxX = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = parentRect.InverseTransformPoint(pc[i]);
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }

        Vector2 pivotLocal = parentRect.InverseTransformPoint(plug.position);
        float rightExtent = maxX - pivotLocal.x;
        float centerYOffset = (minY + maxY) * 0.5f - pivotLocal.y;

        return new Vector2(leftMid.x - rightExtent, leftMid.y - centerYOffset);
    }

    private Vector2 ClampToArea(Vector2 localPos)
    {
        // Если dragArea не задан, ограничиваем просто рамками родителя (parentRect)
        RectTransform area = dragArea != null ? dragArea : parentRect;

        Vector3[] corners = new Vector3[4];
        area.GetWorldCorners(corners);

        // Переводим мировые координаты углов в локальные координаты parentRect
        Vector2 min = parentRect.InverseTransformPoint(corners[0]); // Bottom-Left
        Vector2 max = parentRect.InverseTransformPoint(corners[2]); // Top-Right

        // Учитываем размеры и пивот самого плага
        Vector2 size = plug.rect.size;
        Vector2 pivot = plug.pivot;

        min.x += size.x * pivot.x;
        min.y += size.y * pivot.y;
        max.x -= size.x * (1f - pivot.x);
        max.y -= size.y * (1f - pivot.y);

        // Применяем ограничение
        localPos.x = Mathf.Clamp(localPos.x, Mathf.Min(min.x, max.x), Mathf.Max(min.x, max.x));
        localPos.y = Mathf.Clamp(localPos.y, Mathf.Min(min.y, max.y), Mathf.Max(min.y, max.y));

        return localPos;
    }

    private void UpdateCable(Vector2 end)
    {
        Vector2 delta = end - startPos;
        cable.sizeDelta = new Vector2(delta.magnitude, thickness);
        cable.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }
}