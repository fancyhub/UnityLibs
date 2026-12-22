# UI Red Dot

## 概述

基于路径树的红点系统。业务节点可设置计数，父路径自动汇总；`Link` 把真实节点映射到虚拟路径，使同一数据可以出现在多个入口；监听者收到计数和新增长标记。编辑器提供红点树查看窗口。依赖日志、集合、字符串、事件集和值树包。

## 使用方法

启动时调用 `UIRedDotMgr.Init()`。用斜杠或约定分隔符组成路径更新绝对值：

```csharp
UIRedDotMgr.Init();
UIRedDotMgr.Set("Mail/Reward", 3);
UIRedDotMgr.Set("Mail/System", 1);

UIRedDotValue total = UIRedDotMgr.Get("Mail");
UIRedDotMgr.Update(); // 派发排队的变化事件
```

`Set(path, count)` 设置的是绝对计数，不是增量；计数变大时 `IncrementFlag` 为 true，用 `ResetIncrementFlag(path)` 清除。`Link(realPath, virtualPath)` 给同一真实数据创建备用入口，`Unlink` 解除，`Del` 删除节点并汇总父级变化。监听通过 `Reg(path, handler)`，返回的 `Handle` 在销毁时取消。

项目视觉组件可继承 `UIRedDotBehaviourBase` 或直接实现 `UIRedDotBehaviour`，在 `BindWithParam`、`BindPath`、`Bind`、`UnBind` 中决定如何显示 `UIRedDotValue`。编辑器 `EdRedDotViewWindow` 可检查树结构。

## 设计思路

红点事实保存在 `ValueTree<InnerNodeData>` 中，节点类型区分手动业务节点、自动父节点和虚拟映射节点。每次变化先更新祖先计数并写入变化列表，再由虚拟节点映射把结果传播到其他路径；事件异步排队，`Update()` 在主线程统一派发，所以一次业务更新不会让监听者在半更新状态中收到多次通知。

路径是字符串片段 `Str`，配合值树减少临时字符串分配。没有映射的目标路径只用于显示，不应被调用方当作数据节点监听；映射节点也不会再次向事件系统发出独立消息，避免多入口互相触发形成循环。
