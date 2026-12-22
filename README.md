# FancyHub UnityLibs

## 概述

本仓库包含 FancyHub 在 Unity 项目中使用的 UPM 包，覆盖基础数据结构、资源与文件系统、UI、调试工具、构建扩展和平台接入。代码按 `Runtime`、`Editor`、`Tests` 等目录拆分程序集；编辑器能力通过独立的 Editor 程序集提供，不会进入 Player 构建。

各包保持较小的职责边界。资源加载、下载、场景和对象实例池等模块通过接口解耦，具体项目可以替换实现；`com.fancyhub.unitylibs.resourceservice` 则给出了把这些模块组合起来的示例。

## 使用方法

`UnityLibs/` 是 Unity 工程，UPM 包位于 `UnityLibs/Packages/`。可以使用 Unity Hub 打开 `UnityLibs/`，也可以在业务工程中通过 Unity Package Manager 的 Git 依赖按需添加单个包：

```json
{
  "dependencies": {
    "com.fancyhub.unitylibs.bitutil": "https://github.com/fancyhub/UnityLibs.git?path=/UnityLibs/Packages/com.fancyhub.unitylibs.bitutil#master"
  }
}
```

包之间的版本依赖由各自的 `package.json` 声明。使用某个包前，请先阅读对应文档。`UnityLibs/Assets/` 用于仓库内的集成与验证场景，接入业务工程时通常只需要 `UnityLibs/Packages/` 中所选的包。

## 设计思路

基础库采用值类型、对象池、显式生命周期和可替换接口来控制 GC 与平台差异；上层系统组合这些能力，而不是让底层工具反向依赖资源系统。编辑器扩展优先把配置保存为 `ScriptableObject` 或独立 Asset，便于版本管理；调试工具、平台桥接和各平台的 `ExternalLoader` 示例集中在各自包内，供接入工程替换。

大多数管理器不会自动创建隐藏的单例生命周期。需要逐帧推进的模块通常提供 `Update()`，需要初始化的模块提供 `Init`/`InitMgr` 并配套 `Destroy()`。调用方应保持初始化和销毁对称，并在退出或切换场景时释放自己创建的引用。

## 包索引

### 基础能力

| Package | 说明 |
| --- | --- |
| [com.fancyhub.unitylibs.bitutil](UnityLibs/Packages/com.fancyhub.unitylibs.bitutil/README.md) | 固定位数位集、枚举位掩码和字节序读写 |
| [com.fancyhub.unitylibs.clock](UnityLibs/Packages/com.fancyhub.unitylibs.clock/README.md) | 本地、服务器、Unity 时间和可缩放时钟 |
| [com.fancyhub.unitylibs.collection](UnityLibs/Packages/com.fancyhub.unitylibs.collection/README.md) | 容器扩展、FIFO、LRU、一对多映射 |
| [com.fancyhub.unitylibs.csv](UnityLibs/Packages/com.fancyhub.unitylibs.csv/README.md) | 低分配 CSV 读取、表头访问和写出 |
| [com.fancyhub.unitylibs.eventset](UnityLibs/Packages/com.fancyhub.unitylibs.eventset/README.md) | 按 Key 的轻量事件分发与异步派发 |
| [com.fancyhub.unitylibs.fixedmath](UnityLibs/Packages/com.fancyhub.unitylibs.fixedmath/README.md) | 千分位定点数、向量、四元数及 Unity 类型互转 |
| [com.fancyhub.unitylibs.fsm](UnityLibs/Packages/com.fancyhub.unitylibs.fsm/README.md) | 消息驱动的状态机与状态转换表 |
| [com.fancyhub.unitylibs.log](UnityLibs/Packages/com.fancyhub.unitylibs.log/README.md) | 分级日志、Tag 日志和日志记录器 |
| [com.fancyhub.unitylibs.lz4](UnityLibs/Packages/com.fancyhub.unitylibs.lz4/README.md) | LZ4 编解码和流式读写 |
| [com.fancyhub.unitylibs.memorypool](UnityLibs/Packages/com.fancyhub.unitylibs.memorypool/README.md) | 托管对象池、版本化引用和资源生命周期辅助 |
| [com.fancyhub.unitylibs.msgqueue](UnityLibs/Packages/com.fancyhub.unitylibs.msgqueue/README.md) | 按句柄注册处理器的消息队列 |
| [com.fancyhub.unitylibs.objectstream](UnityLibs/Packages/com.fancyhub.unitylibs.objectstream/README.md) | 对象通道、TCP Socket 字节流与 AES 包流 |
| [com.fancyhub.unitylibs.str](UnityLibs/Packages/com.fancyhub.unitylibs.str/README.md) | 基于原字符串片段的低分配 `Str` |
| [com.fancyhub.unitylibs.stream](UnityLibs/Packages/com.fancyhub.unitylibs.stream/README.md) | 缓冲流、分块读写和 XOR 流 |
| [com.fancyhub.unitylibs.taskqueue](UnityLibs/Packages/com.fancyhub.unitylibs.taskqueue/README.md) | 后台任务队列和主线程回调 |
| [com.fancyhub.unitylibs.timeutil](UnityLibs/Packages/com.fancyhub.unitylibs.timeutil/README.md) | 时间戳、时区、重置时间、倒计时和服务器时间映射 |
| [com.fancyhub.unitylibs.timewheel](UnityLibs/Packages/com.fancyhub.unitylibs.timewheel/README.md) | 基于时钟驱动的时间轮定时器 |
| [com.fancyhub.unitylibs.unityutil](UnityLibs/Packages/com.fancyhub.unitylibs.unityutil/README.md) | Unity 对象、协程、路径、哈希和通用编辑器工具 |
| [com.fancyhub.unitylibs.valuetree](UnityLibs/Packages/com.fancyhub.unitylibs.valuetree/README.md) | 按整数或字符串路径索引的树形值容器 |

