# FancyHub Batch UI

设计背景、Layer 不变量与重建流程见 [设计说明](DESIGN.md)。HUD 示例源码位于包内的 `Sample/Runtime`，由独立程序集编译。

`BatchImage`、`BatchImageText`、`BatchImageNumber` 和 `BatchText` 继承 `BatchGraphic`。一个 `BatchCanvas` 将已注册的 Graphic 分配到多个 Layer。每层拥有独立的 Mesh 和隐藏的 `CanvasRenderer` 子节点。渲染节点在编辑模式和运行时创建，不保存到场景或 Prefab。

## 代码分层

| 职责 | 主要入口 | 修改位置 |
| --- | --- | --- |
| 批处理核心 | `BatchCanvasCore.cs` | 注册表、Layer 归属、顺序和脏标记、准备和重建流程 |
| 分层和绘制 | `BatchLayerManager.cs`、`BatchLayer.cs`、`BatchMeshRenderer.cs` | 资源匹配、每层的有序列表、几何生成和缓冲区 |
| UGUI 接入 | `BatchCanvas.cs`、`UGUI/` | Unity 生命周期、Canvas 更新队列、层级收集、字体和图集事件、布局、隐藏节点和渲染提交 |
| 组件和配置 | `BatchCanvas.Layers.cs`、各 Graphic 的同名文件 | Prefab 字段、公开接口、图形参数和绘制算法 |
| 编辑器支持 | `EditorSupport/`、包根目录的 `Editor/` | 预览、校验、图片字体变更、域重载清理和 Inspector |

从 `BatchCanvas.RebuildLayers()` 可以看清一次重建的调用顺序。先调用 `BatchCanvasCore.Prepare()` 准备资源，再按需收集一次层级并调用 `Reorder()`，最后调用 `BuildAndSubmit()`。构建途中发生的变更可以使本轮提交失效，UGUI 接入层负责安排重试。

Unity 回调通过 `partial` 保留在原组件类型上，脚本 GUID 和序列化字段保持兼容。`Runtime/EditorSupport` 和组件位于同一程序集，便于实现这些回调，整个目录的代码由 `UNITY_EDITOR` 控制。Player 不包含预览观察器、校验回调和域重载处理。自定义 Inspector 继续放在独立的 Editor 程序集。

## 使用方式

1. 在启用的 Unity Canvas 节点或子节点上添加 `BatchCanvas`。组件本身不需要 `CanvasRenderer`；渲染节点的 RectTransform 全 Stretch，随 BatchCanvas 尺寸变化。
2. 在 `BatchCanvas` 的 `Layers` 列表中按绘制顺序添加 Layer，直接在 Prefab 上配置即可。`Name` 用于标识；`Type` 可选 Atlas 或 Font。Atlas 类型必须配置 Unity `SpriteAtlas`，Font 类型必须配置 Unity `Font`；切换类型时会保留另一种配置，但不会参与匹配。`Material` 可选：Graphic 未指定材质时使用 Layer 材质，双方都未指定时使用 Graphic 的默认材质；Graphic 指定材质时必须与 Layer 配置相同。同层实际材质和贴图仍需一致。
3. 在子节点添加 `BatchImage` 并设置 Sprite。`Type` 支持 Simple、Sliced、Filled 和 Circle；Sliced 使用 Sprite Border，Filled 支持水平、垂直和 Radial360。`Layer Index` 默认为 `-1`，表示按 Layer 列表顺序选择第一个匹配的 Layer；也可以设置列表索引来显式指定。显式指定时仍会校验该 Layer 配置的材质和图集。
4. 一个 Layer 使用排序后第一个 Graphic 的实际贴图，以及 Layer 配置的材质或该 Graphic 的默认材质。系统不检查同层其他 Graphic 的实际贴图或默认材质；使用者需要保证它们一致。Unity SpriteAtlas 可能有多个纹理页，跨纹理页时应显式指定不同 Layer，否则可能显示错误。无匹配配置或索引无效时，Graphic 报错并跳过。
5. 在编辑模式或 Play 模式查看效果；关闭 `BatchCanvas` 后子图片不显示，但已注册的 Graphic、Layer 和 Mesh 保留。禁用期间的变化只记录脏状态，重新启用后在下一次 Canvas 更新时处理。使用 Frame Debugger 检查每层的网格、材质、贴图和实际 drawcall。

