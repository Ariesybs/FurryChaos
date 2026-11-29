# 游戏框架第一阶段修改与自动化测试指南

更新日期：2026-11-28

## 1. 本次目标与范围

在现有框架上进行局部修复，不引入 DI/ECS，不拆分现有业务程序集，不重新搭建游戏流程。

本次完成：

- 系统按显式依赖顺序启动、逆序释放；部分初始化失败可以回滚；释放幂等。
- 必要配置加载完成后才进入菜单；自动 Host 启动移到配置就绪之后。
- 大厅、进入游戏的异步任务支持状态退出取消、超时和失败回退。
- 网络事件成对订阅和退订；复用已配置的 Transport；场景任务能报告拒绝、失败和掉线。
- 删除离线角色模拟、客户端本地预测、固定玩家 ID 调试注册、离线 AI 开关及相关菜单和序列化值。
- 服务端执行移动、交互和拾取权限检查；输入和快照过滤乱序；输入超时归零。
- 加载实例持有资源租约，销毁实例归还 Addressables 引用。
- 存档写入明确返回成功/失败，失败不清除脏标记、不确认新版本。
- 实现标准 Unity Test Framework 测试模块和分类菜单入口。

注意：删除的是离线**玩法模拟**，不是本地偏好存档。按键、音量等本地存储仍保留。

原工作区已经有未提交的存档、AI、结算等代码。本次保留这些工作，仅修改本文列出的相关行为；未提交 Git，也未删除 `.codebuddy`。

## 2. 实际验证结果

使用项目实际安装的 Unity 编辑器执行测试：

- Unity 实际版本：`2022.3.15f1c1`。
- 编辑器路径：`G:/Unity Hub/Editor/2022.3.15f1/Editor/Unity.exe`。
- Unity Test Framework：`1.1.33`。
- NGO：`1.7.1`。
- 测试过滤器：`FurryChaos.Tests`。
- 运行平台：`EditMode`；联网用例在测试体中显式进入、退出 PlayMode。
- 最终结果：**47 / 47 通过，0 失败，0 跳过，Unity 退出码 0**。
- 报告：`Logs/FrameworkTests-EditMode.xml`。
- 日志：`Logs/FrameworkTests-EditMode.log`。
- IDE 诊断未返回错误；`git diff --check` 通过。Git 提示部分 Unity 文件以后会转换为 CRLF，这不是编译错误。

测试期间发现并修复了测试宿主的配置、域重载和计数闭包问题，没有通过删除断言、忽略异常或跳过联网用例来使测试通过。

**通过以上测试不等于完整游戏联机体验已经验证。** 本次真实联网测试在空场景中运行 Host/Client，不加载正式关卡或实际猫预制体。完整大厅→关卡→角色→结算流程、Steam、跨进程网络和高延迟表现仍需单独回归。

## 3. 逐文件修改清单

以下路径除特别说明外，以 `Assets/Scripts/` 为起点。

### 3.1 生命周期、日志与启动

| 文件 | 本次修改 |
| --- | --- |
| `Core/GameRoot.cs` | 增加显式系统顺序及已开始初始化列表；流程最后注册；初始化失败逆序回滚；初始化完成才更新；重复销毁/退出只释放一次；重复根节点不释放真实系统。 |
| `Core/Base/System/LogicSystem.cs` | 记录已开始初始化的子系统；逆序释放；一个子系统释放异常不打断其余清理；释放后清空列表。 |
| `Core/Base/System/SdkSystem/SdkSystem.cs` | Steam SDK 加入子系统列表，由基类统一初始化、更新、释放，删除重复手动驱动。 |
| `Core/Base/System/LogSystem/GameLog.cs` | 全局日志查询使用可空 `GameRoot`，允许独立系统测试及销毁阶段调用。 |
| `Core/Base/System/DataSystem/DataSystem.cs` | 暴露 `IsReady`、`WaitReadyAsync`；等待 `cfg/ItemDB`、`cfg/TaskDB`；保留可重复等待的初始化结果；退出取消并释放已加载配置。 |
| `Core/Base/System/GameFlowSystem/Boot/BootState.cs` | 等待必要配置；30 秒非缩放时间超时；退出取消；配置就绪后进入菜单，再处理自动 Host。失败停留启动状态并记录日志。 |
| `Core/Base/UI/Framework/UISystem.cs` | 不再在系统初始化回调中提前打开默认面板，交给流程状态控制。 |

