using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 统一的「鼠标悬停按钮明显变白」效果（全项目共用）：
///   - 鼠标移入：按钮底色向纯白高速靠拢（白色占比夸张，肉眼一眼可见），同时把按钮内文字压深，保证白底上文字仍看得清；
///   - 鼠标移出：底色、文字原样还原成移入前的颜色；
///   - 不改变 Button 的 interactable / onClick / 锁定灰显：按钮不可点击（如未解锁关卡）时完全不提亮；
///   - 只在运行时改 Graphic.color（与 Button 自身的 ColorTint 走 CanvasRenderer 颜色相乘，互不覆盖），
///     不动 sizeDelta、不动布局、不动位置；
///   - 附带「宽容点击」：按下按钮后即使鼠标滑出按钮边缘，只要松手时指针仍落在按钮矩形（外扩 clickSlackPixels 像素）内，
///     也算一次有效点击；不会与 UGUI 原生点击重复触发，也不改 Button 的 interactable / onClick 监听链。
///   - 悬停判定不依赖 PointerEnter：组件按 hoverPollInterval（默认 0.05s）主动用当前指针位置 + 按钮矩形
///     （可外扩 hoverSlackPixels）自行判定，因此「点击 Next 后指针不动、新出现的按钮」也会立刻变白；
///     指针移出矩形即还原，PointerEnter / PointerExit 仅作即时响应的补充通道；
/// 通过 UIHoverWhiteSweeper 运行时定时扫描自动挂载到所有按钮，新增按钮无需逐个接入手动调用。
/// </summary>
[DisallowMultipleComponent]
public sealed class UIHoverWhite : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [Tooltip("悬停时底色向纯白靠拢的比例（0~1，越大越白）")]
    public float whiteRatio = 0.90f;

    [Tooltip("悬停时底色不透明度的下限：原本很透的底色也会被垫到这么实，保证白得明显")]
    public float hoverMinAlpha = 0.62f;

    [Tooltip("提亮 / 还原的过渡速度（越大越干脆）")]
    public float smoothSpeed = 16f;

    [Tooltip("悬停时文字向深色靠拢的比例，避免白底吞掉浅色文字")]
    public float labelDarkenRatio = 0.88f;

    [Tooltip("宽容点击容差（像素）：按下后即便滑出按钮边缘，只要松手位置仍落在外扩这么多像素的矩形内，就算一次有效点击")]
    public float clickSlackPixels = 8f;

    [Tooltip("主动悬停检测间隔（秒）：不移动鼠标时也按这个间隔自己复核指针是否在按钮内，避免 PointerEnter 漏发导致不变白")]
    public float hoverPollInterval = 0.05f;

    [Tooltip("主动悬停检测的矩形外扩容差（像素，<=0 表示沿用 clickSlackPixels）")]
    public float hoverSlackPixels = 2f;

    private Button button;
    private Graphic target;
    private Text[] labels;
    private Color[] labelBaseColors;
    private Color baseColor = Color.white;
    private Color lastWritten;
    private bool hovered;
    private bool applied;
    private float hoverT;
    private bool pressTracked;
    private bool pressLeftRect;   // 按下期间指针是否曾离开本按钮矩形（外扩 clickSlackPixels）：离开过就取消宽容点击
    private int pressPointerId = -1;
    private float nextHoverPoll;
    private Canvas cachedCanvas;
    private PointerEventData pollEventData;
    private readonly List<RaycastResult> pollResults = new List<RaycastResult>(8);

    private void Awake()
    {
        CacheRefs();
        CaptureBase();
        lastWritten = target != null ? target.color : Color.white;
    }

    private void CacheRefs()
    {
        if (button == null) button = GetComponent<Button>();
        if (target == null)
        {
            if (button != null) target = button.targetGraphic;
            if (target == null) target = GetComponent<Graphic>();
        }
        if (labels == null)
        {
            labels = GetComponentsInChildren<Text>(true);
            labelBaseColors = new Color[labels.Length];
        }
    }

    /// <summary>把当前画面上的颜色记为「原色」，外部（解锁刷新、语言切换、禁用灰显等）改色后会自动跟随。</summary>
    private void CaptureBase()
    {
        if (target != null) baseColor = target.color;
        if (labels == null) return;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] != null) labelBaseColors[i] = labels[i].color;
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 不可点击的按钮（未解锁关卡、置灰按钮）保持灰显原样，不提亮
        if (button != null && !button.interactable) return;
        // 按住期间不进入悬停态（与主动轮询口径一致，长按滑动掠过时不提亮）
        if (IsPointerHeld()) return;
        if (target == null) CacheRefs();
        if (target == null) return;
        if (labels == null || labels.Length == 0) CacheRefs();
        CaptureBase();
        hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        // 移出矩形的当帧就还原到基底色，不等下一帧 Update、也不做平滑渐隐：
        // 长按左右滑动时每个被掠过的按钮都必须立刻回到原色，否则会残留提亮中间态。
        SnapBackToBase();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // 只有「可点击的按钮」+ 左键按下才登记一次待判定的按下，供松手时做宽容判定
        pressTracked = false;
        pressLeftRect = false;

        // 左键按下即进入按住态：本按钮立刻回到基底色，按住期间不再提亮
        hovered = false;
        SnapBackToBase();

        if (button == null || !button.interactable) return;
        if (eventData == null || eventData.button != PointerEventData.InputButton.Left) return;
        pressTracked = true;
        pressPointerId = eventData.pointerId;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        // 松手事件只派发给「按下时的目标」，因此进到这里说明这次按下确实是从本按钮开始的
        if (!pressTracked) return;
        pressTracked = false;
        if (eventData == null) return;
        if (eventData.pointerId != pressPointerId) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (button == null || !button.interactable) return;

        // 按下后被系统判定为拖拽（滚动条 / 滑块 / 可拖动区域等）：完全交回原逻辑，不补点击
        if (eventData.dragging) return;

        // 按下期间指针曾滑出本按钮矩形（例如长按左右滑动掠过一排按钮）：这次按下不算点击，
        // 绝不因为「松手时恰好又落在某个按钮附近」而补触发点击，避免滑动后跳到错误的目标。
        TrackPressSlip();
        if (pressLeftRect) return;

        // 原生 UGUI 本帧本来就会触发点击（指针仍在按钮上）：交给 Button 自己处理，绝不重复触发
        if (WillNativeClick(eventData)) return;

        // 松手位置必须仍落在按钮矩形内（可外扩 clickSlackPixels 容差）
        if (!IsReleaseInsideButton(eventData)) return;

        // 松手点上方若压着别的可点击控件（例如另一个按钮），不抢它的点击
        if (IsBlockedByOtherClickTarget(eventData)) return;

        // 走 UGUI 原生点击链路（Button.OnPointerClick → onClick.Invoke）：不改监听链、不改 interactable
        ExecuteEvents.Execute<IPointerClickHandler>(gameObject, eventData, ExecuteEvents.pointerClickHandler);
    }

    /// <summary>严格照抄 UGUI 原生点击的三个前提，用来判断本帧是否已经由原生逻辑触发点击。</summary>
    private bool WillNativeClick(PointerEventData eventData)
    {
        if (eventData.pointerPress != gameObject) return false;
        if (!eventData.eligibleForClick) return false;
        GameObject over = eventData.pointerCurrentRaycast.gameObject;
        GameObject nativeTarget = ExecuteEvents.GetEventHandler<IPointerClickHandler>(over);
        return nativeTarget == gameObject;
    }

    /// <summary>松手时指针是否仍落在按钮矩形范围内（四周各外扩 clickSlackPixels 像素）。</summary>
    private bool IsReleaseInsideButton(PointerEventData eventData)
    {
        if (!(transform is RectTransform rt)) return false;

        Camera cam = eventData.pressEventCamera;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, cam, out local))
            return false;

        float slack = Mathf.Max(0f, clickSlackPixels);
        Rect area = rt.rect;
        area.xMin -= slack;
        area.yMin -= slack;
        area.xMax += slack;
        area.yMax += slack;
        return area.Contains(local);
    }

    /// <summary>松手点最上层的可点击控件如果不是自己（例如另一个按钮盖在上面），就让给对方。</summary>
    private bool IsBlockedByOtherClickTarget(PointerEventData eventData)
    {
        GameObject over = eventData.pointerCurrentRaycast.gameObject;
        if (over == null) return false;
        GameObject other = ExecuteEvents.GetEventHandler<IPointerClickHandler>(over);
        return other != null && other != gameObject;
    }

    private void OnEnable()
    {
        // 被激活（例如教学面板翻页后新出现的按钮由隐藏转为显示）时，立刻在当帧做一次主动悬停判定，
        // 这样指针停在原地不动也能马上进入悬停态，无需抖动鼠标。
        nextHoverPoll = 0f;
    }

    private void OnDisable()
    {
        // 被隐藏 / 销毁时立即还原，避免下次显示时停在半白状态
        hovered = false;
        nextHoverPoll = 0f;
        hoverT = 0f;
        pressTracked = false;
        pressLeftRect = false;
        SnapBackToBase();
    }

    private void Update()
    {
        // 主动悬停复核（本次修复的核心）：UGUI 只在「指针移动」或「指针正下方最顶层对象发生变化」时才派发
        // PointerEnter，因此「点完 Next / 下一页后指针没有移动、随后新出现或被激活的按钮」会漏发 Enter，
        // 按钮不变白，必须抖一下鼠标才生效。这里改为按 hoverPollInterval 主动判定：命中即悬停、移出即还原。
        // OnPointerEnter / OnPointerExit 保留为即时响应的补充通道（两者判定口径一致，不会互相打架）。
        PollHoverByPointer();

        // 按下期间记录是否曾滑出本按钮矩形，供松手时否决宽容点击
        TrackPressSlip();

        // 左键（或手指）按住期间一律不提亮：长按左右滑动掠过一排按钮（例如教学关的任务进度格）时，
        // 每个被掠过的格子都不该进入「半白中间态」，否则一排格子灰度深浅不一。
        bool pointerHeld = IsPointerHeld();

        bool canHover = hovered && !pointerHeld && target != null && (button == null || button.interactable);
        if (!canHover) hovered = false;

        if (!canHover)
        {
            // 指针移出 / 按住 / 变为不可交互：立即把底色与文字色还原到基底色，不做平滑渐隐，
            // 杜绝「提亮中间态」残留造成的灰度不一致。
            SnapBackToBase();
            return;
        }

        float step = Time.unscaledDeltaTime * Mathf.Max(1f, smoothSpeed);
        hoverT = Mathf.MoveTowards(hoverT, 1f, step);

        // 悬停期间若外部改了底色（例如刚好解锁），按新底色重算，避免移出后还原成过期的旧色
        if (!Approximately(target.color, lastWritten)) baseColor = target.color;
        ApplyColors(hoverT);
        applied = true;
    }

    /// <summary>
    /// 立即还原到基底色（不做平滑过渡）：hoverT 直接归零并写回原色。
    /// 若期间外部已经把底色改成新值（例如进度格刷新成绿色 / 灰色），则以外部新值为基准、绝不覆盖。
    /// </summary>
    private void SnapBackToBase()
    {
        hoverT = 0f;

        if (target == null)
        {
            applied = false;
            return;
        }

        // 外部已改色（和上次自己写入的不一致）：尊重外部颜色，只更新基准色
        if (!Approximately(target.color, lastWritten))
        {
            baseColor = target.color;
            CaptureLabelBase();
            lastWritten = target.color;
            applied = false;
            return;
        }

        if (applied || !Approximately(target.color, baseColor))
        {
            ApplyColors(0f);
            applied = false;
        }
    }

    /// <summary>只重取文字原色，不碰底色（供外部改色后同步基准）。</summary>
    private void CaptureLabelBase()
    {
        if (labels == null) return;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] != null) labelBaseColors[i] = labels[i].color;
        }
    }

    /// <summary>当前是否有指针（左键 / 手指）处于按下状态：按下期间不允许悬停提亮。</summary>
    private static bool IsPointerHeld()
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                TouchPhase phase = Input.GetTouch(i).phase;
                if (phase != TouchPhase.Ended && phase != TouchPhase.Canceled) return true;
            }
            return false;
        }
        return Input.GetMouseButton(0);
    }

    /// <summary>
    /// 按下期间持续核对指针是否还在本按钮矩形（外扩 clickSlackPixels）内；
    /// 一旦滑出就把 pressLeftRect 置真，松手时据此否决宽容点击（防止长按滑动经过多个按钮后跳错目标）。
    /// </summary>
    private void TrackPressSlip()
    {
        if (!pressTracked || pressLeftRect) return;
        if (transform is RectTransform rt && !IsPointerInside(rt, CurrentPointerPosition(), clickSlackPixels))
            pressLeftRect = true;
    }

    /// <summary>屏幕坐标点是否落在矩形内（四周可外扩 slack 像素）。</summary>
    private bool IsPointerInside(RectTransform rt, Vector2 screenPos, float slack)
    {
        if (rt == null) return false;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, UiCamera(), out local))
            return false;

        float pad = Mathf.Max(0f, slack);
        Rect area = rt.rect;
        area.xMin -= pad;
        area.yMin -= pad;
        area.xMax += pad;
        area.yMax += pad;
        return area.Contains(local);
    }

    /// <summary>
    /// 按短间隔（<see cref="hoverPollInterval"/>）主动复核「指针此刻是不是停在本按钮上」，
    /// 让悬停变白不再依赖 PointerEnter 事件。放在 Update 最早处执行：
    /// 本帧判定结果会立刻驱动下面的 hoverT 过渡，因此指针不动时新按钮也会在 50ms 内变白。
    /// </summary>
    private void PollHoverByPointer()
    {
        float interval = Mathf.Max(0.01f, hoverPollInterval);
        if (nextHoverPoll > Time.unscaledTime) return;
        nextHoverPoll = Time.unscaledTime + interval;

        // 按住（左键 / 手指未抬起）期间不判悬停：长按左右滑动掠过一排按钮时，
        // 被掠过的按钮不会随指针逐个进入提亮态，避免整排按钮灰度深浅不一。
        if (IsPointerHeld())
        {
            hovered = false;
            return;
        }

        hovered = IsPointerOverButtonNow();
    }

    /// <summary>
    /// 指针当前是否悬停在本按钮上：先用「矩形命中 + 外扩容差」判断，再用一次 UI 射线确认没被别的面板挡住。
    /// 与 UGUI 原生 PointerEnter 的口径保持一致（不可点击 / 已禁用 / 无目标 Graphic 一律不算悬停）。
    /// </summary>
    private bool IsPointerOverButtonNow()
    {
        if (!isActiveAndEnabled) return false;
        if (target == null) return false;
        if (button == null || !button.interactable) return false;

        RectTransform rt = transform as RectTransform;
        if (rt == null || !rt.gameObject.activeInHierarchy) return false;

        Vector2 screenPos = CurrentPointerPosition();

        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screenPos, UiCamera(), out local)) return false;

        float slack = hoverSlackPixels > 0f ? hoverSlackPixels : clickSlackPixels;
        slack = Mathf.Max(0f, slack);
        Rect area = rt.rect;
        area.xMin -= slack;
        area.yMin -= slack;
        area.xMax += slack;
        area.yMax += slack;
        if (!area.Contains(local)) return false;

        // 遮挡判定：指针正下方最顶层「有交互含义」的 UI 必须解析回本按钮，
        // 否则说明压着更上层的控件（例如弹出的面板），不该变白。
        return IsTopmostInteractiveUnderPointer(screenPos);
    }

    /// <summary>指针最上层的 UI 控件解析后是否就是本按钮（或它的子物体）。</summary>
    private bool IsTopmostInteractiveUnderPointer(Vector2 screenPos)
    {
        EventSystem es = EventSystem.current;
        if (es == null) return true; // 没有事件系统时退化成「只看矩形」

        if (pollEventData == null) pollEventData = new PointerEventData(es);
        pollEventData.position = screenPos;
        pollResults.Clear();
        es.RaycastAll(pollEventData, pollResults);

        for (int i = 0; i < pollResults.Count; i++)
        {
            RaycastResult hit = pollResults[i];
            if (hit.gameObject == null) continue;
            if (!(hit.module is GraphicRaycaster)) continue; // 只认 UI 射线，别被 3D 物理射线干扰

            GameObject owner = ExecuteEvents.GetEventHandler<IPointerEnterHandler>(hit.gameObject);
            if (owner == null) continue; // 纯装饰性遮挡物（无交互含义），继续往下看一层
            return owner == gameObject;
        }

        // 指针下方没有任何可交互 UI（纯装饰层遮挡，或本按钮图形不接收射线）：
        // 与 UGUI 原生 Enter 派发口径一致，判为「未悬停」，避免出现原生不会白、我们却白了的不一致。
        return false;
    }

    /// <summary>取当前指针位置（触屏优先，其次鼠标），用于不依赖事件的悬停判定。</summary>
    private static Vector2 CurrentPointerPosition()
    {
        if (Input.touchCount > 0) return Input.GetTouch(0).position;
        return Input.mousePosition;
    }

    /// <summary>取该按钮所在 Canvas 对应的 UI 相机（Overlay 返回 null，符合 ScreenPointToLocalPointInRectangle 的约定）。</summary>
    private Camera UiCamera()
    {
        if (cachedCanvas == null) cachedCanvas = GetComponentInParent<Canvas>();
        if (cachedCanvas == null) return null;

        Canvas root = cachedCanvas.rootCanvas != null ? cachedCanvas.rootCanvas : cachedCanvas;
        if (root.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return root.worldCamera;
    }

    private static bool Approximately(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.004f
            && Mathf.Abs(a.g - b.g) < 0.004f
            && Mathf.Abs(a.b - b.b) < 0.004f
            && Mathf.Abs(a.a - b.a) < 0.004f;
    }

    private void ApplyColors(float t)
    {
        if (target == null) return;

        Color bg = Color.Lerp(baseColor, Color.white, Mathf.Clamp01(whiteRatio * t));
        bg.a = Mathf.Lerp(baseColor.a, Mathf.Max(baseColor.a, hoverMinAlpha), t);
        target.color = bg;
        lastWritten = bg;

        if (labels == null) return;
        Color dark = UITheme.OnAccent;
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] == null) continue;
            Color from = labelBaseColors[i];
            Color to = new Color(dark.r, dark.g, dark.b, from.a);
            labels[i].color = Color.Lerp(from, to, Mathf.Clamp01(labelDarkenRatio * t));
        }
    }

    // ---------------- 排除机制 ----------------
    // 有些按钮自带「状态底色 + 自带悬停高亮」的双重语义（例如教学关的任务进度格：
    // 灰色 = 没做过 / 蓝色 = 当前 / 绿色 = 已完成，并且自己挂了 EventTrigger 做悬停提亮）。
    // 这类按钮一旦也被本组件接管颜色，就会与本组件每帧写入的提亮色反复互抢，
    // 长按左右滑动时表现成一排格子灰度深浅不一、移出后停在中问灰。因此提供两条排除通道：
    //   ① 自动识别：对象上已有含 PointerEnter / PointerExit 的 EventTrigger → 扫描器直接跳过；
    //   ② 显式登记：创建方调用 ExcludeButton / DetachAndExclude 主动声明「别动我的颜色」。
    private static readonly HashSet<int> ExcludedInstanceIds = new HashSet<int>();

    /// <summary>显式登记排除：该对象自带悬停高亮与状态底色，禁止本组件接管其颜色。</summary>
    public static void ExcludeButton(GameObject go)
    {
        if (go == null) return;
        ExcludedInstanceIds.Add(go.GetInstanceID());
    }

    /// <summary>解除排除登记（对象销毁后无需调用，登记按实例 ID 记录、不会残留强引用）。</summary>
    public static void IncludeButton(GameObject go)
    {
        if (go == null) return;
        ExcludedInstanceIds.Remove(go.GetInstanceID());
    }

    /// <summary>该对象上是否已有自带 PointerEnter / PointerExit 高亮的 EventTrigger。</summary>
    public static bool HasOwnPointerHighlight(GameObject go)
    {
        if (go == null) return false;
        EventTrigger trigger = go.GetComponent<EventTrigger>();
        if (trigger == null || trigger.triggers == null) return false;

        for (int i = 0; i < trigger.triggers.Count; i++)
        {
            EventTrigger.Entry entry = trigger.triggers[i];
            if (entry == null) continue;
            if (entry.eventID == EventTriggerType.PointerEnter || entry.eventID == EventTriggerType.PointerExit)
                return true;
        }
        return false;
    }

    /// <summary>是否应跳过该按钮（显式登记排除，或已有自家 PointerEnter 高亮）。</summary>
    public static bool IsExcluded(GameObject go)
    {
        if (go == null) return false;
        if (ExcludedInstanceIds.Contains(go.GetInstanceID())) return true;
        return HasOwnPointerHighlight(go);
    }

    /// <summary>
    /// 去掉已经挂上的本组件并登记排除：供「先建按钮、后确认要排除」的场景调用（例如进度格在
    /// 扫描器可能已经挂过组件之后再显式排除），保证颜色完全由按钮自带的逻辑控制。
    /// </summary>
    public static void DetachAndExclude(GameObject go)
    {
        if (go == null) return;
        ExcludeButton(go);

        UIHoverWhite existing = go.GetComponent<UIHoverWhite>();
        if (existing == null) return;

        if (Application.isPlaying) Object.Destroy(existing);
        else Object.DestroyImmediate(existing);
    }
}

