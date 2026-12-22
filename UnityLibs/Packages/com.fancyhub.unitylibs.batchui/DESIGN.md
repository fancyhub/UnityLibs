# Batch UI 设计说明

本文记录当前实现的设计约束和取舍。组件参数与操作步骤见 [README](README.md)。

## 目标与基本选择

这套 UI 面向材质、图集和绘制顺序可预先规划的 HUD。美术仍使用 Unity 的 GameObject、RectTransform、Prefab 和 Inspector 编辑层级；渲染几何由包内组件生成和汇总。不依赖 Jobs，也不要求制作另一套编辑器。

`Canvas` 是 Unity 的 sealed 类，且普通 `Image`、`Text` 的网格最终归各自的 `CanvasRenderer` 所有。仅把 `Image.OnPopulateMesh` 的顶点写入另一个 `VertexHelper`，不能让 Unity 自动把这些组件当成一个渲染节点提交。因此这里使用独立的 `BatchGraphic` 系列组件，并由 `BatchCanvas` 作为 UGUI 更新队列与自有渲染逻辑之间的桥梁。

```text
Unity Canvas
└─ BatchCanvas（UIBehaviour + ICanvasElement）
   ├─ BatchImage / BatchImageText / BatchImageNumber / BatchText（编辑用节点）
   └─ Batch Layer 0、1、…（运行时创建的隐藏节点）
      └─ 每个节点：RectTransform + CanvasRenderer + 一个 Mesh
```

`BatchCanvas` 可与 Unity `Canvas` 放在同一节点，也可位于它的子树；一个 BatchCanvas 的子树内不支持再嵌套另一个 BatchCanvas。图片 Prefab 可以不带 `Canvas`，但实例化后必须位于启用的 `BatchCanvas` 和 Unity `Canvas` 下。`BatchGraphic` 本身没有 `CanvasRenderer`；`BatchCanvas` 本身也不需要它。渲染节点不保存到场景或 Prefab；其根节点创建时放在 BatchCanvas 的第一个子节点，后续不自动调整。

## Layer 是渲染输出单位

一个 Layer 对应一个有序 Graphic 列表、一个 `BatchMeshRenderer`、一个 Mesh（单 submesh）和一个 `CanvasRenderer`。Layer 列表的顺序决定这些输出节点的顺序；同一 Layer 内按照层级遍历顺序写入四边形。不同 Layer 的 Graphic 会按 Layer 归组，原始层级中跨 Layer 交错的遮挡关系不会保留。渲染根节点位于首位时，整组批量输出排在同级普通 UGUI 元素之前；上层应避免把其他节点插到它之前。

Layer 的 `Type` 明确为 Atlas 或 Font。Graphic 只提交 `Layer Index + Sprite/Font + 显式 Material`；`Layer Index = -1` 时选择配置列表中的第一个匹配项，指定索引时只检查该项。Graphic 显式设置了 Material，就必须等于 Layer 的 Material；Graphic 未设置时继承 Layer Material。Atlas 用 `SpriteAtlas.CanBindTo` 匹配参考 Sprite，Font 用 Font 对象匹配。没有匹配项时不绘制该 Graphic，并报告错误。

每层实际提交的材质和贴图取自排序后的首个 Graphic 与 Layer 配置。匹配过程不会逐个核实同层其他 Graphic 的实际贴图或默认材质；同层资源一致性是 Prefab 制作者的约束。尤其要留意 SpriteAtlas 的多个纹理页。需要把同一图集分成两个输出时，可添加两个相同资源配置的 Layer，再用 Graphic 的 `Layer Index` 指定。

Layer 配置可在编辑模式调整。进入 Play 模式或 Player 后，系统使用初始化时的配置快照；运行中允许改变 Graphic 的 Sprite、Font、颜色、材质引用和 Layer Index，但不支持修改 Layer 列表来改变本次运行的输出结构。

## 注册、脏标记与重建

Graphic 启用时自己寻找最近的 `BatchCanvas` 并注册；禁用时注销。Canvas 的注册表只保存每个 Graphic 的 Layer 归属和错误状态。层级收集只处理已经注册且处于激活层级中的 Graphic，不负责重新绑定它们。

| 变化 | 处理 |
| --- | --- |
| 启用、禁用、父节点改变 | 注册或注销；旧/新 Layer 的顺序需要重建 |
| Sprite、Font、Material、Layer Index 改变 | 重新匹配 Layer；若归属变化，旧/新 Layer 都重排 |
| 颜色、几何参数、Rect 或世界矩阵改变 | 标记数据脏；重新生成所属 Layer 的完整 Mesh |
| Graphic 自身兄弟序号改变 | 通知所属 Layer 重排 |
| 运行时祖先容器改变绘制顺序 | 调用 `BatchCanvas.SetOrderDirty()`；跨 BatchCanvas 移动整组节点时还需对 Graphic 调用 `RebindBatchCanvas()` |