启动依赖顺序：日志 → SDK → 消息 → 计时 → 加载 → 数据 → 输入 → 存档 → UI → 网络 → 玩法 → 流程。

网络服务初始化不等于开始监听。Boot 就绪后才执行自动启动；手动开局也检查配置就绪。

### 3.2 流程、大厅和网络

| 文件 | 本次修改 |
| --- | --- |
| `Core/Base/System/GameFlowSystem/GameFlowSystem.cs` | 所有流程子系统纳入基类托管；状态切换重入排队；流程切换统一关闭旧 UI；监听本机网络停止并返回菜单；销毁退出当前状态并退订。 |
| `Core/Base/System/NetSystem/NetworkSystem.cs` | 缓存 NetworkManager；订阅具名回调；网络启动时绑定场景事件；停止/销毁时退订；阻止重复启动和 Shutdown 中启动；优先复用 Inspector/NetworkConfig 中的 Transport；动态 Transport 挂在管理器下；场景加载返回是否接受；缓存成功场景；超时客户端触发失败事件。 |
| `Core/Base/System/GameFlowSystem/Lobby/LobbyState.cs` | 大厅舞台/会话加载可取消，30 秒超时；失败关闭网络回菜单；退出销毁舞台；大厅会话由创建方显式 Spawn。 |
| `Core/Base/System/GameFlowSystem/Lobby/LobbySession.cs` | 删除 Awake 自行 Spawn；删除无用字段；Despawn 无条件退订缓存的网络服务；根节点销毁后仍可安全注销。 |
| `Core/Base/System/GameFlowSystem/Lobby/UnityLobby.cs` | 服务端开局检查网络、当前流程、配置、会话和玩家准备状态。 |
| `Core/Base/System/GameFlowSystem/InGame/InGameSession.cs` | 网络生成/销毁调用基类回调；向全局流程注册/注销允许根节点不存在，便于独立宿主测试及退出清理。 |
| `Core/Base/System/GamePlaySystem/TaskSystem/TaskSession.cs` | 销毁注销使用可空访问，补齐基类销毁回调。 |
| `GameLogic/Capture/CaptureCage.cs` | 销毁阶段安全注销捕获笼，补齐基类回调。 |

本阶段 UI 约定：页面、HUD 和弹窗均属于当前流程；切换流程调用 `CloseAll()`。如果后续添加跨流程常驻 UI，应另设常驻层，不能依赖当前栈保留。

大厅会话不能在 Lobby→Loading 时立刻销毁：进入游戏任务还要读取玩家名单。它由会话转换时 Despawn，或网络 Shutdown 回收。

### 3.3 加载取消与资源归属

