# 白模素材与新建关卡调用指南

## 创建下一关

1. 在 Unity 2022.3.62f3c1 打开 **Tools → Whitebox Room → Create new level...**，保存为 `Assets/Scenes/L1.unity`（后续依次为 `L2.unity`、`L3.unity`……；白模示例关保留为 `L0.unity`）。菜单会打开新场景并创建独立的 `Levels/L1/Patient Room.asset`。场景名或数据目录已存在时会停止，避免覆盖关卡。
2. 直接运行可进入标题、开始探索空房间、打开背包和暂停。模板已连接房间外壳、灯光、出生点、玩家、UI 与工作台。每个场景保留一个 RoomSystems 和一个 WorkbenchStage。
3. 从 Furniture 拖入家具与灯具。在本关数据目录通过 **Create → Room MVP** 新建记忆物件、线索和投影组配置，按下方统一编号规范填写唯一 ID（`prerequisites` 与 `unlockItems` 同步引用对应编号），并将配置依次加入 Patient Room 的 Items、Clues、Groups。Patient、Dialogue 用于患者名称与关尾对话。
4. 从 Interactables 拖入节点，设置下表所列字段。将节点依次加入场景中 RoomSystems 的 Collectibles、Clues、Anchors 数组；将蓝色线索的「轮廓」Renderer 加入 Clue Outlines。编辑本关时保留场景实例覆盖，关卡数据保存在自己的 Levels 目录。
5. 在 WorkbenchStage → OperationPlane 下新建本组槽位父节点（如 `参考解 L1_Shadow_A`），放置 PuzzleSlot。给每个槽指定 Allowed Group，设置局部位置和旋转。在 RoomWorkbench 的 Puzzles 中添加组配置及其槽位数组。给组配置指定目标剪影、完成图、光线方向、前置组 ID 与解锁物件 ID。外围物件沿用 Staging Anchors；可同时收录的物件数量须在其容量内。
6. 运行并检查从收录、阅读、拼合、具现到关尾对话的闭环。工作台的物件规格取自 Memory Item 的 Group、Prefab 和 Scale。调整外围件形状时，同时核对房间内黄色模型、碰撞体和 Outline 引用。

## 命名规范（对齐《关卡设计模板》）

每关所有可交互元素、配置 ID 与资产名统一使用 **`L[关卡号]_类型_序号`**（白模示例关为 `L0`，后续关卡从 `L1` 起）：

| 类型 | 编号格式（ID / 资产名 / 场景节点） | 示例（以 `L0` 为例） | 说明 |
|---|---|---|---|
| 关卡 | `L[X]` | `L0.unity`、`Levels/L0/`、`PatientRoomConfig.id = L0` | 场景文件名、数据目录与主配置 ID 保持一致 |
| 光源 | `L[X]_Light_01` ... | `L0_Light_01`、`L0_Light_02` | 场景灯具节点（台灯、吊灯等） |
| 记忆物件（黄光） | `L[X]_Item_01` ... | `L0_Item_01` ~ `L0_Item_06` | `id`、`.asset` 与场景节点对齐；`title` 保留中文显示名 |
| 投影白模（白虚线） | `L[X]_Shadow_A`、`L[X]_Shadow_B` ... | `L0_Shadow_A`、`L0_Shadow_B` | 对应剪影/完成图：`L0_Shadow_A_Silhouette`、`L0_Shadow_A_Completed`；参考解父节点：`参考解 L0_Shadow_A` |
| 文本线索（蓝光） | `L[X]_Clue_01` ... | `L0_Clue_01` ~ `L0_Clue_03` | `id`、`.asset` 与场景节点对齐；`title` 保留中文标题 |

> 公共预制体与共享素材（`Prefabs/`、`Shared/`、`Assets/PuzzleGroups/`、`Assets/Prefabs/PuzzlePieces/`）不加关卡前缀；交互物描边子节点名 **`轮廓`** 由运行时/校验脚本引用，请勿修改。

## 资源位置

| 目录 | 内容 |
|---|---|
| Shared/Materials | 房间、家具、白模、纸张、具现物、黄蓝描边、虚线、投影接收幕和房间滤镜材质 |
| Shared/Textures、Shared/Rendering | Floor grid 网格贴图、Live projection 工作台投影纹理 |
| Levels/L0 | 白模示例关 `L0`：主配置、`L0_Shadow_A` / `L0_Shadow_B` 两组、`L0_Item_01`~`06` 共 6 个物件、`L0_Clue_01`~`03` 共 3 条蓝色文本线索、对应目标剪影和完成图 |
| Levels/Template | 空模板的 Patient Room 配置。新建菜单为每关创建自己的配置 |
| Prefabs/Systems、Furniture、Interactables | 下表所列预制体。基础几何体与规格继续使用 Assets/Prefabs/PuzzlePieces 和 Assets/PuzzleGroups |

## 可拖拽的 Prefab

| 目录 | 预制体与用途 |
|---|---|
| Systems | **RoomSystems** 封装流控、出生点、标题/对话相机，以及嵌套的 **Player** 和 **RoomUI**。RoomUI 自带 Canvas、EventSystem 与物品预览相机。单独组装时，给流控指定 Config、Room Fill 和 Workbench。**RoomShell** 为房间外壳，**WorkbenchStage** 为画框、比较相机、接收幕、灯光和外围锚点；单独拖入工作台时将其放在世界坐标 (0, -100, 0)。 |
| Furniture | **Desk、Bookshelf、Cabinet、RearTable、WallShelf、DeskLamp、PendantLamp**。**Clock** 和 **MusicBox** 为可单独摆放的具现模型。 |
| Interactables | **MemoryCube、MemoryCone、MemorySphere、MemoryCylinder** 为带黄色描边和 Collider 的收录物，指定 Item。**ClueNote** 为带蓝色描边的折页静物，指定 Clue。**AnchorClock、AnchorMusicBox** 内置虚线、锁、触发盒和嵌套具现模型，指定 Group。**PuzzleSlot** 指定允许的 PieceGroup，同组物件可互换。 |

`Assets/Scenes/RoomMVP_Template.unity` 可直接打开预览。**Build L0** 会重新生成白模示例关 `L0` 的布局与数据，复用库中已有的预制体；后续关卡使用 **Create new level...**（按 `L1`、`L2` 依次创建）。
