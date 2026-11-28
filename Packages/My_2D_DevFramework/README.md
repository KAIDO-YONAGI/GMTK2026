# My_2D_DevFramework

基于 Unity `SceneManager` 的 2D 开发框架：多场景 Additive 加载、UI 画布管理与二维玩家移动。运行时只依赖 UGUI 与旧输入系统，不依赖 Addressables、Input System 或任何玩法脚本。框架以嵌入包形式放在工程 `Packages/My_2D_DevFramework/` 下，包名 `com.yonagi.my2ddevframework`；分发物是 `D:\Unity\Materials\My_2D_DevFramework.unitypackage`，导入其他工程后位于 `Assets/DevFramework/`。

## 包含内容

```text
Packages/My_2D_DevFramework/
  package.json
  README.md
  Runtime/                 框架运行时（程序集 MySceneAndUIFrameWork）
    Core/                  YSingleton 单例基类、SceneType / CanvasToToggle 枚举
    SO/                    GameSceneSO 场景数据
    SO/Events/             SceneLoadEventSO、SceneLoadedEventSO、ToggleCanvasEventSO、VoidEventSO
    Scene/                 SceneChanger、InitialLoad、PersistentSceneRegistry、TimeManager、SceneToggler
    Player/                PlayerMovement 二维玩家移动组件（水平移动 / 跳跃 / 地面检测 / 速度系数 / 临时加速）
    UI/                    UIManager、CanvasFocusStack、ICanvasManager、ESCMenuManager、
                           GameOverCanvasManager、ExitManager、ESCButton、RetryButton、ButtonSceneToggler
  Samples/                 可直接打开的样例（程序集 MySceneAndUIFrameWork.Samples）
    Scenes/                InitialScene、PersistentScene、LevelScene、MenuScene
    SOAssets/              样例事件通道与场景数据
    Prefabs/               Teleport.prefab
    Scripts/               SampleCanvasPanel、SamplePlayerInput、SampleRetryHandler
```

## 运行 Sample

1. 在 `File > Build Settings` 手动加入以下场景（本工程里位于包根 `Packages/My_2D_DevFramework/Samples/Scenes/`，Unity 资产路径为 `Packages/com.yonagi.my2ddevframework/Samples/Scenes/`；把 `.unitypackage` 导入其他工程后包根是 `Assets/DevFramework/`），顺序不能变，并把 `InitialScene` 设为启动场景：
   - `Samples/Scenes/InitialScene.unity`
   - `Samples/Scenes/PersistentScene.unity`
   - `Samples/Scenes/LevelScene.unity`
2. 打开并运行 `InitialScene`：`InitialLoad` 以 Additive 模式加载 `PersistentScene`，随后常驻的 `SceneChanger` 加载 `LevelScene` 场景组。
3. 样例演示以下行为：

| 输入或按钮 | 行为 |
|---|---|
| `A` / `D` | 水平移动样例玩家（输入由 `SamplePlayerInput` 采样后写入 `PlayerMovement`） |
| `Space` | 跳跃 |
| `ESC` | 打开或关闭 Pause 面板（走 UIManager 焦点栈 + ToggleESCEvent） |
| `G` | 打开 Guide 面板；它不允许 ESC 直接关闭，会被互斥的 Pause 面板关闭 |
| `O` | 打开 Blocked Input 面板；打开期间吞掉 ESC 与其他面板切换输入，只能点面板内 Close 退出 |
| `Continue` | 关闭 Pause 面板并恢复时间 |
| `Reload Level` | 用 `ButtonSceneToggler` 经 `SceneChanger.RequestSceneLoad` 重载关卡场景组 |
| `Retry` | 用 `RetryButton` 广播重试事件，由常驻 `SampleRetryHandler` 整组重载当前场景组 |
| `Quit` | 用 `ExitManager` 退出（编辑器内停止播放） |
| 场景右侧黄色传送区域 | `SceneToggler` 触发整组重载，并把玩家放到 `(-6, 1.5, 0)` |

`MenuScene` 是额外的 Additive 内容场景：保持 `PersistentScene` 已加载，再以 Additive 模式打开 `MenuScene`，点击 `Start` 会切换到 `LevelScene` 场景组。它演示「常驻层统一持有管理器、内容场景只放内容」的拆法。

样例传送依赖 `Player` Tag：导入到其他工程后先在 Tags and Layers 里创建 `Player`，再运行样例。

框架不会改写 Build Settings。正式项目发布前，把样例场景从构建列表移除。

## PersistentScene 配置模板

`PersistentScene` 是跨关卡常驻层的配置模板，工程里只保留一份。管理器各自独立成一个 GameObject，统一挂在 `Managers` 容器下，不要把多个管理器组件堆在同一个对象上：

