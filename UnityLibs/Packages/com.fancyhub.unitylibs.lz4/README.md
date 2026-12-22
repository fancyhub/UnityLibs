# LZ4

## 概述

包含托管 LZ4 编解码实现与 `LZ4Stream`，可一次性压缩/解压数组，也可把普通流包装成按块压缩或解压的流。核心运行时无需外部插件，可用于文件、包体和自定义归档。

## 使用方法

一次性数据处理可使用 `LZ4Codec.Wrap`、`Unwrap`，或需要明确输出长度时使用 `Encode`、`Decode`。处理已有流时创建 `LZ4Stream`：

```csharp
using System.IO;
using FH;

using var input = File.OpenRead("data.bin");
using var compressed = File.Create("data.lz4");
using var encoder = new LZ4Stream(compressed, LZ4StreamMode.Compress);
input.CopyTo(encoder);
```

读取时以 `LZ4StreamMode.Decompress` 包装压缩流，再按普通流读取。`LZ4StreamFlags.HighCompression` 可选择高压缩模式，`blockSize` 控制单块工作区大小；读写完成后必须释放外层流以确保尾部块刷新。

## 设计思路

实现分为纯托管 LZ4 编解码核心、平台安全实现和控制块格式的流适配层。`LZ4Stream` 以固定大小块工作，内存占用由块大小决定，不需要把整个文件一次解压到内存。压缩数据带块头和长度信息，因此读取端必须使用匹配的 `LZ4Stream` 格式，不能把任意原始 LZ4 块直接当成流。

虚拟文件系统等上层模块只通过流接口使用压缩结果，避免和具体归档布局耦合。该包提供算法和流，不负责文件名、索引或目录挂载。
