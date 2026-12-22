# File Download Manager

## 概述

面向文件清单的异步下载队列。支持服务器基地址、并行工作线程、最大重试次数、暂停与恢复、下载进度与整体统计，并通过回调通知文件下载完成。依赖日志、内存池、集合、任务队列、HTTP 下载、状态机和文件管理包。

## 使用方法

启动时调用 `FileDownloadMgr.Init(config)` 并设置 `SetCallBack`；配置中可指定 `ServerUrl`、`WorkerCount` 和 `MaxRetryCount`。调用 `FileDownloadMgr.AddTasks(files)` 建立任务，在循环中执行 `FileDownloadMgr.Update()`。每个 `FileDownloadJobInfo` 提供 `Status`、`DownloadSize`、`TotalSize`、`Progress` 和原始 `UserData`，可单独 `Pause`/`Start`，也可按任务键查询。退出或重登时根据业务需要 `ClearAll()`。

## 设计思路

下载任务在 `JobDB` 中按文件名保存，Worker 在有界数量内从队列取任务，并通过状态节点实现等待、下载、失败重试和结束。HTTP 下载器执行同步分块请求，但由队列工作线程承载，结果再通知文件管理模块完成校验和归档。

任务状态和重试次数保存在任务对象上，暂停不会丢失进度。整体大小统计只做汇总，不在管理器内部做 UI。回调可能发生在工作线程或配置的调度边界，业务回调若访问 Unity 对象应自行切回主线程，或复用上层提供的队列。
