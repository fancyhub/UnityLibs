# Http Downloader

## 概述

轻量的同步 HTTP 工具：读取远程内容或长度，以及把 URL 下载为本地文件。下载函数支持进度回调、CRC32 校验、取消令牌和断点续传模式。依赖日志与 Unity 工具包。

## 使用方法

`RequestFileContent(uri)` 返回完整字节数组，`RequestFileLength(uri)` 返回服务端长度。下载文件调用 `HttpDownloader.Download(remoteUri, localPath, fileSizeCallback, crc32, cancelToken, partialMode)`，返回 `HttpDownloaderError`。`crc32 > 0` 时会在完成后校验摘要；取消令牌会令下载返回取消状态；`EHttpDownloaderPartialMode` 控制是否复用已有的部分文件。

## 设计思路

下载器把 HTTP 请求、本地临时文件、Range 续传和失败重试基础操作放在静态工具内，不管理队列或全局生命周期。调用方负责线程，因此它可直接运行在后台 Worker，也可由简单脚本直接调用。进度回调报告当前文件字节与总字节，便于上层合并多个文件进度。

部分模式依赖服务器支持范围请求且已有文件与远程长度一致；不支持时会在必要时回退到完整下载。该工具只保证传输结果和 CRC，不自动移动最终文件到资源清单目录，也不替代应用层版本检查。
