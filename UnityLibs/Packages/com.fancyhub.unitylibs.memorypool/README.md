# Memory Pool

## 概述

为频繁创建和释放的托管对象提供通用对象池、版本化句柄、引用计数对象、批量释放辅助和临时集合租借。池本身不解决线程竞争之外的实例初始化；派生对象通过 `OnPoolNew`、`OnPoolRelease`、`OnPoolDestroy` 管理状态。依赖日志与集合包。

## 使用方法

普通托管对象继承 `CPoolItemBase` 后用 `GPool.New<T>()` 获取，以 `Destroy()` 释放；释放后版本号递增，旧的 `CPtr<T>` 会自动失效，降低“已经回收但还拿着旧引用”的风险。需要在多个持有者之间共享时继承 `SPoolItemBase`，使用 `SPtr<T>`/`ICSPtr<T>` 和 `IncRef`、`DecRef`，最后一次释放时归还池。

```csharp
sealed class Message : CPoolItemBase
{
    public int Value;
}

var msg = GPool.New<Message>();
CPtr<Message> handle = msg;
msg.Destroy();
bool stale = handle.Null; // true
```

`SimplePool` 和 `AutoList<T>`、`AutoSet<T>`、`AutoDict<K,V>` 用于返回临时工作集合；`PtrList` 按加入顺序的逆序销毁一组 `IDestroyable`；`Boxing<T>` 与 `RefPrimitive<T>` 用于模拟引用或值装箱；`TSPool<T>` 提供加锁池。

## 设计思路

池化对象脱离全局 GC 压力，生命周期由明确接口描述。`CPtr` 独占销毁权并校验对象版本，`SPtr` 通过引用计数共享所有权，两类句柄只保存目标引用和版本，不复制目标对象。销毁回调负责清空字段和解除外部订阅；池回收只表示实例可复用，不代表资源可以泄漏。

`GPool` 按类型维护池，`TSPool` 以锁保护跨线程访问。池内统计记录新建、回收、使用中数量和峰值，可用于定位热点对象。调用方不得把已回收对象继续放进容器或事件列表。
