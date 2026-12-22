# Clock

## 概述

为计时、暂停和倍速逻辑提供统一的 `IClock`。时间单位为毫秒，`Scale` 默认以 `1000` 表示 1 倍速。包含 Unity 帧时间、本机时间、服务器时间、手动时间以及可叠加缩放和暂停的装饰器。

## 使用方法

业务层只依赖 `IClock`，在初始化处决定具体实现：

```csharp
using FH;

IClock clock = new ClockUnityTime(ClockUnityTime.EType.UnscaledTime, from_zero: true);
```

`ClockUnityTime.EType` 可区分受 `Time.timeScale` 影响的时间和不受影响的时间；`ClockLocal` 与 `ClockSvr` 分别读取本机和服务器时间，`ClockManual` 用于测试或由外部推进的时间轴。需要单独暂停、倍速某个系统时，用 `ClockDecorator` 包装基础时钟，再通过其 `Pause`、`Scale` 控制该系统的推进速度。

## 设计思路

时钟只负责回答“现在经过了多少毫秒”，不绑定定时器或业务更新。`ClockDecorator` 将倍率、除数和暂停叠加在基础时间上，因此同一进程可以同时存在游戏时钟、UI 时钟和不受暂停影响的真实时钟。除 Unity 帧时钟外，实现尽量不依赖 Unity 主线程，便于后台线程读取服务器时间。

时间值统一为 `long` 毫秒。倍率使用整数 `Scale`，避免累加浮点误差；需要浮点配置时通过 `ScaleFloat` 转换。各实现不自动注册全局单例，由持有者负责共享和更新。
