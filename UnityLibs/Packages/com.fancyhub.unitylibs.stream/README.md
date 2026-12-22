# Stream

## 概述

补充基础 I/O 工具：可增长块缓冲、可回放的字节读取流、XOR 变换流，以及 Socket 的完整读写/跳过辅助。适用于协议封包、加密载荷和需要先知道长度再写头部的数据格式。

## 使用方法

- `BlockWriter` 先写入 `MemoryStream`，按嵌套块记录位置，结束时把修正后的长度和内容写到目标流；使用 `Begin`、`BeginBlock`、`EndBlock`、`End` 管理层级。
- `BufferReader` 是围绕 `byte[]` 的只读 `Stream`，可按偏移构造、读取指定字节和定位。
- `new StreamXOR(stream, keyBytes)` 或字符串密钥包装现有流，读写时按密钥循环异或；关闭包装流的语义取决于组合方式。
- `TcpBlockOp.Read/Write` 循环直到读满或写完指定长度，避免把一次 Socket 调用误认为完整包；`Skip` 用于丢弃固定长度载荷。

## 设计思路

这些类保持 `System.IO.Stream` 或静态 Socket 帮助方法的低层定位，不建立消息对象模型。`BlockWriter` 解决长度字段必须写在内容之前的矛盾，`BufferReader` 用于已经拿到完整包的场合，XOR 仅作轻量数据变换而非安全加密。Socket 辅助方法返回 false 表示连接提前关闭或出错，调用方据此结束读取，不把部分包交给上层解析。