| 对象 | 组件 | 关键配置 |
|---|---|---|
| `Managers/SceneChanger` | SceneChanger（单例） | `First Scene To Load` 填初始场景组；`Player` 填玩家根对象（可留空）；`Fade Canva` 填过渡遮罩 CanvasGroup；`Load Event SO` 与 `Scene Loaded Event` 使用全局事件资产 |
| `Managers/UIManager` | UIManager（单例） | `Load Event SO` 与 SceneChanger 同一资产（切场时复位全部面板）；`Toggle Canvas Events` 登记全部可驱动面板的开关事件；`Input Bindings` 配置按键到画布的映射；`Mutex Canvases` 填互斥面板 |
| `Managers/TimeManager` | TimeManager（单例） | 无字段；提供暂停计数与强制恢复 |
| `Managers/<业务管理器>` | 宿主重试/回血等业务组件 | 框架不内置，由业务订阅事件后自行处理 |
| `FadeCanvas` | Canvas + CanvasScaler + GraphicRaycaster + CanvasGroup | 排序 999，CanvasGroup 初始 alpha 0、不拦截射线；SceneChanger 用它做过渡遮罩 |
| `ESC_Canvas / ESC_Panel` | ESCMenuManager | `ESC Group` 指向面板 CanvasGroup；订阅 ESC 开关事件与场景加载完成事件；面板按钮绑定 Continue / Reload / Retry / Quit |
| `EventSystem` | StandaloneInputModule | 旧输入系统的 UGUI 输入模块 |
| 玩家 | 玩家根对象 | 需要 `Player` Tag；传送触发器要求双方有 `Collider2D` 且至少一方有 `Rigidbody2D` |

关卡场景里只放内容与传送触发器。玩家、相机、EventSystem、SceneChanger、UIManager 和跨关卡 UI 由 `PersistentScene` 统一持有，不要复制进关卡场景。

## 事件管线模板

| 资产类型 | 用途 |
|---|---|
| `SceneLoadEventSO` | 切场请求总线：SceneChanger 在 `RequestSceneLoad` 入口广播，订阅方在切换开始前同步收尾 |
| `SceneLoadedEventSO` | 整组加载完成广播，参数是本次场景组的首个 `GameSceneSO`；面板复位、相机边界、玩家显隐等订阅它 |
| `VoidEventSO` | 无语义通用事件通道；样例中用 `RetryEvent` 演示重试请求 |
| `ToggleCanvasEventSO` | 面板开关通道：UIManager 经焦点栈驱动开关与 focus 刷新，面板实现 `ICanvasManager` 订阅它 |

新增面板的标准流程：

1. 新建 `ToggleCanvasEventSO`，选择 `Canvas To Toggle` 枚举值。
2. 面板实现 `ICanvasManager`（或复用样例里的 `SampleCanvasPanel`），订阅开关事件与 `SceneLoadedEvent`。
3. 把事件资产加入 UIManager 的 `Toggle Canvas Events`，需要按键唤起时再加一条 `Input Bindings`。

## 场景切换机制

- 唯一入口是 `SceneChanger.RequestSceneLoad(List<GameSceneSO>, Vector3, bool)`：先广播 `loadEventSO` 让订阅方同步收尾，再执行「淡入 → 整组卸载旧内容场景 → 按顺序 Additive 加载 → 玩家落位 → 淡出 → 广播 `sceneLoadedEvent`」。直接 Raise 事件只通知订阅方，不会切场景。
- `RequestFirstSceneLoad(bool)` 用于加载 `First Scene To Load` 配置的初始场景组，例如返回菜单。
- 多场景组：每次请求针对一个完整 Additive 场景组；组内第一个场景作为组标识，`GetCurrentScenes()` 返回整组副本，供整组重载使用。
- 常驻保护：`InitialLoad` 启动时加载并注册 `PersistentSceneRegistry` 里的常驻场景，SceneChanger 卸载时跳过注册场景。
- `GameSceneSO`：每个可加载场景一个资产，拖入 `.unity` 自动同步 `sceneName`，配置 `Scene Type` 与默认出生点 `Initial Position`。
- 场景必须进构建列表；`Application.CanStreamedLevelBeLoaded` 为假时只报错并跳过该场景，整组其余场景照常加载。
- 框架不内置回血、存档、重试流程等业务：这些逻辑由宿主项目订阅 `loadEventSO` / `sceneLoadedEvent` 后自行处理，切场只提供事件与顺序保证。

## 玩家移动

`PlayerMovement` 是通用二维移动组件，只负责水平速度、跳跃冲量、地面检测、速度系数与临时加速，不引用任何玩法类型。

