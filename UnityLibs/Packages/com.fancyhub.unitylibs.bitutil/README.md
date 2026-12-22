# Bit Util

## 概述

提供固定 32、64、128 位的位集，以及与枚举结合的位掩码类型。另含 `BitUtil`，用于在字节数组和基础类型之间按指定端序读写，并完成打包、拆包和位操作。依赖 `com.fancyhub.unitylibs.log`。

## 使用方法

需要少量独立标志位时，可直接使用 `Bit32`、`Bit64` 或 `Bit128`：

```csharp
using FH;

Bit32 flags = 0;
flags.SetBit(2, true);
bool enabled = flags.GetBit(2);
```

枚举位数较多时使用 `BitEnum32<T>`、`BitEnum64<T>`、`BitEnum128<T>`，通过 `SetBit`、`GetBit` 和掩码运算维护标志。序列化协议固定了字节序时，使用 `BitUtil.Write(...)` 写入缓冲区，或用对应的读取方法按同一种端序还原；不要混用本机端序和固定端序接口。较短的片内读写可从 `BitUtil` 的 `SetBit`、`MakePair` 和 `SplitPair` 开始。

## 设计思路

位集是值类型，复制时不会分配托管对象，适合状态位、权限位和协议标志。定长结构把容量写进类型，避免容器扩容；枚举版本把“标志值”和“合法位范围”绑定到同一枚举类型。编辑器 Drawer 放在同一包内，仅由 Unity Editor 编译。

`BitUtil` 通过 `EndianBitUtil` 暴露字节序实现，数值读写都走同一组入口，减少平台大小端差异散落在业务代码中的情况。输入缓冲区长度和索引边界由调用方按固定容量保证；需要网络协议兼容时，应固定使用相同的端序与整型宽度。
