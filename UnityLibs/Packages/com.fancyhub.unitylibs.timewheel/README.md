# Time Wheel

## 概述

由 `IClock` 驱动的分层时间轮定时器。支持单次、重复、带用户数据、序列延迟，以及可等待的 `TimerMgr.Wait`；相比每帧排序全部定时器，适合大量延迟触发任务。依赖日志、时钟、位运算、集合和内存池。

## 使用方法

最简入口是静态 `TimerMgr`：

```csharp
using FH;

TimerMgr.Init();
TimerId id = TimerMgr.AddTimer(_ => { /* 到时回调 */ }, 1500);

void Tick()
{
    TimerMgr.Update();
}
```

`AddTimer` 的延迟单位是毫秒，`Cancel` 取消尚未触发的定时器，`Wait(ms)` 返回可 `await` 的 `Awaitable`。需要复用同一时间轮的多个独立系统时，用 `TimerMgr.CreateSimple(clock)` 创建 `ITimerDriver`，再调用 `TimerMgr` 对外的驱动接口或创建 `Timer`、`Timer<T>`、`TimerSeq`。`TimerSeq` 用 `AddDelay`、`AddOnce`、`AddRepeat`、`AddUpdate` 组织连续动作。

## 设计思路

时间轮把延迟时间拆到不同粒度槽位，到期时才把槽内任务迁移到更细粒度的轮或执行回调。调度由传入的 `IClock` 决定，所以业务暂停、服务器时间或手动测试时间都可复用同一套定时器。定时器对象从池中获取，取消和触发后通过 `TimerId` 版本避免误删新任务。

`Update` 只推进到当前时钟；回调中创建或取消定时器是受支持的常见路径。若回调中执行重逻辑，应当投递到任务系统，避免阻塞时钟推进和同槽其他任务。