| 文件 | 本次修改 |
| --- | --- |
| `Core/Base/System/LoadSystem/LoadSystem.cs` | 加载前检查取消和释放状态；共享句柄由引用计数管理，不让调用方取消自动释放他人的句柄；失败仅归还当前请求引用；销毁清理所有持有句柄；加载子系统统一托管。 |
| `Core/Base/System/LoadSystem/AssetLoader/AssetLoader.cs` | `LoadPrefab` 透传取消；新增 `InstantiatePrefabAsync`，实例持有租约；创建失败清理实例和引用。 |
| 新增 `Core/Base/System/LoadSystem/AssetLoader/LoadedPrefabLease.cs` | 缓存资源加载器与 key，实例销毁时归还资源引用；释放幂等。 |
| `Core/Base/System/LoadSystem/SceneLoader/SceneLoader.cs` | 完成时先捕获并清空回调，再通知；失败/销毁清除闭包，避免回调内开启新加载时误调用新回调。 |
| `Core/Base/System/GameFlowSystem/Loading/LoadingBus.cs` | 拒绝空任务；任务前后检查取消；同步进度通知并限制范围，取消后不发送迟到进度。 |
| `Core/Base/System/GameFlowSystem/Loading/LoadingState.cs` | 每次进入创建新的任务集合、退出令牌；90 秒非缩放时间超时；退出取消；失败/加载中玩家离开返回菜单并停止网络；完成先确认状态仍有效。 |
| `Core/Base/System/GameFlowSystem/Loading/LoadingTasks/NetworkSceneLoadTask.cs` | 成对退订完成、进度、失败、停止事件；拒绝未运行网络；检查场景请求拒绝；客户端可读取已缓存的完成状态；场景完成后让出一帧再进入后续任务。 |
| `Core/Base/System/GameFlowSystem/Loading/LoadingTasks/SetupInGameSessionTask.cs` | 透传取消；检查大厅、网络组件和规则配置；构建失败销毁实例；成功后转移玩家名单并销毁大厅会话。 |
| `Core/Base/System/GameFlowSystem/Loading/LoadingTasks/SpawnActorTask.cs` | 校验玩家、出生点与 NetworkObject；取消可中断后续生成；实例创建/Spawn 失败回收；所有玩家生成后设置权威完成标记。 |

资源使用约定：

1. `LoadPrefab` 返回一个需要调用方配对释放的资源引用。
2. `InstantiatePrefabAsync` 返回实例，租约负责资源释放。
3. 使用第二种方式时，只销毁实例或 `Despawn(true)`，**不要再次 `ReleasePrefab`**。
4. 目前租约用于大厅舞台、LobbySession、InGameSession 和猫实例，并不是完整的应用/房间/对局作用域框架。
5. Unity/NGO 已接受的场景 AsyncOperation 不能真正取消。这里取消的是等待与后续游戏流程，失败时关闭会话；底层场景可能仍完成加载。尚未实现完整的场景回滚。

### 3.4 删除本地模拟与服务端校验

| 文件 | 本次修改 |
| --- | --- |
| `GameLogic/Furry/Cat/Core/CatCharacter.cs` | 删除 `localMove`、`enableLocalPredict`、离线 Start 和本地 ApplyInput；未生成不模拟；只有服务端更新 FSM/KCC；拥有者只采集网络输入；限制状态阻止运动与旋转；捕获/上车中断旧跳跃、清空惯性；跟随相机由网络拥有者创建，随角色回收。 |
| `GameLogic/Furry/Cat/Network/CatNetworkEntity.cs` | 删除 `LocalOffline` 和客户端本地预测；输入权限仅 `IsSpawned && IsOwner`；客户端只消费快照表现；服务端校验阶段、状态和有限数值；过滤重复/乱序输入；0.5 秒无有效输入后归零；快照按 ServerTick 过滤旧包；每次生成重置序号状态。 |
| 新增 `GameLogic/Common/GameplayAuthority.cs` | 提取实际业务使用的移动权限、交互权限、距离、输入净化及序号比较纯规则，供服务端和测试共享。 |
| `GameLogic/Furry/Cat/Core/Player.cs` | 删除 `LOCAL_DEBUG` 下固定 ID 0 的注册和注销，仅保留网络玩家生命周期。 |
| `GameLogic/Furry/Dog/Core/DogCharacter.cs` | 删除离线 debug 开关；Start 禁用行为树，网络生成后只在服务端启用。 |
| `GameLogic/Common/Interact/InteractableBase.cs` | 删除离线宏；RPC 入口检查进行中对局、发送者状态、有效玩家及距离；距离默认 2 米，按 Collider 最近表面计算。 |
| `GameLogic/Common/Interact/InteractableItem.cs` | 删除离线调试分支。 |
| `GameLogic/Common/Interact/InteractionDetector.cs` | 删除 LOCAL_DEBUG；只有本机拥有者探测和处理输入；具名订阅、缓存输入服务并退订；网络拥有者 ID 在处理时读取。 |
| `GameLogic/Delivery/DeliveryPoint.cs` | 显式允许 Aboard 状态下车；当前单运输车玩法下，已上车者不因交互点距离被锁死。 |
| `GameLogic/Furry/Cat/Bag/BagComponent.cs` | 拾取 RPC 校验阶段、玩家状态、物体生成和距离；背包无空槽时不销毁地面道具。 |
| 删除 `Editor/GameTools/LocalDebugDefine.cs` 及 `.meta` | 删除离线宏切换菜单。 |
| `Assets/Prefabs/GamePlay/Character/Cat/Cat.prefab` | 清除离线移动、离线所有权和本地预测字段。 |
| `Assets/Scenes/GameRoom.unity`、`Assets/Scenes/Scene_Editor/Scene_GameplayEditor.unity` | 清除狗 AI 的离线 debug 配置。 |
| `Assets/Scenes/SampleScene.unity` | 清除本地预测字段残留。 |

