# Task Queue

## 概述

为不支持可靠线程池的平台提供固定工作线程队列。后台执行 `Action`，完成后把回调排队到 Unity 主线程；任务可以取消，队列支持自动更新或手动更新。依赖日志、对象池和集合包。

## 使用方法

```csharp
using FH;

TaskQueue.Init(max_thread_count: 4, manual_update: false);
var task = TaskQueue.AddTask(
    () => { /* 后台线程工作 */ },
    () => { /* Unity 主线程回调 */ });

// task.Cancel();
```

初始化只需调用一次。默认工作线程数小于等于 0 时取 CPU 数量的两倍；常规项目让组件自动驱动回调。若把 `manual_update` 设为 true，需要每帧显式调用 `TaskQueue.Update()`。`ClearTasks` 清理尚未开始的待处理任务，任务句柄用版本检查避免取消后误操作已复用对象。

## 设计思路

执行体和主线程回调成对绑定，工作线程只跑同步 `Action`，无法直接访问 Unity API；回调进入线程安全队列，由 Unity 更新循环消费。队列状态由 `Pending -> Running -> WaitCallBack -> Finish` 推进，取消只对尚未开始的任务生效，已在执行的工作不能在托管线程中被强制中止。

该模块不替代协程或 UniTask，只负责同步后台工作及回主线程的边界。需要取消长时间计算时，应把任务拆成短段并让业务代码协作检查取消标记。
