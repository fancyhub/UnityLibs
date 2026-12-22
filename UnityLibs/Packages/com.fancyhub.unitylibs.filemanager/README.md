# File Manager

## 概述

管理版本清单、持久化文件目录、StreamingAssets 和远程待下载文件的位置与状态；编辑器侧提供构建步骤，将原始资源写入清单并生成版本信息。依赖日志、内存池、集合、StreamingAssets 文件系统、Unity 工具和位运算包。

## 使用方法

启动时用 `FileMgr.InitMgr(config, disable_in_editor)` 初始化，随后调用 `RefreshFileList()`。`FindFile(name, out fullPath, out location)` 定位文件，`GetFileStatus` 检查是否存在、CRC 或大小是否匹配，`OpenRead`/`ReadAllBytes` 读取已就绪内容。使用新 `FileManifest` 调用 `Upgrade` 可计算所需下载项；下载成功后把对应 `FileItem` 交给 `FileMgr.OnFileDownloaded`，再调用 `RefreshFileList`。`DeleteUnusedFiles` 按当前或新清单清理无用文件，退出时 `Destroy()`。

编辑器构建入口为 `FH.FileManagement.Ed.Builder.Build(config, target)`。`FileBuilderConfig` 可组合多个 `BuildStep` 和 `BuildCopyStreamingAsset`，生成文件清单及可选的 StreamingAssets 复制集。

## 设计思路

文件服务不直接发起 HTTP 下载，只维护“当前应有哪些文件、应该位于哪里、是否已完整”。`FileItem` 保存相对路径、大小、CRC、压缩标记和标签；`TagItem` 让调用者按逻辑标签而非具体文件名判断一组文件是否就绪。运行时会按持久化目录和 StreamingAssets 查询，必要时在 Android 上通过 `ExtractStreamingAssetsOperation` 把内置文件释放到可读位置。

清单升级只改变期望状态并返回缺失列表，下载器完成传输后再通知文件管理器更新当前版本，便于分步展示进度和失败重试。`disable_in_editor` 用于编辑器内直接读取源资源，避免本地构建产物和编辑器资源混用。
