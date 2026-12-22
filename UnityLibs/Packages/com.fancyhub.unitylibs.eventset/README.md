# Event Set

## 概述

按 Key 组织的轻量事件分发器。`EventSet1<TKey>` 支持不同值类型的无返回值 Action，`EventSet2<TKey, TValue>` 为固定值类型提供 `IHandler`、无参 Action、`Action<TValue>` 和 `Action<TKey, TValue>` 四类订阅，并可把触发排队到稍后执行。依赖日志、内存池和集合包。

## 使用方法

使用 Key 注册监听，保存句柄用于取消：

```csharp
using FH;

var changed = new EventSet2<int, string>();
var handle = changed.Reg(1, (string value) => { /* 响应 */ });
changed.Fire(1, "ready");
handle.Destroy();
```

`EventSet1` 用 `Reg<TValue>(key, action)` 注册，支持 `Action<TValue>` 和 `Action<TKey,TValue>`，再由 `Fire<TValue>(key, value)` 触发同一 Key 同值类型的回调。`EventSet2` 的 `FireAsync` 把触发加入队列，随后用 `ClearEventQueue` 丢弃或通过类提供的处理流程派发；它适合在回调期间避免重入。`Reg` 还可返回 `Auto` 句柄，句柄池回收时自动销毁注册。

## 设计思路

事件表只保存委托和句柄，不依赖 UnityEvent 或反射。Key 通过可传入的 `IEqualityComparer<TKey>` 比较；同一 Key 可保存多个监听。`Handle` 内含对事件表的版本化引用，销毁其中一个监听只移除自己的 ID，不会影响遍历中的其他监听。

`EventSet1` 允许一个 Key 下按值类型分派，以支持不同载荷共享事件名；`EventSet2` 固定一个值类型，减少泛型匹配和装箱。事件分发仍是同步、单线程模型，不应由多个工作线程直接修改同一事件表；跨线程通知应投递到队列后在主线程 Fire。