### 文件、资源与构建

| Package | 说明 |
| --- | --- |
| [com.fancyhub.unitylibs.assetbundlebuilder](UnityLibs/Packages/com.fancyhub.unitylibs.assetbundlebuilder/README.md) | AssetBundle 依赖分析、分组、拆分与构建 |
| [com.fancyhub.unitylibs.assetbundlemanager](UnityLibs/Packages/com.fancyhub.unitylibs.assetbundlemanager/README.md) | AssetBundle 与资源的引用计数管理 |
| [com.fancyhub.unitylibs.filemanager](UnityLibs/Packages/com.fancyhub.unitylibs.filemanager/README.md) | 版本清单、持久化文件、StreamingAssets 和构建步骤 |
| [com.fancyhub.unitylibs.filedownloadmanager](UnityLibs/Packages/com.fancyhub.unitylibs.filedownloadmanager/README.md) | 支持暂停、重试和队列的 HTTP 文件下载 |
| [com.fancyhub.unitylibs.httpdownloader](UnityLibs/Packages/com.fancyhub.unitylibs.httpdownloader/README.md) | 轻量 HTTP 内容与文件下载工具 |
| [com.fancyhub.unitylibs.virtualfilesystemmanager](UnityLibs/Packages/com.fancyhub.unitylibs.virtualfilesystemmanager/README.md) | 挂载目录、Zip 和 Lz4Zip 虚拟文件系统 |
| [com.fancyhub.unitylibs.streamingassetsfilesystem](UnityLibs/Packages/com.fancyhub.unitylibs.streamingassetsfilesystem/README.md) | Android APK/OBB 与普通平台 StreamingAssets 读取 |
| [com.fancyhub.unitylibs.resourcemanager](UnityLibs/Packages/com.fancyhub.unitylibs.resourcemanager/README.md) | 资源引用、GameObject 实例池和预实例化 |
| [com.fancyhub.unitylibs.scenemanager](UnityLibs/Packages/com.fancyhub.unitylibs.scenemanager/README.md) | 可替换加载器的异步场景管理 |
| [com.fancyhub.unitylibs.resourceservice](UnityLibs/Packages/com.fancyhub.unitylibs.resourceservice/README.md) | 文件、Bundle、资源、场景、VFS 与下载的组合服务 |
| [com.fancyhub.unitylibs.table](UnityLibs/Packages/com.fancyhub.unitylibs.table/README.md) | 配置表读取、索引构建与多语言表加载 |
| [com.fancyhub.unitylibs.protobuf](UnityLibs/Packages/com.fancyhub.unitylibs.protobuf/README.md) | Protobuf 运行时、Proto 生成器和 Roslyn 源生成器 |
| [com.fancyhub.unitylibs.localization](UnityLibs/Packages/com.fancyhub.unitylibs.localization/README.md) | 多语言设置、运行时查表与 Text/Image 本地化组件 |

### UI 与交互

