# Str

## 概述

`Str` 以“原字符串、起始位置、长度”描述一个片段，减少解析和切分时创建子字符串造成的 GC。提供比较、查找、裁剪、拆分、下标截取、数值解析以及到 `string` 的显式/隐式转换。无外部依赖。

## 使用方法

```csharp
using System;
using FH;

Str line = "id=100,count=3";
Str left = line.Substr(0, line.IndexOf('='));
int id = line.Substr(3, 3).ParseInt32();
```

`Substr` 返回原字符串的视图，不会复制字符；`Split` 可枚举或写入 `List<Str>`，`Trim` 返回调整后的视图，`IndexOf`/`LastIndexOf` 只扫描当前片段。只有 `ToString()` 或需要 `string` 的参数才会真正分配新字符串。解析方法接受整数、无符号数及浮点类型。

## 设计思路

结构体只保存数据源引用和范围，适合 CSV、协议文本和配置解析中连续切词的场景。比较器和 `GetHashCode` 按片段内容计算，因此不同原字符串中的相同文本可作为字典键。设计约束是片段不延长原字符串生命周期以外的有效性，也不应把大量 `Str` 长期保存到配置热更之后；需要长期保存时先转成 `string`。
