# Notice

## 概述

分频道的通知队列与显示容器。业务信息包装为 `INoticeItem`，进入指定 `ENoticeChannel` 的优先级队列；频道按配置选择单条或多条容器，控制显示时长、过期时间、占位位置、进出场效果和可见性。包内有示例 API、消息框和文字滚动条目，可替换为项目自己的 UI。

## 使用方法

1. 通过 `NoticeConfigAsset`（默认路径 `Assets/Res/UI/Config/NoticeConfig.asset`，菜单 `Create/fancyhub/NoticeConfig`）配置每个频道的 `Dummy` 位置、`Container` 类型与参数、`Channel` 可见性和效果。
2. 实现 `INoticeChannelRoot`，把频道根节点创建/释放占位对象的能力接入 UI；示例 `SampleNoticeChannelRoot` 展示节点查找方式。实现 `INoticeItem`，在 `Show` 中绑定对象，在 `FadeIn`、`FadeOut`、`Update` 中更新表现，`TryMerge` 可合并同类通知，`IsValid` 表示显示对象仍然有效。
3. 创建 `NoticeManager(clock)`，按配置为频道创建 `NoticeChannel` 并提供容器根、时钟、队列与 `NoticeContainer_Single` 或 `NoticeContainer_Multi`，通过 `AddChannel` 注册。投递通知时调用 `manager.ShowNotice(data, item)`；每帧调用 `manager.Update()`，退出时调用 `Destroy()`。
4. 用 `SetVisibleFlag(flag, value)`、`RaiseClearSignal` 控制整套显隐或清理。`NoticeData.Channel` 决定频道，构造参数中的 `duration` 为展示秒数，`DurationExpire` 为排队过期毫秒数，`Priority` 越高越先显示。

## 设计思路

通知系统拆成数据、条目表现、容器和频道四层。`NoticeData` 只保存调度规则和 `INoticeItem`，不依赖具体 Prefab；`NoticeChannel` 负责把数据排入 `NoticeDataQueue`，再由容器决定同时显示数、移动动画和条目包装。`NoticeItemWrapper` 管理对象从占位节点到目标位置的移动、淡入淡出和合并，容器关闭或隐藏时统一回收。

`NoticeContainer_Single` 一次显示一条并保留队列顺序，`NoticeContainer_Multi` 同时展示最多 `MaxShowCount` 条并支持上下方向与位移动画。条目可以自行实现合并，使连续伤害数字或同类提示复用节点。时钟传入管理器，所以暂停菜单可以拥有独立通知时间轴；`NoticeConfigAsset` 让策划调整位置和时长，无需修改调度逻辑。

## 扩展建议

自定义通知应实现完整的 `Show`、淡入淡出、`Update`、`TryMerge` 和 `Destroy`，不要在 `IsValid` 中创建或销毁对象。新频道需要在 `ENoticeChannel`、配置、`NoticeChannelRoot` 和工厂中保持一致。该包提供队列和 UI 驱动框架，不提供具体字体、Shader 或项目美术素材。