`BatchImage` 的模式参数按 `Sliced Param`、`Fill Param`、`Circle Param` 分组。默认 Inspector 会显示全部分组；每种 Type 只使用对应的参数。原有平铺序列化字段在加载时迁移到分组，代码仍可通过 `fillAmount` 等属性设置参数。

需要 Sprite 字符串时，通过 `Assets/Create/FancyHub/Batch UI/Image Text Font` 创建配置，在 `Characters` 中逐项设置一个字符和对应 Sprite。添加 `BatchImageText`，设置 Config、Text、Character Height、Spacing 和 Alignment。它只支持单行。未映射的字符生成不显示的空 Quad，排版宽度按第一个有效映射的 Sprite 计算。重复映射时，字符查询使用最后一个有效项。Layer 匹配仍使用配置中的第一个有效 Sprite，没有有效 Sprite 时无法匹配 Atlas。其他字符即使来自不同纹理页也会继续绘制，显示结果可能不正确。字符按 Sprite 原始宽高比排列，垂直居中于 RectTransform。编辑配置后引用该配置的组件会在 Canvas 更新时刷新。

图片文字的美术资源应使用统一的 `Sprite.rect.height` 和基线；每个字符的宽度可以不同。小数点、逗号等应在统一高度的 Sprite 区域中使用透明留白确定位置，切图时不要把这些留白从 Sprite 区域裁掉。程序将每个字符按相同的显示高度绘制，不另外计算最大高度或标点偏移。

需要使用字体时，将 Layer 的 Type 设为 Font 并设置 Unity Legacy `Font`，在子节点添加 `BatchText` 并设置相同的 Font、Text、Color、Font Size、Alignment 和换行方式。`Layer Index` 为 `-1` 时按顺序选择第一个匹配的 Layer，也可以显式指定。`BatchText` 使用 Unity `TextGenerator`，不同于基于 Sprite 的 `BatchImageText`，不支持 TextMesh Pro。Rich Text 默认关闭，启用时使用 TextGenerator 的基础标记。动态字体的图集重建时，相关 Layer 会重新生成；若在生成过程中图集发生变化，该 Layer 暂不提交并在后续 Canvas 更新时重试。

`BatchText` 和 Layer 均未指定 Material 时使用 Font 自带的材质，以正确采样字体的 Alpha 贴图。Layer 指定了 Material 时，未指定材质的文字使用 Layer 材质；自定义材质需要自行支持字体贴图格式和顶点颜色。

旧版 Layer 的 Atlas 和 Font 引用会迁移到对应配置。旧 Auto 类型在只有 Font 时迁移为 Font，其余情况迁移为 Atlas；没有指定资源的旧 Layer 需要补充配置，原先同时配置两种资源的 Layer 需要检查并按需拆分。

`BatchImageNumber` 复用同一份字符配置，支持整数和可选的逐位翻页。配置数字 `0`～`9` 和需要显示的负号 `-`，在 Inspector 设置 `From Value`、`Target Value`、`Progress` 和 `Page Flip`，编辑模式可直接拖动滑动条查看固定进度，不自动播放。关闭翻页时显示起始值和目标值按进度线性插值后四舍五入的整数；开启时显示该进度对应的翻页状态。运行时调用 `number.SetValue(目标值, 是否翻页, 动画秒数)`；时间大于零时从当前显示值线性推进进度，时间小于等于零时立即显示目标值，`number.value = 目标值` 也是立即显示。动画使用不受 Time.timeScale 影响的时间，动画期间禁用组件会完成到目标值。数字格宽按配置中最宽的数字计算，避免滚动时横向抖动；缺少映射仍生成空 Quad。整数暂不自动添加小数或分隔符。

Layer 配置可以在 Unity 编辑模式下修改。进入 Play 模式或打包后的 Player 中，`BatchCanvas` 使用初始化时复制的 Layer 顺序、名称、类型、材质引用、图集引用和字体引用；`layers` 接口只提供只读视图。Play 模式下修改 Inspector 配置不会改变当前运行的 Layer，禁用并重新启用组件也不会重新读取配置。这里固定的是配置和资源引用，不会冻结 Material、SpriteAtlas 或 Font 资源对象本身的内容；`BatchGraphic` 的 Sprite、颜色以及 Layer Index 仍可按需要变化。

## 运行时调整绘制顺序

直接调整 `BatchGraphic` 自身的兄弟顺序或更换其父节点时，组件会通知对应的 Layer 重排。父节点的平移、旋转和缩放由 Graphic 的世界矩阵检查处理。

