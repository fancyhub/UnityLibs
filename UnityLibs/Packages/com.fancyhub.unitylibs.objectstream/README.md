# Object Stream & Channel

## 概述

提供线程安全的内存对象通道，以及面向 Socket、长度前缀包和 AES 加解密的 `IObjectStream<T>` 封装。对象通道用于生产者/消费者解耦，对象流用于把“消息”与底层字节读写分开。依赖日志、对象池、集合和任务队列包。

## 使用方法

需要线性缓冲时创建 `ObjectChannel<T>`；需要限制容量并阻止生产者无限写入时使用 `BoundedObjectChannel<T>`。写端调用 `Write`，读端调用 `Read`、`Select` 或批量 `Select`，不再接收数据时调用 `Close`，最终 `Destroy`。

网络方向可把 `ObjectStreamTcpSocket( Socket )` 作为字节层，再组合 `ObjectStreamNetPackage` 处理包边界；需要加密时在 `NetPackage` 层外包 `ObjectStreamAes(inner, maxPackageSize, aes)`。`ObjectStreamAes.CreateAes()` 创建默认 CBC/PKCS7 配置，`Write`/`Read` 使用同一配置的克隆实例，关闭时调用 `CloseIn`、`CloseOut` 或 `Destroy`。

## 设计思路

`IObjectStream<T>` 只规定有界读写和关闭状态，不假定 T 是字节、包还是业务对象。每层只做一件事：Socket 层处理股长读写，包层处理头部长度与完整载荷，AES 层只加密载荷；上层对象通道无需了解网络或加密细节。

通道使用锁保护内部队列，读取操作按“有数据可拿”返回。AES 包装要求两边一致设置包大小、模式、密钥、IV 和填充方式；错误长度或篡改包应视为流错误并关闭连接。
