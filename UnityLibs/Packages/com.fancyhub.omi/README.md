# OMI（Oh My Inspector of Unity）

## 概述

一个轻量的 Odin 风格 Inspector 扩展，只处理编辑器绘制与交互，不替换 Unity 序列化，也不改变资源存储格式。特性位于 `FH.Omi` 命名空间，覆盖分组布局、条件显示与启用、只读状态、说明和颜色、下拉与对象预览、范围校验以及按钮回调。编辑器实现位于本包 `Editor` 程序集，运行时程序集仅保存特性定义。

## 使用方法

在字段、属性或方法上添加特性，继承 `Editor` 的 Inspector 可用 `OmiInspector`，或由项目已有 Inspector 调用 `OmiEditorGUI` 绘制目标对象：

```csharp
using FH.Omi;
using UnityEngine;

public sealed class DemoBehaviour : MonoBehaviour
{
    [FoldoutGroup("Stats")]
    [LabelText("生命上限")]
    [MinValue(0)]
    public int MaxHp = 100;

    [FoldoutGroup("Stats")]
    [ShowIf("EnableSpeed")]
    [Range(0f, 20f)]
    public float Speed = 5f;

    [ShowInInspector, ReadOnly]
    public bool EnableSpeed => MaxHp > 0;

    [Button("重置", ButtonSizes.Medium)]
    private void ResetStats()
    {
        MaxHp = 100;
        Speed = 5f;
    }
}
```

`OmiEditorGUI.Draw(memberInfo)` 绘制单个成员，`DrawGroup` 支持分组容器；`OmiObjectInspectorWindow` 可独立查看对象，`ScriptableObjectCreatorWindow` 可从菜单创建 ScriptableObject。`Button` 可调用带支持类型参数的方法，校验和值变化回调通过成员名或方法名解析。

## 设计思路

`OmiInspector` 把 Unity `SerializedObject`/`SerializedProperty` 与反射成员整理为 `OmiMemberInfo`，再交给 `OmiEditorGUI`。属性和方法只有在需要显示时进入绘制列表；分组特性先生成 `OmiGroupNode` 树，布局器按路径合并同一分组的成员，因此可组合 Box、Foldout、Tab、横排和竖排，而不必为每种组合写单独 Drawer。

条件与回调使用 `OmiMemberResolver` 按成员名读取值、调用方法或进行简单比较，避免把表达式编译器嵌入编辑器包。默认序列化和 Undo 仍由 Unity 属性系统负责；OMI 只决定何时隐藏、禁用或触发方法，不接管数据生命周期。编辑模式专属绘制与运行时特性分包，Player 构建只保留轻量 Attribute 类型。

## 支持的特性

### 布局与分组

- `[Group("Path")]`、`[BoxGroup("Name")]`、`[FoldoutGroup("Name")]`、`[TabGroup("Group", "Tab")]`
- `[HorizontalGroup("Name")]`、`[VerticalGroup("Name")]`、`[TitleGroup("Title", "Subtitle")]`、`[ToggleGroup("boolMember", "Title")]`
- `[PropertyOrder(order)]`、`[PropertySpace(before, after)]`、`[Indent(level)]`

### 可见性与状态

- `[ShowIf("memberOrMethod")]`、`[HideIf("memberOrMethod")]`，支持 `!` 取反和值比较
- `[EnableIf("memberOrMethod")]`、`[DisableIf("memberOrMethod")]`
- `[ReadOnly]`、`[ShowInInspector]`
- `[DisableInPlayMode]`、`[DisableInEditorMode]`、`[HideInPlayMode]`、`[HideInEditorMode]`

### 显示与控件

- `[LabelText("Text")]`、`[HideLabel]`、`[LabelWidth(width)]`、`[SuffixLabel("ms")]`
- `[Title("Title", "Subtitle")]`、`[InfoBox("Message", InfoMessageType.Info)]`、`[DetailedInfoBox("Summary", "Details")]`
- `[GUIColor(r, g, b)]` 或 `[GUIColor("GetColorMethod")]`
- `[ProgressBar(min, max)]`、`[MinMaxSlider(min, max)]`、`[EnumToggleButtons]`
- `[ValueDropdown("GetItems")]`、`[PreviewField(64)]`、`[InlineEditor]`
- `[FolderPath]`、`[FilePath]`、`[MultiLineProperty(4)]`
- 高级控件还包括 `InlineButton`、`PropertyRange`、`DisplayAsString`、`ToggleLeft`、`EnumPaging`、`AssetsOnly`、`SceneObjectsOnly`、`ChildGameObjectsOnly`、`DelayedProperty`、`Wrap`、`InlineProperty`、`HideMonoScript`、`TypeInfoBox`、`Searchable`

### 校验、集合与回调

- `[Required]`、`[ValidateInput("ValidateMethod", "Error message")]`
- `[MinValue(0)]`、`[MaxValue(100)]`
- `[OnValueChanged("OnChanged")]`、`[OnInspectorGUI]`
- `[Button("Run", ButtonSizes.Medium)]`，支持带参数方法
- `[ListDrawerSettings]`、`[TableList]`、`[TableColumnWidth]`、`[HideInTables]`、`[AssetList]`、`[AssetSelector]`、`[ColorPalette]`
