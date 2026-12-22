# StreamingAssets File System

## 概述

为不同平台提供统一的 StreamingAssets 访问接口。普通平台和编辑器直接读文件；Android 可从 APK 内压缩资源读取，也可读取外部 OBB Zip 条目。运行时 API 为 `SAFileSystem`。

## 使用方法

用 `SAFileSystem.OpenRead(relativePath)` 打开流、`ReadAllBytes(relativePath)` 一次读取、`CheckPath` 检查路径，以及 `GetAllFileList`/`GetFileList` 枚举文件。Android OBB 可用 `SAFileSystem.EdSetObbPath` 指定包路径，再由文件系统根据环境处理 APK/OBB。读取完成后释放返回的流。

Android 原生桥接位于 `CppProj~`，需要先按其中脚本和 NDK 环境生成插件；接入工程应确认目标 ABI 下插件已随包安装。普通编辑器环境使用托管实现，不需要构建原生库。

## 设计思路

`ISAFileSystem` 把平台差异收在三个实现中：普通目录、APK 和 OBB。APK 内资源可能被压缩，Unity 的普通文件路径不一定能直接打开，因此 Android 实现通过原生 IO 提供可寻址流；OBB 实现读取 Zip64 中央目录并按偏移打开条目。文件管理器只依赖该统一入口，不直接写各平台条件分支。

流式读取在 Android 上开销高于普通文件，热路径应缓存已读取的配置或批量读取小文件。OBB 条目必须完整存在，目录或包缺失会由上层文件清单判定为未就绪。
