# Table

## 概述

配置表加载与索引层。通过 `ITableReaderCreator` 从 CSV 文本或二进制读取表数据，表类把行数据放入列表和字典，`TableMgr` 统一加载普通表及按语言区分的多语言表。包内包含 `TItemData`、`TLoc`、`TTestComposeKey` 等生成结果和基础读取器，实际项目可替换为自己的表结构。

## 使用方法

实现 `ITableReaderCreator`，或在本地使用 `TableReaderCsvTextCreator(baseDir)`、`TableReaderCsvBinCreator(baseDir)`。启动时初始化并加载：

```csharp
TableMgr.Init(ELogLvl.Info, new TableReaderCsvTextCreator("Table/"));
TableMgr.LoadAll(lang: "zh-cn");
```

生成的表类通过 `LoadFromCsv(reader)` 读取、`BuildMap()` 建立主键或组合键索引；随后按生成属性访问 `List`、字典项。`TableMgr.ReloadAll()` 重载当前全部表，语言变化时再次 `LoadAll(newLang)`。退出时调用 `TableMgr.Destroy()` 释放读取缓存。

## 设计思路

读取器与表结构分离。`ITableDataReader`、`ITableRowReader`、`ITableListReader` 和 `ITableTupleReader` 把单元格、重复字段、列表和组合键的解析解耦，CSV 与二进制共用生成代码。非多语言表只加载一次，多语言表从 `TLoc` 等表按当前语言重载。

`TableMgr` 保留创建读取器的工厂，因而运行时可以用 VFS、Resources 或自定义包替换目录来源；资源服务的 `VfsTableReaderCsvCreator`/`VfsTableReaderBinCreator` 即此用法。表数据默认由代码生成为强类型字段，避免业务层按字符串反复查索引；类型转换在加载时报告错误，运行中按主键访问完成主要工作。