/// <summary>
/// 按钮悬停变白的自动挂载器：游戏启动后常驻，定时扫描场景里（含未激活）的所有 Button，
/// 给还没挂 UIHoverWhite 的按钮补上组件。找到新按钮就立刻加快扫描频率，稳定后逐步放慢，避免持续开销。
/// </summary>
public sealed class UIHoverWhiteSweeper : MonoBehaviour
{
    private const float MinInterval = 0.30f;
    private const float MaxInterval = 1.50f;
    private const float Step = 0.20f;

    private float nextScan;
    private float interval = MinInterval;

    /// <summary>启动时自动创建常驻扫描器（整个运行期只创建一次）。</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindSweeper() != null) return;
        GameObject go = new GameObject("UIHoverWhiteSweeper");
        DontDestroyOnLoad(go);
        go.AddComponent<UIHoverWhiteSweeper>();
    }

    private static UIHoverWhiteSweeper FindSweeper()
    {
        UIHoverWhiteSweeper[] all = UnityEngine.Object.FindObjectsOfType<UIHoverWhiteSweeper>(true);
        return all != null && all.Length > 0 ? all[0] : null;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        bool added = Scan();
        interval = added ? MinInterval : Mathf.Min(MaxInterval, interval + Step);
        nextScan = Time.unscaledTime + interval;
    }

    private static bool Scan()
    {
        Button[] buttons = UnityEngine.Object.FindObjectsOfType<Button>(true);
        bool added = false;
        for (int i = 0; i < buttons.Length; i++)
        {
            Button b = buttons[i];
            if (b == null) continue;
            GameObject go = b.gameObject;
            if (go == null) continue;
            if (go.GetComponent<UIHoverWhite>() != null) continue;
            // 自带悬停高亮（EventTrigger PointerEnter/Exit）或显式登记排除的按钮不动其颜色：
            // 这类按钮的状态底色与提亮逻辑自成一套，再被本组件接管会互相覆盖，长按滑动时灰度错乱。
            if (UIHoverWhite.IsExcluded(go)) continue;
            // 宽容点击不依赖 Graphic，没有 targetGraphic 的按钮同样要挂上（悬停变白自然退化为不生效）
            go.AddComponent<UIHoverWhite>();
            added = true;
        }
        return added;
    }
}
