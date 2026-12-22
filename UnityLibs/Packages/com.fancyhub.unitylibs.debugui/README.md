# Debug UI

## 概述

基于 UI Toolkit 的运行时调试命令面板。它扫描标有 `[ActionView]` 的静态方法并生成按钮和参数输入框，也可加载 `DebugUICommandAsset` 中的脚本文本命令，适合在真机上切换状态、修改参数和执行简单诊断流程。

## 使用方法

在 UIDocument 所在对象上添加 `DebugUIIEntry`。给静态诊断方法加特性，启动时面板会扫描并生成对应操作：

```csharp
using FH.DebugUI;

public static class Cheats
{
    [ActionView("Game/Resource", "清空缓存")]
    public static void ClearCache() { }

    [ActionView("Game/Player", "设置等级")]
    public static void SetLevel(int level) { }
}
```

支持的参数类型由 `DebugUIInputFieldFactory` 创建输入控件，包括布尔、整数、无符号整数、浮点和字符串；不支持的类型会生成不可用输入。`DebugUIIEntry.Commands` 可挂多个 `DebugUICommandAsset`，脚本每行执行“命令 参数1 参数2”，支持 `//` 注释以及 `$变量` 替换，例如 `asset show_character 1001`。调用 `Toggle()` 显示或隐藏面板，关闭按钮会禁用入口对象。

## 设计思路

Action 视图使用反射发现方法，但只调用无实例的静态方法；参数 UI 和命令执行器共享同一批已注册方法。文本命令在执行前按行解析，找不到的命令会跳过，便于把多条诊断动作保存在 ScriptableObject 中。脚本文本替换只负责字符串代换，不提供表达式求值。

该工具面向开发包和测试环境。应在正式发布配置中排除调试入口与命令资产，避免把测试命令暴露给玩家。