- 输入由宿主项目采样后写入：`SetHorizontalInput(float)`、`ExecuteJump()`；冻结输入用 `SetInputEnabled(bool)`。
- 玩法状态换算成两个入口，由宿主项目每帧写入：`SetSpeedMultiplier(float)`（衰老、濒死等速度/跳跃衰减的合并乘数）与 `SetMovementBlocked(bool)`（死亡等禁止移动的闸门）。
- 加速由可选事件驱动：配置 `Speed Boost Event`（`VoidEventSO`）后，收到事件即按 `Speed Boost Multiplier` / `Speed Boost Duration` 触发一段临时加速；留空表示不使用加速玩法。
- 接地与落地：`IsGrounded`、`Landed` 事件；落地粒子、动画等表现订阅该事件即可。
- 切场复位：配置 `Scene Loaded Event`（`SceneLoadedEventSO`）后，场景组加载完成时自动清空输入、速度与加速状态。
- 采样样例见 `Samples/Scripts/SamplePlayerInput.cs`：旧输入系统读 Horizontal 轴与空格，转成上述调用。

## UI 面板配置

实现 `ICanvasManager` 的面板需要把自己的 `ToggleCanvasEventSO` 同时加入 `UIManager.Toggle Canvas Events`。

- `Close On Escape`：仅决定面板位于顶层时 ESC 能否关闭它。
- `Blocks Global Input`：面板打开时吞掉 ESC、快捷键和其他面板切换请求；面板内按钮仍可直接关闭它。
- `RequestCanvasClose`：显式关闭入口，不受上述两个选项限制。
- `Mutex Canvases`：列在 UIManager 此列表中的面板互相互斥。
- 面板排序由 `CanvasFocusStack` 按打开顺序维护，不需要手动竞争 `sortingOrder`。
- 只上报状态、不希望被 UIManager 主动关闭的面板：不要把它的开关事件放进 `Toggle Canvas Events`，显隐完全由自身逻辑决定。

## 快速开发准则

同一个代码分支上并行开发时，按以下方式使用 Additive：

1. `InitialScene` 只负责加载常驻场景。`PersistentScene` 由集成负责人单独维护，集中放置玩家、相机、全局管理器和跨关卡 UI。
2. 每个关卡使用独立 `.unity` 场景，并明确负责人。需要拆美术、玩法或灯光场景时，先约定所有权。
3. 不要修改对方的场景。只保存自己负责的场景，避免习惯性 `Save All`；其他人在别处保存同名场景会覆盖你的修改，Unity 场景 YAML 的合并结果无法可靠验证。
4. 玩家、相机、EventSystem、SceneChanger、UIManager 和跨关卡 UI 只放在 `PersistentScene`，不要复制进关卡场景。管理器各自独立成一个 GameObject 挂在 `Managers` 容器下，便于定位与多人分工。
5. 共享对象做成 Prefab 并明确负责人，关卡只放实例与覆写。
6. 普通切场与重试使用同一份固定顺序的场景组配置，保证两种入口拿到相同组合。
7. Build Settings 由集成负责人维护；`GameSceneSO` 与资产导入都不会自动改写构建列表。

## 编码规则：用断言判资产引用

框架与宿主项目统一执行以下规则，框架代码与样例代码都按此编写：

1. 序列化引用（组件、资产、数组元素）不在调用点逐个判空，也不写防御性兜底。统一在 `Awake`（单例组件在 `OnSingletonInitialized`）校验一次，调用点直接使用：

```csharp
private void Awake()
{
    Debug.Assert(targetField != null, nameof(targetField), this);
    Debug.Assert(items != null, nameof(items), this);
    for (int i = 0; i < items.Length; i++)
        Debug.Assert(items[i] != null, $"{nameof(items)}[{i}]", this);
}
```

2. 必需单例直接访问 `X.Instance`；明确「没有它就跑不起来」的依赖用 `X.RequiredInstance`，缺失时抛出带类型名的异常。禁止 `X.Instance?.Method()`，这种写法会吞掉缺失异常。
3. 设计上允许缺省的引用（例如 `SceneChanger.player`）在字段注释里标注「可选」，只在唯一入口判断一次，不散落到多个调用点。
4. 数据校验不属于本条：字符串为空、场景未进 Build Settings、配置表没有对应项、运行时 `FindGameObjectWithTag` 找不到对象，仍按各自的错误或警告路径处理。

## Sample 场景说明

- `InitialScene`：只挂 `InitialLoad`，登记并加载 `PersistentScene`。
- `PersistentScene`：常驻层模板。包含相机、样例玩家（`PlayerMovement` + `SamplePlayerInput`）、FadeCanvas、ESC_Canvas、Guide_Canvas、Blocked_Canvas、Managers 容器（子对象 SceneChanger / UIManager / TimeManager / SampleRetryHandler）与 EventSystem；Guide 与 Pause 互斥，Blocked Input 阻塞全局输入。
- `LevelScene`：地面、黄色传送触发器和操作提示。传送用 `SceneToggler` 走 `SceneChanger.RequestSceneLoad`，重载整个关卡场景组并复位玩家位置。
- `MenuScene`：独立菜单画布与 Start 按钮，演示 `ButtonSceneToggler` 切到关卡场景组。
