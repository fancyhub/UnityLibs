# Time Util

## 概述

集中处理 Unix 秒/毫秒时间、本机与服务器时区换算、每日/每周/每月重置时刻、日期格式化和倒计时。使用单调时钟计算短间隔，减少系统时间调整对倒计时的影响。无外部包依赖。

## 使用方法

通过 `TimeUtil.Unix`、`UnixMilli` 获取 UTC 时间戳，通过 `SvrUnix`、`SvrUnixMilli` 获取服务器时间；用 `DateUtil.SetSvrTimeZone` 设置服务器相对 UTC 的偏移，再做 `Loc2Svr`/`Svr2Loc` 或时间戳格式化。`DateUtil.GetNextDayReset`、`GetNextWeekReset`、`GetNextMonthReset` 以及带 `Svr` 后缀的重载用于计算下一次玩法重置时间。

```csharp
long nowMs = TimeUtil.SvrUnixMilli;
var nextReset = DateUtil.GetNextDayResetSvr(nowMs, resetHour: 5);
```

短倒计时使用值类型 `CoolDownTimer`：`CreateWithSec`、`CreateWithMillSec`、`CreateWithTimeStamp` 创建，检查 `IsReady`、`RemainTime`、`Progress`，需要重新计时调用 `Start`。与具体帧更新绑定的倒计时应把当前时钟或毫秒时间作为判定依据。

## 设计思路

真实时间戳和单调经过时间分开。服务器时间由本机基准加服务器时区偏移维护，不能被业务暂停或加速；日期重置只做日历计算，不注册定时器。`DateUtil.FixCultureInfo()` 固定数字和日期解析所需区域性，避免不同系统语言影响格式输出。

每日重置包含“到达边界后的下一次”语义；调用方应传入明确的服务器时间偏移和重置小时。时区配置通常在启动时设置一次，运行中变动会导致已缓存的日期显示不一致。
