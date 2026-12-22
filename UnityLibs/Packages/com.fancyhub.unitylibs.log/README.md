# Log

## 概述

统一的日志门面。支持 Debug、Info、Warning、Error、Assert 分级，可按 `ELogLvl`/`ELogMask` 过滤，使用可选 Unity 对象作为上下文，并附带 Tag 日志、文件记录器和 UDP 记录器。无包依赖，其他 FancyHub 运行时包通常只依赖它输出诊断信息。

## 使用方法

启动时初始化一次：

```csharp
using FH;

Log.Init(enable_file: true, udp_address: null, udp_port: 1000);
Log.I("bundle {0} loaded", bundleName);
```

直接调用 `Log.D/I/W/E/Assert` 输出普通日志；需要固定模块前缀时，从 `Log.Create("Network", ELogLvl.Info)` 创建 `TagLog`，或在派生 `TagLogT<T>` 中用静态实例维护独立过滤级别。发布版本可通过 `SetMasks` 调整实际输出级别。

## 设计思路

`Log` 只提供稳定入口和级别过滤，格式化、Unity 控制台输出和落盘由 `LogPrinter`、`ILogRecorder` 实现。文件记录器与 UDP 记录器属于可附加 Sink，过滤器在进入昂贵字符串格式化前生效。`TagLogT<T>` 按类型创建独立日志器，避免把模块名作为字符串反复传入。

日志系统不拥有业务生命周期；记录器在初始化时注册，退出前应调用对应的销毁/清理流程关闭文件或 Socket。高频路径应先判断级别，Assert 条件失败时才组装错误文本。