Play 模式和 Player 中，调整祖先容器的兄弟顺序，或在同一 BatchCanvas 内移动整组节点到另一个父节点后，调用一次 `SetOrderDirty()`。可以先完成多次调整，再统一通知。该方法标记所有 Layer 的绘制顺序，在下一次 Canvas 更新时统一重建。

```csharp
group.SetAsLastSibling();
batchCanvas.SetOrderDirty();
```

如果整个容器跨 BatchCanvas 移动，需要对其中的 Graphic 调用 `RebindBatchCanvas()` 更新归属。`SetOrderDirty()` 只处理已注册的 Graphic。

编辑模式下，`HierarchyObserver` 自动检查已注册 Graphic 的祖先容器。每个 BatchCanvas 按容器记录父节点和兄弟索引，多个 Graphic 共用同一份记录。容器变化时只通知受影响的 Layer 重排，观察器不会重新绑定 Graphic。Play 模式不运行观察器，Player 构建不包含该类。

## 实验路径与限制

- Layer 顶点缓冲和 Mesh 独立；图片变化只重新生成并上传受影响 Layer 的顶点。`BatchLayer` 生成几何数据，`BatchLayerRenderer` 管理隐藏子节点和 CanvasRenderer。`BatchCanvasCore` 先构建所有脏 Layer，再统一提交，以处理构建中途的字体或归属变化。`BatchMeshRenderer.UpdateMesh()` 创建或复用自身的 Mesh，负责缓冲扩容、索引、顶点、bounds 和 submesh，并返回该 Mesh；Layer 销毁时调用 `Dispose()` 释放资源。返回的 Mesh 由渲染器持有，调用方不应销毁它。每个非空 Layer 单独提交材质和贴图；Unity 的实际 drawcall 还受 Canvas 合批规则影响，请使用 Frame Debugger 验证。
- `BatchCanvasCore` 使用字典保存 Graphic 的 Layer 归属和错误记录，各 Layer 保存自己的有序 Graphic 列表。Graphic 自己查找并注册到 BatchCanvas，层级遍历只处理已注册对象，不会替未注册的 Graphic 绑定；如果在已有 Graphic 的祖先节点上动态添加 BatchCanvas，Graphic 需要自行调用 `RebindBatchCanvas()`。Graphic 注册或注销时通知 Canvas；仅顶点变化时调用 `SetVerticesDirty()` 标记自身数据，Canvas 在渲染前检查并重建相应 Layer。Sprite、字体、材质、Layer Index 等可能改变归属时调用 `SetLayerDirty()` 通知 Canvas。`SetMaterialDirty()` 仍可作为 `SetLayerDirty()` 的兼容别名。Layer 列表在重建时更新。
- Canvas 检测到 Transform 层级或顺序变化时，使用层级遍历结果重排被标记的 Layer。Layer 归属只由配置匹配决定，不受其他 Graphic 已使用的实际材质或贴图影响；排序变化可能改变该 Layer 最终使用的实际资源。
- Graphic 使用 `LayerResources` 描述 Layer Index、类型、Sprite 或 Font 及显式指定的 Material，由 BatchLayerManager 查找 Layer，BatchLayer 检查资源是否匹配。空内容也会参与 Layer 匹配，但绘制时不生成顶点。图片文字只提供参考 Sprite；其余字符的贴图由使用者保证一致。自定义 Graphic 应重写 `TryGetLayerResources`。
- 普通顶点变化只准备脏 Layer 中的 Graphic。注册、注销或换层后，有序列表尚未更新，准备阶段会按字典里的最新归属选择 Graphic。需要全量匹配或动态字体图集在准备期间发生变化时，会准备所有已注册的 Graphic 后再匹配。
- 图片字体缓存各字符的宽高比、归一化边缘和 UV，使用同一字体的数字组件共享最宽数字的宽高比。图集注册时会检查配置中的 Sprite，匹配后清除绘制缓存。Player 不轮询图片文字配置的编辑器版本。
- 每个 Layer 使用 `BatchMeshRenderer` 保存顶点。`Quad` 由四个 `QuadPoint` 组成，每个点包含位置、UV 和颜色，也可用矩形、UV 矩形和统一颜色构造。`DrawQuad` 绘制一个，`DrawQuads` 接收 `ReadOnlySpan<Quad>` 并一次预留和变换整批四边形。`BatchLayer` 压入对应渲染节点的 world-to-local 矩阵；绘制方法可在最后传入 Graphic 的 Transform，在顶点预留成功后与当前矩阵相乘；不传时直接使用当前矩阵。`BatchImageText` 在绘制整段文字前压入一次自己的 local-to-world 矩阵，绘制结束后恢复。缓冲不足时继续统计整层所需的顶点数，本次跳过该 Layer；Play 模式下一帧按需求扩容并重新生成，编辑模式在下一次 Canvas 更新时处理。自定义绘制逻辑在绘制失败后仍应继续发出后续绘制请求，才能正确统计总量。
- `BatchMeshRendererExt` 是独立的静态扩展类，接收 Sprite 并负责 UV、padding、九宫格、填充和圆形的顶点生成；九宫格、径向填充和圆形在栈上生成四边形数组并批量提交。填充分为 `DrawHorizontalFill`、`DrawVerticalFill` 和 `DrawRadialFill`，由调用方选择。`BatchImage` 会通过 `BatchCanvas` 校验 Layer；`BatchImageText` 使用第一个有效 Sprite 匹配 Layer，其他字符由调用方确保贴图一致。
- 层级变化或重新分配时，使用复用的列表调用 `GetComponentsInChildren`，只收集激活节点，并按遍历结果更新 Layer 的 Graphic 顺序；嵌套 BatchCanvas 的组件由其自身管理。一次重建最多收集一次。该列表由各 BatchCanvas 共享，嵌套重建会延后，避免覆盖正在使用的结果。该顺序依赖 Unity 的遍历行为，升级引擎时应验证同级节点顺序。Layer 之间按 `Layers` 列表顺序绘制。隐藏渲染节点保持在 BatchCanvas 子节点末尾，因此批量绘制作为一个整体与其他普通 UGUI 对象排序；不同 Layer 的图片之间原有的层级遮挡关系可能改变。
- 每个 Layer 最多 16000 个四边形；超出时跳过该层并报告错误。材质及 Shader 必须支持实际渲染所需的贴图和顶点数据；通过代码修改材质属性后，可调用相关 `BatchGraphic.SetMaterialDirty()` 通知刷新。
- 目前只有 `BatchImage` 实现了 `ILayoutElement`。暂不支持 TextMesh Pro、字体自动适配字号、字体描边、Tiled、Radial90/180、Sprite Mesh、紧密或旋转打包 Sprite、分离 Alpha 贴图、Mask、RectMask2D、子节点 CanvasGroup、材质修改器、网格效果和 UGUI 射线检测。Circle 使用裁剪后的 Sprite 矩形构造椭圆，存在透明边缘裁剪时效果需用实际资源确认。
- Canvas 更新前会逐个检查 Graphic 自身的数据脏标记、世界矩阵、Rect、Canvas 设置及自身的 siblingIndex。运行时不会逐级遍历祖先，也不保存祖先节点列表。系统不轮询 Material 或 Texture，外部直接修改资源引用时，应调用 `SetLayerDirty()` 通知刷新。
- `BatchCanvas` 在 `Canvas.preWillRenderCanvases` 中应用编辑器配置、维护渲染节点顺序、检查 Graphic 并处理延迟注册。每次更新只完整检查一次注册表，同一 Canvas 的缩放、像素对齐和参考像素设置共用一次读取。已销毁对象和编辑器校验回调在遍历结束后处理。绘制前清除当前 Graphic 的数据脏标记，绘制期间再次变脏时由下一次检查处理。
- `BatchMeshRenderer` 在写入顶点时同步累计变换后的三维包围盒。每次开始绘制都会重置范围，上传 Mesh 时只使用本次有效顶点，不再遍历顶点计算包围盒。

## 性能验证

Profiler 中可查看 `BatchUI.CheckGraphics`、`BatchUI.Rebuild` 及其下的 `CollectHierarchy`、`PrepareGraphics`、`AssignLayers`、`BuildLayers`、`SubmitLayers` 和 `UpdateMesh` 标记。普通颜色或位置变化时应只生成受影响的 Layer；材质、图集、字体或层级变化可能触发全量匹配。对比普通 UGUI 时，请在相同设备和 Player 构建中使用相同数量、内容及更新频率，分别测量静态界面、单个元素变化、整层频繁变化和层级变化，并结合 Canvas 构建耗时、GC 与 Frame Debugger 的实际 drawcall 判断。当前 `BatchCanvas` 仍会在 Canvas 更新前检查所属 Graphic 的坐标、Canvas 设置和层级，静态界面的这部分开销也需要纳入比较。