| Package | 说明 |
| --- | --- |
| [com.fancyhub.unitylibs.batchui](UnityLibs/Packages/com.fancyhub.unitylibs.batchui/README.md) | 按 Layer 批量生成并合批的 Mesh UI |
| [com.fancyhub.unitylibs.uguiutil](UnityLibs/Packages/com.fancyhub.unitylibs.uguiutil/README.md) | UGUI 按钮、安全区、屏幕适配和射线辅助 |
| [com.fancyhub.unitylibs.uguiresutil](UnityLibs/Packages/com.fancyhub.unitylibs.uguiresutil/README.md) | 图片/原始图片资源设置、图标映射和富文本 |
| [com.fancyhub.unitylibs.uimvp](UnityLibs/Packages/com.fancyhub.unitylibs.uimvp/README.md) | UI Scene、页面组、View、层级和滚动列表框架 |
| [com.fancyhub.unitylibs.uireddot](UnityLibs/Packages/com.fancyhub.unitylibs.uireddot/README.md) | 树形红点聚合、事件绑定和项目特化行为 |
| [com.fancyhub.unitylibs.uiviewgen](UnityLibs/Packages/com.fancyhub.unitylibs.uiviewgen/README.md) | 从 Prefab 生成 UIView 字段、引用和变体代码 |
| [com.fancyhub.unitylibs.webview](UnityLibs/Packages/com.fancyhub.unitylibs.webview/README.md) | Android、iOS、Windows 原生 WebView 封装与 JS 消息 |
| [com.fancyhub.unitylibs.notice](UnityLibs/Packages/com.fancyhub.unitylibs.notice/README.md) | 分频道通知队列、容器、合并与进出场效果 |

### 调试、平台与编辑器工具

| Package | 说明 |
| --- | --- |
| [com.fancyhub.unitylibs.debugconnection](UnityLibs/Packages/com.fancyhub.unitylibs.debugconnection/README.md) | 编辑器与真机之间的 TCP 调试通道和 Remote Hierarchy |
| [com.fancyhub.unitylibs.debugui](UnityLibs/Packages/com.fancyhub.unitylibs.debugui/README.md) | 运行时 Debug UI Toolkit 命令面板 |
| [com.fancyhub.unitylibs.device](UnityLibs/Packages/com.fancyhub.unitylibs.device/README.md) | 设备信息、平台权限以及 Android/iOS 构建后处理 |
| [com.fancyhub.unitylibs.share](UnityLibs/Packages/com.fancyhub.unitylibs.share/README.md) | Android/iOS 截图、保存到相册与分享 |
| [com.fancyhub.unitylibs.platform](UnityLibs/Packages/com.fancyhub.unitylibs.platform/README.md) | 登录平台、推送渠道和埋点上报的接口聚合 |
| [com.fancyhub.omi](UnityLibs/Packages/com.fancyhub.omi/README.md) | OMI Inspector 特性与 Editor 绘制实现 |
| [com.fancyhub.unitylibs.editortoolhub](UnityLibs/Packages/com.fancyhub.unitylibs.editortoolhub/README.md) | 可停靠、可拆分窗口的编辑器工具中心 |
| [com.fancyhub.gradle](UnityLibs/Packages/com.fancyhub.gradle/README.md) | 导出 Android Gradle 工程时复制模板资源 |

### 框架与预留包

| 目录 | 当前内容 |
| --- | --- |
| [com.fancyhub.unitylibs.daynightweather](UnityLibs/Packages/com.fancyhub.unitylibs.daynightweather/README.md) | 昼夜天气的数据计算与场景目标应用框架 |
| [com.fancyhub.unitylibs.charactercontroller](UnityLibs/Packages/com.fancyhub.unitylibs.charactercontroller/README.md) | 已声明包信息，当前没有实现源码 |
| [com.fancyhub.unitylibs.template](UnityLibs/Packages/com.fancyhub.unitylibs.template/README.md) | UPM 包模板，当前没有运行时代码 |
| [com.fancyhub.unitylibs.depplink](UnityLibs/Packages/com.fancyhub.unitylibs.depplink/README.md) | 本地预留目录，尚无 `package.json` 和源码 |

新增包时，应同时补充 `package.json`、对应目录的 README，并把链接加入上表。文档中的行为以代码当前实现为准；示例 Loader、测试和 Demo 是接入参考，不是所有业务项目必须使用的运行时依赖。

