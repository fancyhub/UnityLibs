# Platform

## 概述

平台服务接口的聚合层，定义登录平台、推送系统和数据埋点三组管理器。包内提供统一调度、结果与渠道枚举，但不绑定某一家 SDK；具体渠道通过项目实现接口后注册。无外部包依赖。

## 使用方法

- 登录：实现 `ILoginPlatform`，处理自动登录、登录、注销、绑定、当前数据及平台支持查询；启动时 `LoginPlatformMgr.Init(platforms)`，收到结果后通过 `LoginPlatformMgr.GetLoginedPlatform()` 或 `GetLoginedData()` 取当前账号，用 `Login/Logout/AutoLogin` 发起操作，并通过 `AddEventHandler` 监听结果。
- 推送：实现 `IPushSystem`，启动时 `PushSystemMgr.Init(systems)`，按 `EPushSystemChannel` 注册用户、同步标签、安排本地推送或清理。
- 埋点：实现 `IDataReporter`，通过 `DataReporterMgr.Reg` 注册渠道，在登录态变化和游戏生命周期节点调用 `OnGameLogin/Logout`、`OnAuthLogin/Logout`，业务事件用 `ReportEvent` 发给一个或多个渠道。

平台和渠道枚举集中在 `Runtime/CustomDef`，接入新渠道时先扩展枚举，再让实现声明自己支持的枚举值。退出登录或切换账号时注销用户，退出应用时调用相应 `Destroy`。

## 设计思路

三个管理器都采用“静态门面 + 接口数组”的结构，让业务代码不直接依赖各家 SDK。登录结果区分用户取消、网络错误、未安装 App、无历史记录、超时和其他错误，操作类型单独标识，便于埋点与 UI 决定重试策略。推送按渠道位掩码广播，埋点可按渠道位掩码只上报部分系统。

管理器只负责路由和保存当前登录平台/数据，不实现原生 SDK、服务器鉴权或重试。实现内部应把异步回调转成这些接口的结果模型，并在未授权、版本不支持或未安装应用时返回明确状态；业务层仍需处理账号互踢和渠道数据合并。
