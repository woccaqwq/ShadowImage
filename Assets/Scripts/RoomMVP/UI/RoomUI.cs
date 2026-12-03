using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class RoomUI : MonoBehaviour
{
    static readonly Color PanelColor = new Color(.075f, .088f, .109f, .96f);
    static readonly Color Surface = new Color(.112f, .126f, .151f, .96f);
    static readonly Color Border = new Color(.76f, .79f, .83f, .58f);
    static readonly Color Ink = new Color(.96f, .96f, .94f);
    static readonly Color Muted = new Color(.69f, .73f, .79f);
    static readonly Color Gold = new Color(1, .79f, .38f);
    static readonly Color Blue = new Color(.36f, .82f, .98f);
    static readonly Vector2 TopLeft = new Vector2(0, 1);
    static readonly Vector2 TopRight = Vector2.one;
    static readonly Vector2 BottomRight = new Vector2(1, 0);
    static readonly Vector2 Center = Vector2.one * .5f;

    public Canvas canvas;
    public RoomItemPreviews previews;

    readonly Dictionary<RoomFlowController.Mode, RectTransform> screens =
        new Dictionary<RoomFlowController.Mode, RectTransform>();
    Font font;
    RoomFlowController flow;
    RectTransform aim, notice, inventoryLeft, inventoryRight;
    Text aimText, noticeText, noticeSub, clueTitle, clueBody, speaker, dialogue;
    const string WorkbenchHelp = "Q/E 水平旋转   滚轮 上下旋转   [R] 重置本组   [Esc] 退出";
    Text workbenchHelp;
    Button workbenchBack;
    RectTransform projectionWindow, helpBar;
    RectTransform completeStatus;
    Image projectionBorder;
    RawImage projection, target, completion;
    Button itemTab, clueTab;
    Image itemTabLine, clueTabLine;
    RectTransform unreadDot;
    bool showingClues;
    int selectedItem, selectedClue;
    Vector2 clueScroll = Vector2.up;
    ScrollRect archiveScroll;
    public IEnumerable<MemoryItemConfig> InventoryItems => flow.Pool.Available;

    public void Initialize(RoomFlowController controller)
    {
        flow = controller;
        font = Font.CreateDynamicFontFromOSFont(new[]
        {
            "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial"
        }, 32);
        var root = (RectTransform)canvas.transform;
        foreach (RoomFlowController.Mode mode in Enum.GetValues(typeof(RoomFlowController.Mode)))
            screens.Add(mode, Fill(root, mode.ToString(), Vector2.zero, Vector2.one));
        BuildTitle(screens[RoomFlowController.Mode.Title]);
        BuildExplore(screens[RoomFlowController.Mode.Explore3D]);
        BuildInventory(screens[RoomFlowController.Mode.InventoryUI]);
        BuildClue(screens[RoomFlowController.Mode.ClueReaderUI]);
        BuildWorkbench(screens[RoomFlowController.Mode.PuzzleWorkbenchUI]);
        BuildDialogue(screens[RoomFlowController.Mode.ConsciousnessDialogueUI]);
        BuildPause(screens[RoomFlowController.Mode.Pause]);
        notice = Panel(At(root, "通知", new Vector2(.5f, .84f), Vector2.zero, new Vector2(1020, 91), Center),
            new Color(.03f, .039f, .05f, .88f), new Color(.79f, .73f, .58f, .25f));
        noticeText = Label(notice, "", 24, TextAnchor.MiddleCenter, new Color(1, .90f, .69f), 14, 29, 14, 8);
        noticeSub = Label(notice, "", 16, TextAnchor.MiddleCenter, Muted, 10, 7, 10, 58);
    }

    public void Show(RoomFlowController.Mode mode)
    {
        foreach (var screen in screens) screen.Value.gameObject.SetActive(screen.Key == mode);
    }

    void BuildTitle(RectTransform root)
    {
        root.gameObject.AddComponent<StylizedTitleScreen>().Initialize(flow, canvas, font);
    }

    void BuildExplore(RectTransform root)
    {
        var reticle = At(root, "准星", Center, Vector2.zero, new Vector2(24, 24), Center);
        Solid(At(reticle, "横线", Center, Vector2.zero, new Vector2(15, 1.5f), Center), Ink);
        Solid(At(reticle, "竖线", Center, Vector2.zero, new Vector2(1.5f, 15), Center), Ink);
        var controls = Panel(At(root, "探索操作", Vector2.zero, new Vector2(23, 24), new Vector2(635, 39), Vector2.zero),
            new Color(.025f, .032f, .04f, .85f), new Color(1, 1, 1, .15f));
        Label(controls, "[WASD] 移动   [F] 交互   [B] 背包   [Esc] 菜单", 21, TextAnchor.MiddleCenter, Ink);
        aim = Panel(At(root, "瞄准提示", Center, Vector2.zero, new Vector2(520, 82), new Vector2(.5f, 0)),
            new Color(.025f, .032f, .04f, .92f), new Color(1, 1, 1, .22f));
        aimText = Label(aim, "", 22, TextAnchor.MiddleCenter, Ink, 13, 4, 13, 4);
    }

    public void SetAim(string message, Vector3 viewport)
    {
        bool visible = !string.IsNullOrEmpty(message) && viewport.z > 0;
        aim.gameObject.SetActive(visible);
        if (!visible) return;
        aim.anchorMin = aim.anchorMax = new Vector2(Mathf.Clamp(viewport.x, .20f, .80f),
            Mathf.Clamp(viewport.y, .25f, .78f));
        aimText.text = message;
        aim.sizeDelta = new Vector2(message.Contains("\n") ? 520 : 385, message.Contains("\n") ? 78 : 47);
    }

    public void SetNotice(string message, string sub)
    {
        notice.gameObject.SetActive(!string.IsNullOrEmpty(message));
        noticeText.text = message;
        noticeSub.text = sub;
        var rect = noticeText.rectTransform;
        rect.offsetMin = new Vector2(14, string.IsNullOrEmpty(sub) ? 8 : 29);
    }

    void BuildPause(RectTransform root)
    {
        var panel = Panel(At(root, "暂停面板", Center, Vector2.zero, new Vector2(493, 466), Center));
        Label(panel, "治疗暂停", 37, TextAnchor.UpperCenter, Ink, 15, 0, 15, 42);
        Label(panel, flow.config.patient + " · 患者房间", 19, TextAnchor.UpperCenter, Muted, 18, 0, 18, 91);
        Solid(At(panel, "分隔", TopLeft, new Vector2(49, -132), new Vector2(395, 1), TopLeft), Border * .55f);
        Emphasize(Action(panel, "继续治疗", 49, 161, 395, 58, flow.Resume), true);
        Action(panel, "返回标题", 49, 236, 395, 58, flow.ReturnToTitle);
        Action(panel, "退出治疗", 49, 311, 395, 58, flow.Quit);
        Label(panel, "[Esc] 返回房间", 18, TextAnchor.LowerCenter, Muted, 20, 27, 20, 0);
    }

    void BuildClue(RectTransform root)
    {
        var panel = Panel(Fill(root, "线索查阅", new Vector2(.285f, .25f), new Vector2(.715f, .75f)));
        Solid(Fill(panel, "蓝色强调", Vector2.zero, Vector2.up, new Vector2(1, 0), new Vector2(5, 0)), Blue);
        clueTitle = Label(panel, "", 31, TextAnchor.UpperLeft, Ink, 42, 0, 33, 40);
        Solid(Fill(panel, "分隔", TopLeft, TopRight, new Vector2(42, -99), new Vector2(-42, -98)), Border * .5f);
        clueBody = Label(panel, "", 24, TextAnchor.UpperLeft, Ink, 42, 92, 42, 127);
        var tag = Panel(At(panel, "归档标识", Vector2.zero, new Vector2(41, 32), new Vector2(287, 34), Vector2.zero),
            new Color(.08f, .19f, .22f), new Color(.31f, .64f, .76f, .65f));
        Label(tag, "已自动归档至背包 · 线索页", 17, TextAnchor.MiddleCenter, Blue);
        Label(panel, "[F] / [Esc] 关闭", 18, TextAnchor.LowerRight, Muted, 0, 41, 41, 0);
    }

    public void ShowClue(ClueConfig clue)
    {
        clueTitle.text = "线索记录 · " + clue.title;
        clueBody.text = clue.body;
    }

    void BuildDialogue(RectTransform root)
    {
        var panel = Panel(Fill(root, "意识对话", new Vector2(.13f, .045f), new Vector2(.87f, .25f)),
            new Color(.064f, .077f, .102f, .97f), Border);
        Solid(Fill(panel, "暖金强调", Vector2.zero, Vector2.up, new Vector2(1, 0), new Vector2(5, 0)), Gold);
        speaker = Label(panel, "", 27, TextAnchor.UpperLeft, Gold, 37, 0, 30, 24);
        speaker.fontStyle = FontStyle.Bold;
        dialogue = Label(panel, "", 25, TextAnchor.UpperLeft, Ink, 37, 37, 43, 69);
        Label(panel, "[左键 / 空格] 继续", 18, TextAnchor.LowerRight, Muted, 0, 15, 32, 0);
    }

    public void ShowDialogue(string patient, string line)
    {
        speaker.text = "患者意识 · " + patient;
        dialogue.text = line;
    }

    void BuildWorkbench(RectTransform root)
    {
        var window = At(root, "投影视口", Vector2.zero, new Vector2(28, 25), new Vector2(444, 278), Vector2.zero);
        projectionWindow = window;
        projectionBorder = Solid(window, Border, true);
        var display = Fill(window, "显示区", Vector2.zero, Vector2.one, Vector2.one * 2, -Vector2.one * 2);
        projection = Raw(Fill(display, "实时投影", Vector2.zero, Vector2.one));
        target = Raw(Fill(display, "目标剪影", Vector2.zero, Vector2.one));
        completion = Raw(Fill(display, "完成图", Vector2.zero, Vector2.one));
        Label(display, "投影", 23, TextAnchor.UpperLeft, Ink, 11, 0, 0, 8);
        var help = Panel(At(root, "解谜操作", BottomRight, new Vector2(-23, 24), new Vector2(670, 42), BottomRight),
            new Color(.025f, .032f, .04f, .85f), new Color(1, 1, 1, .15f));
        helpBar = help;
        help.GetComponent<Image>().raycastTarget = true;
        var navigation = At(root, "工作台导航", TopRight, new Vector2(-24, -24), new Vector2(112, 44), TopRight);
        workbenchBack = Action(navigation, "返回", 0, 0, 112, 44, flow.ClosePanel);
        workbenchHelp = Label(help, WorkbenchHelp,
            21, TextAnchor.MiddleCenter, Ink);
        completeStatus = Panel(At(root, "拼合完成", new Vector2(.69f, .24f), Vector2.zero, new Vector2(340, 48), Center),
            new Color(.06f, .055f, .046f, .94f), Gold);
        Label(completeStatus, "拼合完成 · 正在3D具现...", 22, TextAnchor.MiddleCenter, Gold);
    }

    public void ShowWorkbench(ProjectionGroupConfig group, RenderTexture render)
    {
        projection.texture = render;
        target.texture = group.targetSilhouette;
        completion.texture = group.completedImage;
        UpdateReveal(false, 0);
    }

    public bool BlocksWorkbenchPointer(Vector2 pointer) =>
        RectTransformUtility.RectangleContainsScreenPoint(projectionWindow, pointer) ||
        RectTransformUtility.RectangleContainsScreenPoint(helpBar, pointer) ||
        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)workbenchBack.transform, pointer);

    public void UpdateReveal(bool revealing, float fraction, string rotationFeedback = null)
    {
        workbenchBack.interactable = !revealing;
        workbenchHelp.text = rotationFeedback ?? WorkbenchHelp;
        completeStatus.gameObject.SetActive(revealing);
        projectionBorder.color = Color.Lerp(Border, Gold, revealing ? .4f + .6f * fraction : 0);
        completion.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, fraction));
        target.color = new Color(1, 1, 1, 1 - fraction);
        workbenchHelp.color = revealing ? new Color(.65f, .66f, .68f, .48f) : Ink;
    }

    void BuildInventory(RectTransform root)
    {
        var panel = Panel(Fill(root, "背包面板", new Vector2(.105f, .125f), new Vector2(.895f, .89f)));
        itemTab = Tab(panel, "物品", 43, () => SelectTab(false), Gold, out itemTabLine);
        clueTab = Tab(panel, "线索", 157, () => SelectTab(true), Blue, out clueTabLine);
        unreadDot = At(panel, "线索未读", TopLeft, new Vector2(252, -30), new Vector2(8, 8), Center);
        Solid(unreadDot, Blue);
        Solid(Fill(panel, "页签分隔", TopLeft, TopRight, new Vector2(43, -89), new Vector2(-43, -88)), Border * .42f);
        inventoryLeft = Fill(panel, "列表", Vector2.zero, new Vector2(.61f, 1), new Vector2(43, 25), new Vector2(-25, -111));
        inventoryRight = Fill(panel, "详情", new Vector2(.61f, 0), Vector2.one, new Vector2(26, 24), new Vector2(-36, -111));
        Solid(Fill(panel, "双栏分隔", new Vector2(.61f, 0), new Vector2(.61f, 1), new Vector2(0, 1), new Vector2(1, -89)), Border * .42f);
        var footer = At(root, "关闭提示", new Vector2(.895f, .125f), new Vector2(0, -9), new Vector2(360, 40), TopRight);
        Label(footer, "[B] / [Esc] 返回探索", 19, TextAnchor.MiddleRight, Muted);
    }

    public void OpenInventory()
    {
        selectedItem = 0;
        selectedClue = 0;
        clueScroll = Vector2.up;
        archiveScroll = null;
        SelectTab(false);
    }

    void SelectTab(bool clues)
    {
        if (showingClues && archiveScroll) clueScroll = archiveScroll.normalizedPosition;
        showingClues = clues;
        if (clues) flow.Pool.Unread = false;
        unreadDot.gameObject.SetActive(flow.Pool.Unread);
        itemTabLine.enabled = !clues;
        clueTabLine.enabled = clues;
        itemTab.GetComponentInChildren<Text>().color = clues ? Muted : Ink;
        clueTab.GetComponentInChildren<Text>().color = clues ? Ink : Muted;
        RenderInventory();
    }

    void RenderInventory()
    {
        Clear(inventoryLeft);
        Clear(inventoryRight);
        archiveScroll = null;
        if (showingClues) RenderArchive();
        else RenderItems();
    }

    void RenderItems()
    {
        var items = InventoryItems.ToArray();
        for (int i = 0; i < Mathf.Max(12, items.Length); i++)
        {
            int index = i;
            float x = (i % 4) * .25f;
            float y = 1 - (i / 4) * .27f;
            var cell = Fill(inventoryLeft, "物品槽", new Vector2(x, y - .27f), new Vector2(x + .25f, y),
                new Vector2(4, 7), new Vector2(-5, -3));
            if (i >= items.Length)
            {
                Panel(cell, new Color(.113f, .126f, .146f, .32f), new Color(.65f, .68f, .74f, .13f));
                continue;
            }
            var button = ButtonOn(cell, () =>
            {
                selectedItem = index;
                RenderInventory();
            });
            Emphasize(button, selectedItem == i);
            var well = Fill(cell, "图标区域", new Vector2(.10f, .20f), new Vector2(.90f, .98f));
            var icon = Raw(Fill(well, "3D 图标", Vector2.zero, Vector2.one));
            icon.texture = previews.Get(items[i]);
            icon.GetComponent<RectTransform>().gameObject.AddComponent<AspectRatioFitter>().aspectMode =
                AspectRatioFitter.AspectMode.FitInParent;
            Label(cell, items[i].title, 17, TextAnchor.LowerCenter, Muted, 5, 9, 5, 0);
        }
        if (items.Length == 0)
        {
            Label(inventoryRight, "还没有收录记忆物件。\n靠近并正对黄色高光物件，按 [F] 收录。",
                23, TextAnchor.UpperLeft, Muted);
            return;
        }

        var item = items[selectedItem];
        var previewWell = Fill(inventoryRight, "预览区域", new Vector2(.17f, .47f), new Vector2(.83f, 1));
        var preview = Raw(Fill(previewWell, "3D 预览", Vector2.zero, Vector2.one));
        preview.texture = previews.Get(item);
        preview.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        var details = Fill(inventoryRight, "物件描述", Vector2.zero, new Vector2(1, .47f));
        Label(details, item.title, 30, TextAnchor.UpperLeft, Ink).fontStyle = FontStyle.Bold;
        var tag = Panel(At(details, "物件状态", TopLeft, new Vector2(0, -47), new Vector2(124, 30), TopLeft),
            new Color(.23f, .19f, .115f), Gold * .65f);
        Label(tag, "备选池可用", 17, TextAnchor.MiddleCenter, Gold);
        Label(details, item.description, 21, TextAnchor.UpperLeft, Ink, 0, 0, 0, 99);
    }

    void RenderArchive()
    {
        var archive = flow.Pool.Archive;
        if (archive.Count == 0)
        {
            Label(inventoryRight, "还没有归档线索。", 23, TextAnchor.UpperLeft, Muted);
            return;
        }
        var list = Fill(inventoryLeft, "可滚动档案", Vector2.zero, Vector2.one);
        archiveScroll = list.gameObject.AddComponent<ScrollRect>();
        archiveScroll.horizontal = false;
        archiveScroll.movementType = ScrollRect.MovementType.Clamped;
        archiveScroll.scrollSensitivity = 36;
        var viewport = Fill(list, "裁切区", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22, 0));
        viewport.gameObject.AddComponent<RectMask2D>();
        archiveScroll.viewport = viewport;
        var contents = Fill(viewport, "归档卡片", TopLeft, TopRight, new Vector2(0, -archive.Count * 91), Vector2.zero);
        contents.pivot = TopLeft;
        archiveScroll.content = contents;
        var track = Fill(list, "滚动条", BottomRight, TopRight, new Vector2(-9, 0), Vector2.zero);
        Solid(track, new Color(.23f, .26f, .30f));
        var handle = Fill(track, "滑块", Vector2.zero, Vector2.one);
        var handleImage = Solid(handle, Border, true);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        archiveScroll.verticalScrollbar = scrollbar;

        for (int i = 0; i < archive.Count; i++)
        {
            int index = i;
            var entry = archive[i];
            var accent = Blue;
            var card = Fill(contents, "归档 · " + entry.title, TopLeft, TopRight,
                new Vector2(2, -i * 91 - 79), new Vector2(-3, -i * 91 - 2));
            var button = ButtonOn(card, () =>
            {
                clueScroll = archiveScroll.normalizedPosition;
                selectedClue = index;
                RenderInventory();
            });
            Emphasize(button, selectedClue == i, accent);
            Solid(At(card, "分类色", TopLeft, new Vector2(14, -28), new Vector2(7, 7), Center), accent);
            Label(card, entry.title, 21, TextAnchor.UpperLeft, Ink, 28, 0, 115, 14);
            Label(card, "已归档 · " + (i + 1).ToString("D2"), 16, TextAnchor.LowerLeft, Muted, 28, 10, 0, 0);
            Label(card, "文本线索", 16, TextAnchor.UpperRight, accent, 0, 0, 15, 17);
        }
        Canvas.ForceUpdateCanvases();
        archiveScroll.normalizedPosition = clueScroll;
        var current = archive[selectedClue];
        var color = Blue;
        Label(inventoryRight, "文本线索", 19, TextAnchor.UpperLeft, color);
        Label(inventoryRight, current.title, 30, TextAnchor.UpperLeft, Ink, 0, 0, 0, 44).fontStyle = FontStyle.Bold;
        Label(inventoryRight, current.body, 22, TextAnchor.UpperLeft, Ink, 0, 190, 0, 108);
        if (string.IsNullOrEmpty(current.relatedHint)) return;
        var hint = Panel(Fill(inventoryRight, "关联提示", new Vector2(0, .10f), new Vector2(1, .38f)), Surface, Border * .45f);
        Label(hint, "关联提示", 18, TextAnchor.UpperLeft, color, 17, 0, 17, 13);
        Label(hint, current.relatedHint, 19, TextAnchor.UpperLeft, Ink, 17, 12, 17, 44);
    }

    Button Action(RectTransform parent, string title, float x, float y, float width, float height, UnityEngine.Events.UnityAction action)
    {
        var rect = At(parent, title, TopLeft, new Vector2(x, -y), new Vector2(width, height), TopLeft);
        var button = ButtonOn(rect, action);
        Label(rect, title, 26, TextAnchor.MiddleCenter, action != null ? Ink : Muted * .6f);
        return button;
    }

    Button Tab(RectTransform parent, string title, float x, UnityEngine.Events.UnityAction action, Color accent, out Image underline)
    {
        var rect = At(parent, title, TopLeft, new Vector2(x, -18), new Vector2(104, 56), TopLeft);
        Solid(rect, Color.clear, true);
        var text = Label(rect, title, 26, TextAnchor.MiddleCenter, Muted);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        button.onClick.AddListener(action);
        underline = Solid(Fill(rect, "选中下划线", new Vector2(.13f, 0), new Vector2(.87f, 0), Vector2.zero, new Vector2(0, 3)), accent);
        return button;
    }

    static Button ButtonOn(RectTransform rect, UnityEngine.Events.UnityAction action)
    {
        Solid(rect, Border, true);
        var surface = Solid(Fill(rect, "底板", Vector2.zero, Vector2.one, Vector2.one, -Vector2.one), Surface);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        button.interactable = action != null;
        var colors = button.colors;
        colors.highlightedColor = new Color(.98f, .87f, .67f);
        colors.pressedColor = new Color(.8f, .7f, .53f);
        colors.disabledColor = new Color(.65f, .65f, .65f, 1);
        button.colors = colors;
        if (action != null) button.onClick.AddListener(action);
        return button;
    }

    static void Emphasize(Button button, bool focused, Color? accent = null)
    {
        var color = accent ?? Gold;
        button.GetComponent<Image>().color = focused ? color : Border;
        button.targetGraphic.color = focused ? Color.Lerp(Surface, color, .12f) : Surface;
    }

    static void Lock(Button button)
    {
        var icon = At((RectTransform)button.transform, "锁", BottomRight, new Vector2(-28, 31), new Vector2(17, 21), Center);
        var color = new Color(.55f, .59f, .64f, .58f);
        button.GetComponent<Image>().color = new Color(.58f, .61f, .64f, .37f);
        Panel(Fill(icon, "锁梁", new Vector2(.20f, .36f), new Vector2(.8f, 1)), Surface, color);
        Solid(Fill(icon, "锁身", Vector2.zero, new Vector2(1, .57f)), color);
    }

    static RectTransform Panel(RectTransform rect) => Panel(rect, PanelColor, Border);

    static RectTransform Panel(RectTransform rect, Color fill, Color outline)
    {
        Solid(rect, outline);
        Solid(Fill(rect, "底板", Vector2.zero, Vector2.one, Vector2.one, -Vector2.one), fill);
        return rect;
    }

    Text LabelAt(RectTransform parent, string text, int size, Vector2 anchor, float x, float y, float width, float height, Color color)
    {
        var rect = At(parent, text, anchor, new Vector2(x, -y), new Vector2(width, height), TopLeft);
        return MakeText(rect, text, size, TextAnchor.MiddleLeft, color);
    }

    Text Label(RectTransform parent, string text, int size, TextAnchor anchor, Color color,
        float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        var rect = Fill(parent, "文字", Vector2.zero, Vector2.one, new Vector2(left, bottom), new Vector2(-right, -top));
        return MakeText(rect, text, size, anchor, color);
    }

    Text MakeText(RectTransform rect, string value, int size, TextAnchor anchor, Color color)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.text = value;
        text.alignment = anchor;
        text.lineSpacing = 1.2f;
        text.raycastTarget = false;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static RawImage Raw(RectTransform rect)
    {
        var image = rect.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        return image;
    }

    static Image Solid(RectTransform rect, Color color, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    static RectTransform At(RectTransform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Vector2 pivot)
    {
        var rect = Fill(parent, name, anchor, anchor);
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        return rect;
    }

    static RectTransform Fill(RectTransform parent, string name, Vector2 min, Vector2 max,
        Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    static void Clear(RectTransform parent)
    {
        foreach (Transform child in parent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    void OnDestroy()
    {
        if (font) Destroy(font);
    }
}
