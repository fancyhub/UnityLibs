# Asset Bundle Manager

## 概述

依据构建产出的 `BundleManifest`，把资源路径解析为 AssetBundle，维护 Bundle 的依赖、共享引用和当前是否需要下载。它不负责下载，也不负责构建 Bundle；加载器和文件状态由外部实现。依赖日志、内存池和集合包。

## 使用方法

实现 `IBundleMgr.IExternalLoader`，返回 `BundleManifest`、Bundle 文件状态以及 `IExternalRef`。初始化时把配置和加载器交给管理器：

```csharp
using FH;

BundleMgr.InitMgr(config, externalLoader, disableInEditor: false);
```

运行时用 `BundleMgr.LoadBundleByAsset(assetPath)` 获取 `ICSPtr<IBundle>`，同一份 Bundle 的引用计数由管理器维护。对返回引用掉最后一个计数后，Bundle 会在可回收时卸载；可通过 `GetAllNeedDownload` 从资源集合反推缺少的 Bundle，通过 `GetBundleManifest`、`Snapshot` 检查状态。退出时调用 `BundleMgr.Destroy()`。

## 设计思路

`BundleManifest` 是构建端和运行端的契约：每个 Bundle 记录名称、依赖索引与包含资源，资源路径通过索引表快速定位。`IBundle` 按需加载 Bundle 和其中资源，并以引用计数保持已加载对象。`EBundleFileStatus` 只描述文件是否存在及是否需下载，下载进度与文件管理位于独立模块。

共享依赖通过 `GetAllDeps` 展开，避免上层自行遍历清单。释放以引用为零和回收策略为准，不立即无条件卸载仍被其他资源使用的依赖包。`UnloadAllLoadedObjects` 可配置，启用后卸载 Bundle 会同时销毁它创建的资源对象；只卸载容器而保留对象时应显式关闭。
