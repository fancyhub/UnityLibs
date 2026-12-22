# Message Queue

## 概述

按整数句柄注册 `IMsgProc<T>`，把消息异步排入 FIFO，再由主循环在限额内分发。支持同步直达、异步入队、注销处理器和单帧处理上限。依赖日志、对象池和集合包。

## 使用方法

模块启动时分配句柄并注册自身，结束前注销：

```csharp
using FH;

sealed class Receiver : IMsgProc<int>
{
    public void OnMsgProc(ref int msg) { /* 处理消息 */ }
}

var queue = new MsgQueue<int>();
int id = MsgQueueIdGen.GenId();
var receiver = new Receiver();
queue.Reg(id, receiver);
int value = 1;
queue.AsyncSendTo(id, ref value);
queue.ProcessMsgs(64);
queue.UnReg(id);
```

`SendTo(id, ref msg, sync: true)` 或 `SyncSendTo` 立即调用目标；默认异步路径先入队。`ProcessMsgs(maxCount)` 每次最多处理指定数量，达到上限时记录错误并保留剩余消息，适合发现循环发送。`Find` 查询处理器，`ClearMsgQueue` 清空待处理消息，`UnRegAll` 清空注册。

## 设计思路

接口和队列都围绕一个值类型消息展开，减少事件系统为每种载荷单独建类。处理器 ID 由公共生成器分配，避免多个队列的句柄冲突；目标在消费时重新查找，所以注销后残留消息会被丢弃而不会命中失效对象。队列无锁，设计用途是主线程或单一消费者线程；跨线程发送应由外层同步队列负责。
