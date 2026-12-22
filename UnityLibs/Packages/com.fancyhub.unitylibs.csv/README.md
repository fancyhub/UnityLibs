# CSV

## 概述

提供 CSV 词法分析、逐单元格读取、按表头访问和 CSV 写出。读取结果使用 `FH.Str` 保存原字符串的偏移与长度，避免为每个字段创建新的 `string`。依赖 `com.fancyhub.unitylibs.str`。

## 使用方法

直接按行读取：

```csharp
using System.Collections.Generic;
using FH;

var reader = new CsvReader(csvText);
var row = new List<Str>();
while (reader.ReadRow(row))
{
    // row 中每一项都是指向 csvText 的字符串片段
}
```

`CsvReader` 也接受 `byte[]` 或 `TextAsset`。需要按列名取值时，调用 `CsvTableReader.ReadAll(reader, headerNameRowIndex, dataRowIndex)`，之后通过 `Header.GetIndex(name)` 与 `CsvTableRow` 的字符串索引取得字段。写出时创建 `CsvWriter`，调用 `WriteWord`、`WriteWords`、`NextRow`，完成后调用 `Close` 或 `Dispose`。

## 设计思路

读取路径拆为 `CsvTokenizer` 词法层、`CsvReader` 字段/行层和 `CsvTableReader` 表头层。引号、分隔符和换行由词法层处理，上层无须再次扫描字符。`Str` 只在真正需要时才转成 `string`，适合大量只读配置表。

写出器负责转义引号、逗号和换行，并允许直接写外部 `TextWriter`。读取器并不持有数据的副本，因此传入的 `string` 或 `byte[]` 必须在使用 `Str` 期间保持有效；表对象也不应跨配置热更长期保存旧缓冲区。