`Canvas.preWillRenderCanvases` 是检查入口：BatchCanvas 遍历已注册 Graphic，读取数据脏位及 `localToWorldMatrix`，并为匹配的动态 `BatchText` 请求字体字符；需要重排时调用 `GetComponentsInChildren(false, ...)` 建立 Layer 内顺序。普通绘制属性只设置 Graphic 脏位，资源变化立即通知 Canvas 匹配 Layer。运行时调整普通祖先容器或非直接子节点的顺序时，调用 `BatchCanvas.SetOrderDirty()`。到 `LatePreRender` 时只构建并提交脏 Layer。`BatchImage` 自行向 UGUI 标记布局变化，不参与 BatchCanvas 的准备流程；布局重建期间的 Sprite 变化会延到下一帧标记布局。

运行时不逐级观察祖先层级。编辑模式的 `HierarchyObserver` 只检查共享的祖先容器顺序并发出变化通知，不替 Graphic 重绑 Canvas。禁用 BatchCanvas 会隐藏其 Layer 输出并保留注册与缓冲状态；重新启用后在下一次 Canvas 更新处理。

## 网格生成与成本边界

`BatchMeshRenderer` 持有可复用顶点数组和 Mesh。公开的 `QuadPoint` 记录位置、UV、颜色，`Quad` 由四个点组成，可表达逐角颜色。`DrawQuad` 或 `DrawQuads(ReadOnlySpan<Quad>)` 写入四边形；复杂图片绘制方法在 `BatchMeshRendererExt` 中。绘制时可传 Transform，或先 `PushMatrix`、批量写入、再 `PopMatrix`。矩阵变换发生在预留顶点成功之后。

任意一个 Graphic 的数据变化都会重新生成它所在 Layer 的所有 Graphic，然后上传该层 Mesh；其他 Layer 的 Mesh 不必复制。缓冲不足时先累计所需顶点数，下一帧扩容并重建；单层上限为 16000 个四边形。没有为每个 Graphic 保存独立的顶点缓存，这是以较简单的状态管理换取整层重建成本。

一个 Layer 有一个 CanvasRenderer，并不等于最终一定只有一个 GPU drawcall；Unity 的材质、贴图、Canvas 和合批规则仍决定实际结果。静态界面也要扫描注册的 Graphic 以检查变化。性能判断应在相同内容和更新频率下，对比普通 UGUI 的 CPU、GC 与 Frame Debugger 结果，特别测量单个 Graphic 变化时的整层重建成本。

## 组件与扩展约定

`BatchImage` 绘制 Sprite；`BatchImageText` 和 `BatchImageNumber` 使用字符到 Sprite 的配置，属于图集 Layer；`BatchText` 使用 Unity Legacy Font 与 `TextGenerator`，属于字体 Layer。图片文字只用配置的参考 Sprite 选 Layer，其他字形须由制作者保证使用同一实际贴图。Sprite 资源应使用矩形打包、无旋转、无分离 Alpha；图片字体的字符应保持统一的 Sprite 高度，标点用透明留白定位。

新增 Graphic 时继承 `BatchGraphic`，提供 `TryGetLayerResources` 和 `Draw(BatchMeshRenderer)`，并在数据变化时调用 `SetVerticesDirty()`、资源可能换层时调用 `SetLayerDirty()`。组件无需创建自己的 CanvasRenderer。UGUI 生命周期与编辑器回调留在各类型的 partial 文件中；编辑模式支持集中于 `Runtime/Core/EditorSupport`，自定义 Inspector 放在 `Editor` 程序集。

当前实现聚焦 HUD 几何与分层渲染，不提供 UGUI 的 Mask、RectMask2D、CanvasGroup 子节点效果、射线检测、TextMesh Pro 等完整特性。若将来需要保留跨 Layer 的精确交错顺序或遮罩边界，需要重新设计输出分段；单纯增加 Mesh submesh 不能解决这些排序问题。

## 示例组织

`Sample/Runtime` 保留在 package 内，示例资源可直接在 Unity 中查看和编辑。示例脚本由独立的 `fancyhub.batchui.sample` asmdef 编译并引用运行时程序集；它们不会混入核心程序集。目录不用 `Samples~`，因为这里需要直接编辑和编译示例，而不是通过 Package Manager 导入副本。`Tests/Runtime` 留给 Unity Test Framework 测试。