只允许服务端进行玩法模拟。客户端的位置平滑和动画播放仍保留，它们是联网表现，不是离线/本地权威模拟。

限制和待改进：

- 不再支持直接放一个猫到无网络会话的场景中进行离线移动测试，请从联网入口启动。
- 不可靠输入中的单帧动作仍可能丢包；未实现动作确认/重传与固定输入发送队列。
- 没有客户端预测，因此高延迟下本机操作会感到服务器往返延迟。这是当前测试模式的取舍。
- 当前下车例外适用于单车玩法，多车时必须记录玩家所属车并校验。
- 距离校验不等于隔墙校验。尚未增加基于障碍层的服务端视线射线。

### 3.5 存档可靠性

| 文件 | 本次修改 |
| --- | --- |
| `Core/Base/System/SaveSystem/ISaveStore.cs` | `Save` 改为返回布尔结果的 `TrySave`。 |
| `Core/Base/System/SaveSystem/LocalSave/LocalSaveStore.cs` | 构造函数可传隔离目录；写临时文件并 Flush；已有文件使用 File.Replace 并保留 `.bak`；失败返回 false，不先删旧档。 |
| `Core/Base/System/SaveSystem/CloudSave/CloudSaveStore.cs` | 返回 Steam FileWrite 实际结果；拒绝 FileRead 不完整数据。 |
| `Core/Base/System/SaveSystem/SaveSystem.cs` | 增加窄后端构造注入；成功才清除脏标记；失败恢复 Revision；云不可用保留待保存状态；重复修改不推迟已启动计时；自动保存使用非缩放时间；暂停时 Flush。 |

`TryCreditMatch` 的 true 表示本次内存入账成功，不是云端已经同步成功。写入失败后会重试。

Windows 文件替换已通过测试；其他平台需验证 File.Replace 支持情况，不降级到先删除旧档。备份恢复、损坏与缺失区分、迁移和跨设备冲突解决未在本次实现。Steam 不可用时档案仍只有会话内存，没有新增离线云档替代存储。

### 3.6 结算可测性与既有编译阻塞

| 文件 | 本次修改 |
| --- | --- |
| 新增 `GameLogic/Match/MatchSettlementRules.cs` | 将原有结算公式提取成纯函数，保留原有平分与赎金语义。 |
| `Core/Base/System/GameFlowSystem/Result/ResultSystem.cs` | 权威状态仍由服务端读取，计算复用纯函数，不另写一套测试专用公式。 |
| `GameLogic/AI/Behavior/Actions/Flee.cs`、`InvestigateSound.cs`、`Patrol.cs`、`SearchLastSeen.cs` | 修复既有 Tooltip 属性歧义；接口查询改为 GameObject.GetComponent，避免 BehaviorDesigner Task 的泛型 Component 约束。 |
| `GameLogic/AI/Behavior/Conditions/CanSeeTarget.cs`、`HeardNoise.cs` | 同样修复既有接口组件查询编译错误。 |

