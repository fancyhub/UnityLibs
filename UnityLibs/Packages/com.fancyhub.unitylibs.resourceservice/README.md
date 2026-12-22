# Resource Service

## 概述

这是一个聚合示例和场景编排组件，把文件、下载、Bundle、资源、场景、虚拟文件系统、配置表和多语言串联为一个可启动的 `ResService`。单独的基础包仍可各自使用；`ResService` 展示了它们在一个 Unity 场景中的推荐初始化顺序。

## 使用方法

把 `ResService` 挂到启动场景对象上，在 Inspector 的 `Config` 中设置 `Mode`、各管理器配置、输出与 Atlas 路径。`Mode` 可选择编辑器内 `AssetDatabase` 或运行时 `Bundle`；非编辑器环境会强制使用 Bundle。启动后 `Awake` 执行异步初始化，先安装文件层与下载器，再选择示例 ExternalLoader，初始化资源与场景管理器，等待 Android StreamingAssets 释放完成，挂载 VFS，最后加载配置表与多语言。

运行期间组件在 `Update` 中推进 `ResMgr`、`SceneMgr` 和 `FileDownloadMgr`。`ResServiceUtil` 的 `GetNeedDownloadFilesByAssetNames/Tags`、`DownloadFilesByTags`、`FetchRemoteFileManifest` 和 `Upgrade` 可扩展更新流程。`ResRuntimeDebugViewer` 是编辑器调试窗口。

## 设计思路

初始化从下到上：`FileMgr` 决定文件可用性，`BundleMgr` 把路径映射到 Bundle，`ResMgr` 加载对象与实例，`SceneMgr` 加载场景，`VfsMgr` 为配置表提供虚拟目录，`TableMgr` 与 `LocMgr` 最后消费文件。这样上层只看到稳定路径，文件来自 StreamingAssets、持久目录或远程下载对调用者保持一致。

包内 `SampleExternalLoader` 是适配模板。`BundleExternalLoader_FileMgr` 连接文件管理器与 Bundle 读取，`ResExternalLoader_Bundle` 连接 Bundle 与资源管理器，`SceneExternalLoader_Bundle` 连接 Bundle 与场景管理器，`ResExternalLoader_AssetDatabase` 提供编辑器直读路径。业务工程通常替换为自身清单路径、下载地址和资源目录规则。

## 构建与扩展

`Editor/AssetBundleBuilder` 和 `Editor/FileBuilder` 提供后处理步骤，用于生成 Bundle 清单、文件清单、VFS 与 Bundle 文件。调试快照用于定位当前资源、实例和包数量。由于这是组合层，它的 `package.json` 依赖最多；只需要单一能力时，直接引用对应的基础包即可。
