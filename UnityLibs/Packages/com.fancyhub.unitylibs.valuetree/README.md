# Value Tree

## 概述

以整数、枚举或字符串片段为键的树形值容器。节点保存任意 `T Data`，可用路径一次访问多层子节点，支持自动创建、覆盖、删除、遍历和对象池回收。依赖日志、集合、内存池和字符串包。

## 使用方法

```csharp
using FH;

var root = ValueTree<int>.Create('.');
root.ExtSetByPath("player.level", 12);
int level = root.ExtGetByPath("player.level", auto_create: false).Data;
root.ExtDelByPath("player.level");
root.Destroy();
```

`Create(separator)` 决定路径分隔符；`Get`、`GetByPath`、索引器和 `ExtGetByPath` 查询节点，`Set`、`ExtSetByPath` 写入，`ExtDelByPath` 删除整棵子树。`GetChildren()` 提供当前层级的字典，`Count` 返回直接子节点数量。键可以由 `int`、`long`、`string` 或 `Str` 隐式转换为 `Idx`，也支持显式 `Str`。

## 设计思路

树节点从池中分配，新增路径只创建缺少的层级，删除节点会递归回收后代。节点保存父指针和自身键，因此可从头向下查找子级，也可在清理时解除父级关系。`ValueTree<T>` 实现 `ICPtr`，非根节点调用 `Destroy` 会从父节点移除并销毁自身。

路径字符串只在调用时解析为多个 `Idx`，并不缓存为用户可见对象。节点的 `Data` 不负责销毁引用类型资源；删除子树前如需释放资源，应先遍历并完成业务清理，或让 T 自带明确的释放约定。