AI 节点的这些修改只是解除实际 Unity 编译阻塞，不是重写 AI 框架。

## 4. 自动化测试模块的设计范式

### 4.1 不增加运行时 TestManager

测试是开发验证模块，不是游戏服务，不加入 `GameRoot`。

使用现有 Unity Test Framework + NUnit，测试位于 `Assets/Tests/Editor/`，编入预定义 `Assembly-CSharp-Editor`，不进入普通玩家构建。

当前业务仍在 `Assembly-CSharp`。本阶段不为了测试机械拆 asmdef，也不使用反射字符串绕过类型引用。以后完成业务依赖拆分后，再移动到独立 EditMode/PlayMode 测试程序集。

### 4.2 分三层

| 层 | 类别 | 核心范式 | 当前数量 |
| --- | --- | --- | --- |
| 规则单元测试 | `Framework.Unit` | 少依赖、参数化输入、验证纯规则和任务运行时隔离 | 30 |
| 系统契约测试 | `Framework.Contracts` | 独立创建真实系统；用 Fake 替换存储等外部边界；验证副作用与生命周期 | 15 |
| 联网集成测试 | `Framework.Network` | 真实 UTP Host/Client + 实际 NGO 权威会话；等待状态而不是固定睡眠 | 2 |

Fake 只替换外部存储，不替换待验证业务。结算、权限和输入净化是生产代码实际调用的纯函数，不能在测试中复制相同实现后互相证明正确。

### 4.3 用例组织

| 文件（位于 `Assets/Tests/Editor/`） | 覆盖内容 |
| --- | --- |
| `Unit/GameplayAuthorityTests.cs` | 移动/交互权限矩阵、距离边界、输入归一化、未知动作位过滤、NaN/Infinity、序号重复/乱序/回绕；22 项。 |
| `Unit/MatchSettlementTests.cs` | 平分、未上车玩家、赎金不足、无人撤离、空局；5 项。 |
| `Unit/TaskRuntimeTests.cs` | 不修改共享配置、不同对局进度隔离、完成只通知一次、停用后迟到事件不推进、可选目标不能自动完成；3 项。 |
| `Contracts/SystemContractTests.cs` | 子系统逆序/幂等释放、部分初始化回滚、消息防重、分发中退订、计时器只触发一次、流程重入；6 项。 |
| `Contracts/LoadingBusTests.cs` | 顺序、进度限制、取消不运行后续任务、失败短路、空任务拒绝；4 项。 |
| `Contracts/SaveSystemTests.cs` | 云写失败回滚和重试、暂不可用重试、入账幂等并重载、本地设置失败重试、文件替换保留旧版；5 项。 |
| `Integration/NetworkLifecycleTests.cs` | 真实 Host/Client 连续两轮连接和关闭、回调不重复；实际 InGameSession 拒绝未生成写入、重复开局/结算无效、结束后货物和奖励不再增长；2 项。 |
| `FrameworkTestMenu.cs` | 分类执行入口，调用标准 TestRunnerApi。 |

用例统一使用 Arrange → Act → Assert：准备输入和隔离依赖，执行真实代码，验证结果及副作用。用例名描述行为，不依赖执行顺序。

### 4.4 联网测试与隔离约定

- 从 EditMode 运行，保存场景后才允许开始；不会静默丢弃未保存的场景修改。
- 记录场景列表到 SessionState，测试结束恢复；使用临时空场景，不修改正式场景文件。
- 在 `[UnityTest]` 测试体中直接 `yield return new EnterPlayMode()`；不用普通 SetUp 或异步包装器隐式切换播放。
- Unity 域重载可能重放 SetUp，因此前置逻辑识别正在恢复的测试，不重复清空场景。
- 跨 EnterPlayMode 不依赖捕获局部计数的闭包，回调计数使用测试成员和具名方法。
- 动态 NetworkManager 在 GameObject 激活前设置完整 NetworkConfig。已有 Transport 不被另外创建的默认 Transport 覆盖。
- 临时 UDP 端口只绑定回环地址；不是离线模拟，实际通过 UTP 发送网络消息。
- 等待真实连接/关闭条件，每个等待有 10 秒超时。未达到条件会失败，不忽略异常。
- TearDown 关闭 Host/Client、销毁对象与配置、退出 PlayMode、恢复场景。
- 存档测试使用内存 Store 或 `Temp/FrameworkTests/<随机目录>`；临时目录在 finally 中清理，不访问真实玩家存档或 Steam 云。

