using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class StylizedTitleScreen : MonoBehaviour
{
    const float CycleDuration = 14.5f;

    static readonly Color WarmIvory = new Color(0.97f, 0.95f, 0.91f, 1f);
    static readonly Color SoftSilver = new Color(0.84f, 0.87f, 0.91f, 0.74f);
    static readonly Color MutedInk = new Color(0.75f, 0.79f, 0.84f, 0.44f);
    static readonly Color GoldAccent = new Color(0.96f, 0.80f, 0.48f, 1f);
    static readonly Color CyanAccent = new Color(0.50f, 0.83f, 0.95f, 1f);

    static readonly int PropTime = Shader.PropertyToID("_TimeSec");
    static readonly int PropPalette = Shader.PropertyToID("_Palette");
    static readonly int PropParallax = Shader.PropertyToID("_Parallax");
    static readonly int PropFusion = Shader.PropertyToID("_Fusion");
    static readonly int PropMaterialize = Shader.PropertyToID("_Materialize");
    static readonly int PropHoverGlow = Shader.PropertyToID("_HoverGlow");

    RoomFlowController flow;
    RectTransform rootRect;
    Font uiFont;
    Font serifFont;

    Material backdropMat;
    Texture2D fadeRightTex;
    Sprite fadeRightSprite;
    StylizedTitleGraphic vectorStage;
    Text titleLabel;
    Text memoryQuote;
    RectTransform quoteRect;
    RectTransform archiveModal;

    float cycleTime = 2.6f;
    Vector2 camParallax;
    float hoverGlow;
    int hoverCount;

    StylizedTitleGraphic.PieceState[] pieces;
    StylizedTitleGraphic.DustMote[] dust;
    StylizedTitleGraphic.Firefly[] fireflies;

    readonly List<NavItemVisual> navItems = new List<NavItemVisual>();

    sealed class NavItemVisual
    {
        public RectTransform rect;
        public RectTransform diamond;
        public Image diamondImg;
        public Image washImg;
        public RectTransform underline;
        public Text label;
        public bool isPrimary;
        public bool isMuted;
        public bool hovered;
        public float anim;
    }

    sealed class NavHoverBridge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<bool> OnHoverChanged;
        public void OnPointerEnter(PointerEventData eventData) => OnHoverChanged?.Invoke(true);
        public void OnPointerExit(PointerEventData eventData) => OnHoverChanged?.Invoke(false);
    }

    public void Initialize(RoomFlowController controller, Canvas canvas, Font bodyFont)
    {
        flow = controller;
        uiFont = bodyFont;
        rootRect = (RectTransform)transform;

        serifFont = Font.CreateDynamicFontFromOSFont(new[]
        {
            "STSong", "Songti SC", "SimSun", "NSimSun", "FangSong",
            "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Arial"
        }, 48);
        if (!serifFont || !serifFont.HasCharacter('浮') || !serifFont.HasCharacter('掠'))
        {
            if (serifFont) Destroy(serifFont);
            serifFont = null;
        }

        InitParticles();
        pieces = BuildWatchPieces();
        BuildVisualHierarchy();
        StepSimulation(0f);
    }

    void OnEnable()
    {
        hoverCount = 0;
        if (archiveModal) archiveModal.gameObject.SetActive(false);
    }

    void OnDisable()
    {
        hoverCount = 0;
    }

    void OnDestroy()
    {
        if (backdropMat) Destroy(backdropMat);
        if (fadeRightSprite) Destroy(fadeRightSprite);
        if (fadeRightTex) Destroy(fadeRightTex);
        if (serifFont) Destroy(serifFont);
    }

    Font HeadingFont => serifFont ? serifFont : uiFont;

    void EnsureFadeSprite()
    {
        if (fadeRightSprite) return;
        const int w = 64;
        fadeRightTex = new Texture2D(w, 1, TextureFormat.RGBA32, false);
        fadeRightTex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color[w];
        for (int i = 0; i < w; i++)
        {
            float t = i / (float)(w - 1);
            px[i] = new Color(1f, 1f, 1f, Mathf.Pow(1f - t, 1.6f));
        }
        fadeRightTex.SetPixels(px);
        fadeRightTex.Apply();
        fadeRightSprite = Sprite.Create(fadeRightTex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
    }

    void InitParticles()
    {
        var rng = new System.Random(20261129);
        dust = new StylizedTitleGraphic.DustMote[64];
        for (int i = 0; i < dust.Length; i++)
        {
            dust[i] = new StylizedTitleGraphic.DustMote
            {
                x = (float)rng.NextDouble() * StylizedTitleGraphic.LogicalWidth,
                y = (float)rng.NextDouble() * StylizedTitleGraphic.LogicalHeight,
                r = 0.6f + (float)rng.NextDouble() * 2.1f,
                vx = 3f + (float)rng.NextDouble() * 8.5f,
                vy = -3.2f + (float)rng.NextDouble() * 5.8f,
                alpha = 0.14f + (float)rng.NextDouble() * 0.54f,
                bokeh = rng.NextDouble() > 0.78,
                phase = (float)rng.NextDouble() * Mathf.PI * 2f
            };
        }

        fireflies = new StylizedTitleGraphic.Firefly[32];
        for (int i = 0; i < fireflies.Length; i++)
        {
            fireflies[i] = new StylizedTitleGraphic.Firefly
            {
                offset = i / 32f,
                arcBias = ((float)rng.NextDouble() - 0.5f) * 56f,
                speed = 0.36f + (float)rng.NextDouble() * 0.34f,
                r = 1.1f + (float)rng.NextDouble() * 2.0f
            };
        }
    }

    static StylizedTitleGraphic.PieceState[] BuildWatchPieces()
    {
        return new[]
        {
            MakePiece(0, "disc",     -0.64f, -0.46f, 1.32f,  0.55f,  0.00f,  0.06f, 1.8f, 4.1f),
            MakePiece(1, "crown",     0.58f, -0.42f, 0.85f,  1.48f,  0.00f, -0.52f, 3.8f, 6.0f),
            MakePiece(2, "crescent", -0.52f,  0.52f, 1.10f, -1.10f,  0.00f,  0.52f, 5.7f, 7.7f)
        };
    }

    static StylizedTitleGraphic.PieceState MakePiece(
        int id, string shape,
        float su, float sv, float sy, float sp,
        float tu, float tv, float a0, float a1)
    {
        return new StylizedTitleGraphic.PieceState
        {
            id = id, shape = shape,
            startU = su, startV = sv, startYaw = sy, startPitch = sp,
            targetU = tu, targetV = tv,
            u = su, v = sv, yaw = sy, pitch = sp,
            snapped = false, flash = 0f,
            alignStart = a0, alignEnd = a1
        };
    }

    void BuildVisualHierarchy()
    {
        EnsureFadeSprite();

        // 1. Fullscreen GPU Stylized Backdrop (Dusk Amber)
        var bgRect = Fill(rootRect, "唯美背景画布");
        var bgImage = bgRect.gameObject.AddComponent<RawImage>();
        bgImage.raycastTarget = false;
        var shader = Shader.Find("RoomMVP/Stylized Title Backdrop");
        if (shader)
        {
            backdropMat = new Material(shader);
            bgImage.material = backdropMat;
            bgImage.color = Color.white;
        }
        else
        {
            bgImage.color = new Color(0.055f, 0.082f, 0.133f, 1f);
        }

        // 2. Hardware-Accelerated Animated Vector Art Stage (Pocket Watch Core Gameplay)
        var vecRect = Fill(rootRect, "光影演绎层");
        vectorStage = vecRect.gameObject.AddComponent<StylizedTitleGraphic>();
        vectorStage.raycastTarget = false;
        vectorStage.Dust = dust;
        vectorStage.Fireflies = fireflies;
        vectorStage.Pieces = pieces;

        // 3. Poetic Memory Quote floating above the desk manifestation spot
        quoteRect = At(rootRect, "记忆微语", new Vector2(0.61f, 0.25f), Vector2.zero, new Vector2(560, 44), new Vector2(0.5f, 0.5f));
        memoryQuote = MakeText(quoteRect, "“三点一刻的滴答声，终于再次响起……”", HeadingFont, 21, TextAnchor.MiddleCenter, new Color(0.99f, 0.96f, 0.89f, 0f));
        var quoteShadow = memoryQuote.gameObject.AddComponent<Shadow>();
        quoteShadow.effectColor = new Color(0.95f, 0.78f, 0.44f, 0.45f);
        quoteShadow.effectDistance = new Vector2(0, -1.5f);

        // 4. Clean Left Title Block & Editorial Minimalist Menu
        var leftBlock = At(rootRect, "标题与入口", new Vector2(0.055f, 0.88f), Vector2.zero, new Vector2(460, 700), new Vector2(0, 1));

        // Main Title ("浮光掠影" - single Text for WhiteboxRoomChecks)
        var titleRect = At(leftBlock, "游戏标题", new Vector2(0, 1), new Vector2(0, 0), new Vector2(460, 118), new Vector2(0, 1));
        titleLabel = MakeText(titleRect, "浮光掠影", HeadingFont, 86, TextAnchor.MiddleLeft, WarmIvory);
        var titleGlow = titleLabel.gameObject.AddComponent<Shadow>();
        titleGlow.effectColor = new Color(0.96f, 0.80f, 0.48f, 0.30f);
        titleGlow.effectDistance = new Vector2(0, -3f);

        // Golden Hairline + Diamond Ornament + English Subtitle
        var ornRow = At(leftBlock, "标题装饰", new Vector2(0, 1), new Vector2(4, -124), new Vector2(430, 26), new Vector2(0, 1));
        var hairImg = Solid(At(ornRow, "细金线", new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(48, 1.5f), new Vector2(0, 0.5f)),
            new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.85f));
        hairImg.sprite = fadeRightSprite;
        var dia = At(ornRow, "金菱", new Vector2(0, 0.5f), new Vector2(56, 0), new Vector2(7, 7), new Vector2(0.5f, 0.5f));
        dia.localRotation = Quaternion.Euler(0, 0, 45f);
        Solid(dia, new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.88f));
        MakeText(At(ornRow, "英文副标", new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(340, 24), new Vector2(0, 0.5f)),
            "FLEETING LIGHT & SHADOW", uiFont, 15, TextAnchor.MiddleLeft, new Color(0.86f, 0.83f, 0.78f, 0.68f));

        // Editorial Minimalist Vertical Menu
        AddPoeticNav(leftBlock, "开始治疗", "开始治疗", null, 214, true, false, () => flow.StartTreatment());
        AddPoeticNav(leftBlock, "继续治疗", "继续治疗", "· 未存档", 286, false, true, null);
        AddPoeticNav(leftBlock, "患者档案", "患者档案", "Ⅰ / Ⅵ", 358, false, false, OpenArchive);
        AddPoeticNav(leftBlock, "退出治疗", "退出治疗", null, 430, false, false, () => flow.Quit());

        // 5. Translucent Patient Archive Modal
        BuildArchiveModal();
    }

    void AddPoeticNav(RectTransform parent, string objectName, string title, string subTag, float y, bool primary, bool muted, UnityEngine.Events.UnityAction onClick)
    {
        var rect = At(parent, objectName, new Vector2(0, 1), new Vector2(0, -y), new Vector2(330, 56), new Vector2(0, 1));
        var hit = Solid(rect, Color.clear, true);

        var washRect = Fill(rect, "柔光底", new Vector2(0, 4), new Vector2(-20, -4));
        var wash = Solid(washRect, new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, primary ? 0.16f : 0f));
        wash.sprite = fadeRightSprite;

        var diaRect = At(rect, "菱标", new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(9, 9), new Vector2(0.5f, 0.5f));
        diaRect.localRotation = Quaternion.Euler(0, 0, 45f);
        var diaImg = Solid(diaRect, primary ? GoldAccent : new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, muted ? 0.25f : 0.45f));

        var ulRect = At(rect, "金线下划", new Vector2(0, 0), new Vector2(12, 3), new Vector2(primary ? 245 : 0, 1.5f), new Vector2(0, 0));
        var ulImg = Solid(ulRect, new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.85f));
        ulImg.sprite = fadeRightSprite;

        var label = MakeText(Fill(rect, "文字", new Vector2(36, 0), new Vector2(-10, 0)),
            title, HeadingFont, 29, TextAnchor.MiddleLeft, primary ? WarmIvory : (muted ? MutedInk : SoftSilver));

        if (!string.IsNullOrEmpty(subTag))
        {
            MakeText(At(rect, "副标签", new Vector2(0, 0.5f), new Vector2(174, -1), new Vector2(130, 26), new Vector2(0, 0.5f)),
                subTag, uiFont, 15, TextAnchor.MiddleLeft,
                muted ? new Color(0.75f, 0.79f, 0.84f, 0.36f) : new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.78f));
        }

        var btn = rect.gameObject.AddComponent<Button>();
        btn.targetGraphic = hit;
        btn.transition = Selectable.Transition.None;
        btn.interactable = onClick != null;
        if (onClick != null) btn.onClick.AddListener(onClick);

        var item = new NavItemVisual
        {
            rect = rect,
            diamond = diaRect,
            diamondImg = diaImg,
            washImg = wash,
            underline = ulRect,
            label = label,
            isPrimary = primary,
            isMuted = muted
        };
        navItems.Add(item);

        var hover = rect.gameObject.AddComponent<NavHoverBridge>();
        hover.OnHoverChanged = entered =>
        {
            item.hovered = entered;
            hoverCount = Mathf.Max(0, hoverCount + (entered ? 1 : -1));
        };
    }

    void BuildArchiveModal()
    {
        archiveModal = Fill(rootRect, "患者档案弹窗");
        Solid(archiveModal, new Color(0.03f, 0.05f, 0.09f, 0.78f), true);

        var card = At(archiveModal, "档案卡片", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 490), new Vector2(0.5f, 0.5f));
        Solid(card, new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.32f));
        Solid(Fill(card, "底板", Vector2.one * 1.5f, -Vector2.one * 1.5f), new Color(0.075f, 0.110f, 0.165f, 0.97f));

        MakeText(At(card, "标题", new Vector2(0, 1), new Vector2(36, -28), new Vector2(380, 42), new Vector2(0, 1)),
            "患者记忆档案", HeadingFont, 32, TextAnchor.MiddleLeft, WarmIvory);
        MakeText(At(card, "副标", new Vector2(0, 1), new Vector2(36, -72), new Vector2(460, 26), new Vector2(0, 1)),
            "六扇沉睡的心扉 · 潜意识诊疗记录", uiFont, 17, TextAnchor.MiddleLeft, new Color(0.62f, 0.70f, 0.78f, 0.9f));
        Solid(At(card, "分隔线", new Vector2(0, 1), new Vector2(36, -108), new Vector2(688, 1), new Vector2(0, 1)),
            new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.22f));

        var closeRect = At(card, "关闭档案", new Vector2(1, 1), new Vector2(-36, -34), new Vector2(104, 38), new Vector2(1, 1));
        Solid(closeRect, new Color(1f, 1f, 1f, 0.26f), true);
        var closeBg = Solid(Fill(closeRect, "底板", Vector2.one, -Vector2.one), new Color(0.11f, 0.15f, 0.21f, 0.92f));
        MakeText(Fill(closeRect, "文字"), "返回 [Esc]", uiFont, 16, TextAnchor.MiddleCenter, WarmIvory);
        var closeBtn = closeRect.gameObject.AddComponent<Button>();
        closeBtn.targetGraphic = closeBg;
        closeBtn.onClick.AddListener(() => archiveModal.gameObject.SetActive(false));

        var entries = new[]
        {
            ("壹 · 林屿", "停驻三点一刻的书房", "已治愈", 2),
            ("贰 · 苏晴", "未寄出纸鹤的阁楼",   "治疗中", 1),
            ("叁 · 陈默", "潮声回荡的琴室",     "登记中", 0),
            ("肆 · 顾宁", "雨夜灯塔观测台",     "登记中", 0),
            ("伍 · 周寻", "失焦胶片暗房",       "登记中", 0),
            ("陆 · 沈微", "初雪车站候车厅",     "登记中", 0)
        };

        for (int i = 0; i < entries.Length; i++)
        {
            int col = i % 2;
            int row = i / 2;
            float cx = 36f + col * 352f;
            float cy = -132f - row * 108f;
            var e = entries[i];
            var cell = At(card, "档案项_" + i, new Vector2(0, 1), new Vector2(cx, cy), new Vector2(334, 92), new Vector2(0, 1));
            Color border = e.Item4 == 2 ? new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, 0.52f)
                : e.Item4 == 1 ? new Color(CyanAccent.r, CyanAccent.g, CyanAccent.b, 0.52f)
                : new Color(1f, 1f, 1f, 0.12f);
            Color fill = e.Item4 == 2 ? new Color(0.11f, 0.16f, 0.22f, 0.88f)
                : e.Item4 == 1 ? new Color(0.09f, 0.14f, 0.21f, 0.88f)
                : new Color(0.065f, 0.095f, 0.14f, 0.62f);
            Solid(cell, border);
            Solid(Fill(cell, "底板", Vector2.one, -Vector2.one), fill);

            float textAlpha = e.Item4 == 0 ? 0.52f : 1f;
            MakeText(At(cell, "名", new Vector2(0, 1), new Vector2(18, -14), new Vector2(190, 32), new Vector2(0, 1)),
                e.Item1, HeadingFont, 23, TextAnchor.MiddleLeft, new Color(WarmIvory.r, WarmIvory.g, WarmIvory.b, textAlpha));
            MakeText(At(cell, "房", new Vector2(0, 0), new Vector2(18, 14), new Vector2(210, 24), new Vector2(0, 0)),
                e.Item2, uiFont, 15, TextAnchor.MiddleLeft, new Color(0.68f, 0.74f, 0.81f, textAlpha * 0.9f));

            Color tagCol = e.Item4 == 2 ? GoldAccent : e.Item4 == 1 ? CyanAccent : new Color(0.68f, 0.72f, 0.78f, 0.52f);
            var badge = At(cell, "态", new Vector2(1, 0.5f), new Vector2(-16, 0), new Vector2(76, 28), new Vector2(1, 0.5f));
            if (e.Item4 > 0)
            {
                Solid(badge, new Color(tagCol.r, tagCol.g, tagCol.b, 0.42f));
                Solid(Fill(badge, "底板", Vector2.one, -Vector2.one), new Color(tagCol.r * 0.22f, tagCol.g * 0.22f, tagCol.b * 0.22f, 0.9f));
            }
            MakeText(Fill(badge, "文字"), e.Item3, uiFont, 14, TextAnchor.MiddleCenter, tagCol);
        }

        archiveModal.gameObject.SetActive(false);
    }

    void OpenArchive()
    {
        if (archiveModal) archiveModal.gameObject.SetActive(true);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (archiveModal && archiveModal.gameObject.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            archiveModal.gameObject.SetActive(false);
            return;
        }
        StepSimulation(dt);
        AnimateMenuItems(dt);
    }

    StylizedTitleGraphic.SceneLayout ComputeLayout()
    {
        float px = camParallax.x * 15f;
        float py = camParallax.y * 9f;
        float fCx = 528f + px * 0.95f;
        float fCy = 224f + py * 0.85f;
        float wCx = 802f + px * 0.30f;
        float wCy = 214f + py * 0.30f;

        return new StylizedTitleGraphic.SceneLayout
        {
            px = px,
            py = py,
            proj = new Vector2(326f + px * 0.62f, 280f + py * 0.55f),
            deskSpot = new Vector2(586f + px * 0.80f, 448f + py * 0.58f),
            bookSpot = new Vector2(812f + px * 0.72f, 456f + py * 0.56f),
            frame = new StylizedTitleGraphic.Quad2D
            {
                tl = new Vector2(fCx - 86f, fCy - 90f),
                tr = new Vector2(fCx + 84f, fCy - 98f),
                br = new Vector2(fCx + 84f, fCy + 98f),
                bl = new Vector2(fCx - 86f, fCy + 90f),
                center = new Vector2(fCx, fCy)
            },
            wall = new StylizedTitleGraphic.Quad2D
            {
                tl = new Vector2(wCx - 98f, wCy - 102f),
                tr = new Vector2(wCx + 108f, wCy - 118f),
                br = new Vector2(wCx + 108f, wCy + 114f),
                bl = new Vector2(wCx - 98f, wCy + 96f),
                center = new Vector2(wCx, wCy)
            }
        };
    }

    static float SmoothStep(float e0, float e1, float x)
    {
        float t = Mathf.Clamp01((x - e0) / (e1 - e0));
        return t * t * (3f - 2f * t);
    }

    static float EaseInOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;

    void StepSimulation(float dt)
    {
        Vector2 targetPar = Vector2.zero;
        if (Screen.width > 0 && Screen.height > 0 && Input.mousePosition.x >= 0 && Input.mousePosition.x <= Screen.width &&
            Input.mousePosition.y >= 0 && Input.mousePosition.y <= Screen.height)
        {
            targetPar = new Vector2(
                Mathf.Clamp((Input.mousePosition.x / Screen.width - 0.5f) * 2f, -1f, 1f),
                Mathf.Clamp((0.5f - Input.mousePosition.y / Screen.height) * 2f, -1f, 1f));
        }
        camParallax = Vector2.Lerp(camParallax, targetPar, Mathf.Min(1f, dt * 4.2f));
        hoverGlow = Mathf.Lerp(hoverGlow, hoverCount > 0 ? 1f : 0f, Mathf.Min(1f, dt * 6f));

        cycleTime = (cycleTime + dt) % CycleDuration;
        float dissolve = SmoothStep(13.0f, 14.4f, cycleTime);
        int activeId = -1;

        for (int i = 0; i < pieces.Length; i++)
        {
            var p = pieces[i];
            if (cycleTime < p.alignStart)
            {
                p.u = p.startU + Mathf.Sin(cycleTime * 1.05f + p.id * 2.1f) * 0.045f;
                p.v = p.startV + Mathf.Cos(cycleTime * 1.2f + p.id) * 0.045f;
                p.yaw = p.startYaw + Mathf.Sin(cycleTime * 0.75f + p.id) * 0.14f;
                p.pitch = p.startPitch + Mathf.Cos(cycleTime * 0.65f + p.id) * 0.1f;
                p.snapped = false;
                p.flash = 0f;
            }
            else if (cycleTime <= p.alignEnd)
            {
                activeId = p.id;
                float k = EaseInOutCubic((cycleTime - p.alignStart) / (p.alignEnd - p.alignStart));
                p.u = Mathf.Lerp(p.startU, p.targetU, k);
                p.v = Mathf.Lerp(p.startV, p.targetV, k);
                p.yaw = Mathf.Lerp(p.startYaw, 0f, k);
                p.pitch = Mathf.Lerp(p.startPitch, 0f, k);
                p.snapped = k > 0.96f;
                p.flash = k > 0.93f ? Mathf.Clamp01((1f - k) / 0.07f) : 0f;
            }
            else if (dissolve > 0.001f)
            {
                float k = EaseInOutCubic(dissolve);
                p.u = Mathf.Lerp(p.targetU, p.startU, k);
                p.v = Mathf.Lerp(p.targetV, p.startV, k);
                p.yaw = Mathf.Lerp(0f, p.startYaw, k);
                p.pitch = Mathf.Lerp(0f, p.startPitch, k);
                p.snapped = false;
                p.flash = 0f;
            }
            else
            {
                p.u = p.targetU;
                p.v = p.targetV;
                p.yaw = 0f;
                p.pitch = 0f;
                p.snapped = true;
                p.flash = Mathf.Clamp01(1f - (cycleTime - p.alignEnd) * 1.7f);
            }
            pieces[i] = p;
        }

        float fusionAmt = 0f;
        if (cycleTime >= 7.8f && cycleTime < 13.0f) fusionAmt = SmoothStep(7.8f, 9.0f, cycleTime);
        else if (cycleTime >= 13.0f) fusionAmt = 1f - dissolve;

        float matAmt = 0f;
        if (cycleTime >= 9.6f && cycleTime < 13.0f) matAmt = SmoothStep(9.6f, 11.0f, cycleTime);
        else if (cycleTime >= 13.0f) matAmt = 1f - dissolve;

        for (int i = 0; i < dust.Length; i++)
        {
            var d = dust[i];
            d.x += d.vx * dt;
            d.y += (d.vy + Mathf.Sin(cycleTime * 1.1f + d.phase) * 3.5f) * dt;
            if (d.x > StylizedTitleGraphic.LogicalWidth + 15f) { d.x = -10f; d.y = (i * 37f) % (StylizedTitleGraphic.LogicalHeight * 0.85f); }
            if (d.y < -15f) d.y = StylizedTitleGraphic.LogicalHeight * 0.85f;
            if (d.y > StylizedTitleGraphic.LogicalHeight + 15f) d.y = 20f;
            dust[i] = d;
        }

        var layout = ComputeLayout();

        if (backdropMat)
        {
            backdropMat.SetFloat(PropTime, Time.unscaledTime);
            backdropMat.SetFloat(PropPalette, 0f);
            backdropMat.SetVector(PropParallax, new Vector4(camParallax.x, camParallax.y, 0f, 0f));
            backdropMat.SetFloat(PropFusion, fusionAmt);
            backdropMat.SetFloat(PropMaterialize, matAmt);
            backdropMat.SetFloat(PropHoverGlow, hoverGlow);
        }

        vectorStage.CycleTime = cycleTime;
        vectorStage.FusionAmount = fusionAmt;
        vectorStage.MaterializeAmount = matAmt;
        vectorStage.HoverGlow = hoverGlow;
        vectorStage.ActivePieceId = activeId;
        vectorStage.Layout = layout;
        vectorStage.Pieces = pieces;
        vectorStage.SetVerticesDirty();

        float shimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.15f);
        titleLabel.color = Color.Lerp(new Color(0.95f, 0.93f, 0.89f, 1f), new Color(1f, 0.94f, 0.80f, 1f), shimmer * 0.55f);

        float qAlpha = SmoothStep(0.22f, 0.86f, matAmt);
        memoryQuote.color = new Color(0.99f, 0.96f, 0.89f, qAlpha);
        float qAnchorX = layout.deskSpot.x / StylizedTitleGraphic.LogicalWidth;
        float qAnchorY = 1f - ((layout.deskSpot.y - 54f - matAmt * 8f) / StylizedTitleGraphic.LogicalHeight);
        quoteRect.anchorMin = quoteRect.anchorMax = new Vector2(qAnchorX, qAnchorY);
    }

    void AnimateMenuItems(float dt)
    {
        for (int i = 0; i < navItems.Count; i++)
        {
            var item = navItems[i];
            float target = item.hovered ? 1f : 0f;
            item.anim = Mathf.Lerp(item.anim, target, Mathf.Min(1f, dt * 10f));

            float baseWidth = item.isPrimary ? 218f : 0f;
            float targetWidth = item.isMuted ? 120f : 256f;
            item.underline.sizeDelta = new Vector2(Mathf.Lerp(baseWidth, targetWidth, item.anim), 1.5f);

            float washBase = item.isPrimary ? 0.16f : 0f;
            item.washImg.color = new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, Mathf.Lerp(washBase, item.isMuted ? 0.06f : 0.24f, item.anim));

            item.diamond.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(45f, 135f, item.anim));
            item.diamond.localScale = Vector3.one * Mathf.Lerp(1f, 1.18f, item.anim);
            Color baseDia = item.isPrimary ? GoldAccent : new Color(GoldAccent.r, GoldAccent.g, GoldAccent.b, item.isMuted ? 0.25f : 0.48f);
            item.diamondImg.color = Color.Lerp(baseDia, new Color(1f, 0.90f, 0.65f, 1f), item.anim);

            Color baseTxt = item.isPrimary ? WarmIvory : (item.isMuted ? MutedInk : SoftSilver);
            item.label.color = Color.Lerp(baseTxt, item.isMuted ? new Color(0.84f, 0.87f, 0.92f, 0.74f) : Color.white, item.anim);
            item.label.rectTransform.offsetMin = new Vector2(36f + item.anim * 8f, 0f);
        }
    }

    static RectTransform Fill(RectTransform parent, string name, Vector2 offsetMin = default, Vector2 offsetMax = default)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }

    static RectTransform At(RectTransform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, Vector2 pivot)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
        return rect;
    }

    static Image Solid(RectTransform rect, Color color, bool raycast = false)
    {
        var img = rect.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static Text MakeText(RectTransform rect, string value, Font font, int size, TextAnchor anchor, Color color)
    {
        var t = rect.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.color = color;
        t.text = value;
        t.alignment = anchor;
        t.lineSpacing = 1.15f;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
