# Virtual File System Manager

## 概述

把多个本地目录、标准 Zip 或 LZ4 Zip 挂载到同一套虚拟路径下，并统一提供 `OpenRead`、`ReadAllBytes`、`ReadAllText`。它还包含归档构建配置和写入实现。依赖日志、内存池和 LZ4 包。

## 使用方法

通过 `VfsMgr.InitMgr(config)` 初始化，用 `VirtualFileSystem_Dir`、`VirtualFileSystem_Zip` 或 `VirtualFileSystem_Lz4Zip` 创建文件系统，再调用 `VfsMgr.Mount` 注册。挂载项有独立名称，可按路径读取或通过 `GetAll`、`UnMount`、`UnMountAll` 管理；`RemountAll` 用于更新归档打开状态，退出时调用 `Destroy()`。

`VFSManagement.Builder.BuilderConfig` 描述待构建的目录和归档项；`Lz4ZipFile` 可直接 `LoadFromFile`、`LoadFromStream`、`UnZipFile` 或按目录和文件列表生成 Zip/Lz4Zip。标准 Zip 在运行时由对应文件系统读取。

## 设计思路

每个 `IVirtualFileSystem` 负责一种来源的路径解析和流创建，`VfsMgr` 只保存挂载顺序并转发查询。目录系统直接访问文件，Zip 系统建立索引后按需读取，Lz4Zip 系统借助流式压缩读取包内条目。相同虚拟路径可由挂载顺序决定优先级，但业务应避免依赖重复文件名的隐式覆盖。

归档读取依赖压缩包自身不改变；修改底层文件后应重新挂载或重建。远端 ZIP 通常先下载到本地再打开，因为随机访问不支持未完整落盘的远程流。
