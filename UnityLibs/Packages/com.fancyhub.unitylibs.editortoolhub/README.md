# Editor Tool Hub

## 概述

把多个小型编辑器工具组合在一个可停靠、可拆分、可保存布局的窗口中。工具模块返回 UI Toolkit 的 `VisualElement`；也可以是传统 IMGUI 工具或反射适配的现有 `EditorWindow`。无运行时依赖。

## 使用方法

通过菜单 `Tools/FancyHub/Editor Tool Hub` 或 `EditorToolHubWindow.Open()` 打开窗口。内置模块包括 Selection、Quick Actions 和 IMGUI Sandbox；已发现的 EditorWindow 也可被适配成工具面板。布局由 `EditorToolHubLayoutData` 描述为面板与分割节点，并保存到 `EditorToolHubLayoutAsset`，下次打开时恢复。

自定义工具创建一个实现 `IEditorToolModule` 的类并添加 `[EditorToolModule]`：

```csharp
using FH.EditorToolHub;
using UnityEngine.UIElements;

[EditorToolModule("studio.asset-audit", "资源检查", Category = "Studio", Order = 20)]
public sealed class AssetAuditModule : IEditorToolModule
{
    public VisualElement CreateGUI(EditorToolModuleContext context)
        => new Label("在这里创建工具界面");
}
```

需要清理订阅时同时实现 `IEditorToolModuleLifecycle.OnDisable`。只写 IMGUI 时可继承 `IMGUIEditorToolModule` 并重写 `OnGUI`。

## 设计思路

工具中心只负责发现、布局和宿主窗口，不规定每件工具的内部实现。`EditorToolModuleAttribute` 提供稳定 ID、标题、分类、顺序和默认布局信息，注册表据此创建模块；`EditorToolModuleContext` 提供窗口与宿主能力。布局采用树形面板/分割节点，因此调整分隔条后可直接序列化为 Asset，不需要为每种组合另写窗口。

IMGUI 兼容层把旧内容包在 `IMGUIContainer` 中；EditorWindow 适配器通过反射创建或包装现有窗口内容，帮助旧工具逐步迁移。模块应当在 `CreateGUI` 中创建视图、在生命周期回调里解除静态事件，避免编辑器重载后残留引用。
