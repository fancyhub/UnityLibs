# Finite State Machine

## 概述

基于“状态、消息、处理结果、转换表”的通用状态机。支持同步和异步消息处理、带字段上下文的处理节点、独立状态监听器，以及可记录历史转换的映射表。依赖日志、对象池和集合包。

## 使用方法

状态处理通常继承 `FsmStateVTNormal<TState, TMsg, TResult>`，重写 `OnFsmStart`、`OnFsmMsg`、`OnFsmUpdate` 和 `OnFsmStop`，再向 `FsmStateTranMap<TState, TResult>` 添加转换。`FsmCreator.CreateFsm` 把处理表、转换表和 `EFsmMode.Sync/Async` 组合为 `IFsm<TState, TMsg>`：

- `Start()` 进入初始状态，`Stop()` 结束运行。
- `SendMsg(msg)` 投递消息，`Update()` 驱动处理和转换。
- `ProcAllMsgs()` 可在同步模式下处理完当前队列，`TryGetState()` 查询当前状态。

需要共享角色或战斗上下文时，用 `FsmStateVTWithContext<...>` 和 `CreateFsmWithContext`；处理函数集中在一个监听器时，用 `IFsmStateListener<TState, TMsg>` 和 `CreateFsmWithListener`。需要返回上一状态时选 `FsmStateTranMapHistory<TState, TResult>`。

## 设计思路

状态机不把业务逻辑写进状态机内核。虚拟表按状态提供处理节点，转换表只回答“当前状态处理得到某个结果后去哪里”，两者可以独立测试和复用。`SendMsg` 先进入队列，再由 `Update`/`ProcAllMsgs` 消费，避免一个回调中递归切状态破坏当前调用栈。

异步模式用于需要等待或分步推进的节点；同步模式在一次处理中推进到稳定状态。历史转换表额外保存被覆盖的路径，适合返回键、战斗回退和编辑流程。