注意：空闲端口探测与真正监听之间仍有短暂竞争窗口。当前回环测试用于本机串行运行，不应在同一项目上并行启动多个 Unity 进程。

## 5. 如何运行

### 5.1 Unity 菜单

保存场景，停止播放，等待编译完成，然后选择：

- `GameTools/自动化测试/运行全部框架测试`
- `GameTools/自动化测试/运行规则单元测试`
- `GameTools/自动化测试/运行系统契约测试`
- `GameTools/自动化测试/运行真实联网集成测试`

也可以打开 `Window/General/Test Runner`，在 EditMode 下运行 `FurryChaos.Tests`。联网用例会自动切换播放，无需手动切到 PlayMode 标签。

### 5.2 命令行 / CI

关闭正在使用该项目的 Unity 编辑器，以避免项目锁。使用实际 Unity.exe，不要求安装额外 Unity CLI。

Windows PowerShell 示例（按安装位置修改）：

```powershell
$unity = 'G:/Unity Hub/Editor/2022.3.15f1/Editor/Unity.exe'
$project = 'g:/UnityProjects/FurryChaos/FurryChaos'
$p = Start-Process -FilePath $unity -ArgumentList "-batchmode -nographics -projectPath `"$project`" -runTests -testPlatform EditMode -testFilter FurryChaos.Tests -testResults `"$project/Logs/FrameworkTests-EditMode.xml`" -logFile `"$project/Logs/FrameworkTests-EditMode.log`"" -PassThru -Wait
exit $p.ExitCode
```

- 不加 `-quit`，让 Test Framework 完成运行并退出。
- 只跑某一层可增加 `-testCategory Framework.Unit`、`Framework.Contracts` 或 `Framework.Network`。
- 每次同时检查进程退出码和本次生成的 XML。0 是通过；2 可能表示测试失败，不要简单把它归类为人工取消。
- XML 必须包含本次运行且 total > 0、failed = 0，不能拿旧报告当新验证结果。
- CI 可按 NUnit XML 收集失败用例。建议每次提交跑单元/契约，合并前和发布前跑联网用例及完整游戏回归。
- 未测覆盖率，本次不声称已有覆盖率指标。

## 6. 后续应补的自动化与手动验证

当前自动化没有覆盖以下完整行为：

1. 正式 Addressables key、预制体与 NetworkPrefabs 配置的端到端加载。
2. 大厅→加载→正式关卡→角色控制→捕获/营救/上下车→结算→再建房的全部流程。
3. NGO 关卡加载途中退出、取消后的场景回滚和所有客户端同步完成。
4. 真实猫预制体在 Host 与远端客户端上的 KCC、输入、动画和相机行为。
5. 实际 RPC 超距离攻击、隔墙请求和单帧动作丢包。当前权限/距离规则有单元测试，不等于这些 RPC 的端到端验证。
6. Steam 房间、邀请、传输地址设置和实际云端故障；Steam 分支仍有未完成能力，不视为已支持等价流程。
7. 跨进程/跨机器晚加入、重连、高延迟、丢包、抖动和长时间多局资源增长。
8. 持久化失败后跨应用重启的恢复、备份修复、云冲突和档案迁移。

建议下一步先手动完成两端正式游戏连续多局回归，再将稳定的关键路径增加为小数量场景集成测试。不要用大量依赖正式场景的慢测试替代快速规则和契约测试。
