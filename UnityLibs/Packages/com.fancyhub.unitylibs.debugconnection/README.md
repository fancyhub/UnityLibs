# Debug Connection

## 概述

让 Unity 编辑器通过 TCP 连接正在运行的 Player，传输自定义消息、连接信息和远程层级命令。包含运行在真机的服务端、编辑器客户端、ADB 端口转发、历史记录以及可选的 Remote Hierarchy 窗口。无外部包依赖。

## 使用方法

Player 侧在进入 Play 模式后调用 `DebugConnectionServer.StartServer(preferredPort, portCount)`，它从首选端口开始寻找空闲端口并启动监听；每帧由主线程调度内部消息，退出时调用 `Stop()`。业务协议定义 `Guid` 消息 ID，服务端用 `Register/Unregister` 监听，用 `Send`、`SendTo`、`Broadcast` 发送字节或字符串。

编辑器侧通过 `Tools/FancyHub/Debug Connection/Connection` 打开连接窗口，可连接局域网地址或在 Android 上使用 ADB 转发；`DebugConnectionClient` 提供相同的注册和收发接口。连接后可用 `Tools/FancyHub/Debug Connection/Remote Hierarchy` 查看并修改远端对象的激活状态和组件启用状态。Remote Runtime 逻辑会在模块加载时自动注册层级协议，也可手动调用 `DebugConnectionRemoteHierarchyService.Register()`。

## 设计思路

连接协议使用长度受限的帧：帧头包含类型、消息 ID 和载荷长度，Hello 消息声明连接角色，服务端通过握手区分编辑器客户端与 Player。网络线程只读写 Socket 和队列，Unity API 统一投递到主线程，因此自定义处理器在稳定的线程上下文执行。

编辑器与 Player 通过同一消息 ID 合同通信。Remote Hierarchy 不是另一条网络通道，而是在通用消息上实现的请求/响应协议；不加载该程序集时，基础连接仍可工作。调试端口仅用于开发和内网诊断，不提供认证加密，不应暴露到不可信网络。
