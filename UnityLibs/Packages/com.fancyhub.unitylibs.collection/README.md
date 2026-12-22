# Collection

## 概述

收集常用的托管容器和扩展方法，包括按值查找、快速删除和洗牌，链表节点操作，固定容量 FIFO，LRU 缓存以及一对多映射。无 Unity 运行时依赖，供其他包作为基础工具复用。

## 使用方法

- `List<T>.ExtFastRemoveAt(index)` 用末尾元素覆盖被删项，不保持原有顺序；`ExtRemove(key, out value)` 同时返回被删除的值。
- `KFifo<T>` 使用固定容量，以 `TryEnqueue`、`TryDequeue`、`TryPeek` 返回是否成功，适合每帧处理有限消息。
- `LruList<TKey, TVal>` 通过 `Set`、`TryGetVal`、`Remove` 管理最近使用顺序。
- `One2MultiMap<TKey, TVal>` 支持一键多值，提供 `Add`、`RemoveKey`、`RemoveVal`、`FindFirst`、`FindLast` 和 `ExtPop`。
- 链表的 `ExtMove2First`、`ExtPopFirst`、`ExtPopLast` 等方法复用节点，减少频繁增删时的分配。

## 设计思路

扩展方法保持 BCL 容器的原始语义，危险或会改变顺序的操作在名称中明确区分，例如 `ExtFastRemoveAt`。专用容器只补充标准库不直接提供、且仓库多个模块反复需要的场景：固定容量有界队列、LRU 和一键多值索引。它们都留在调用方线程中使用，不额外加锁；跨线程共享由外层队列或锁负责。
