# FancyHub Protobuf

## 概述

一个轻量 Protobuf 3 线格式运行时，包含 `PBWriter`、`PBReader`、字段特性、两套代码生成方式以及 Roslyn 源生成器。它不依赖 Google.Protobuf 运行时，普通字段、可选默认值、重复字段、Map、嵌套消息和枚举都由生成的强类型代码读写。

## 使用方法

### 手写特性类

引用 `fancyhub.protobuf` 后，为需要生成序列化的类型添加 `[PBMessage]` 与 `[PBField(number)]`。类型及外层类型必须是非泛型 `partial class`，生成成员必须是可读写的字段或属性。

```csharp
using System.Collections.Generic;
using FH;

[PBMessage]
public partial class LoginReq
{
    [PBField(1)] public long AccountId;
    [PBField(2)] public string Token { get; set; } = string.Empty;
    [PBField(3, Type = EPBFieldType.SInt32)] public int ScoreDelta;
    [PBField(4)] public List<int> Items = new List<int>();
    [PBField(5)] public Dictionary<int, string> Labels = new Dictionary<int, string>();
}
```

重复字段使用 `List<T>`，映射使用 `Dictionary<TKey,TValue>`。标量编码通常可由 C# 类型推断；协议要求 `SInt32`、`Fixed64`、`SFixed32` 等 ZigZag 或固定宽度时设置 `PBField.Type`，Map 的键或值使用特殊编码时设置 `KeyType`/`ValueType`。`PBIgnore` 排除单个成员，`[PBMessage(GenerateSerialize = false)]` 或 `GenerateUnserialize = false` 可只生成一侧。

源生成器生成的 partial 类实现 `IPBMessage.Serialize(PBWriter)` 和 `Unserialize(PBReader)`。运行时用 `PBSerializer.Serialize(msg, writer)` 写入流，或用 `PBSerializer.Unserialize<T>(reader)` 读取；错误可从 `reader.HasError()` 判断。

### Proto 文件生成

使用 `Tools/Protobuf/Generate C#` 打开窗口，或从代码调用 `PBProtoGeneratorWindow.Open()`。两种模式为：

- `ForceGenerate`：解析 `.proto`，把数据字段和编解码方法写到同一个 `.pb.cs`，不使用运行时源生成。
- `CompileTime`：只生成带 `[PBMessage]`、`[PBField]` 的数据类，由 Unity 编译时运行的 Roslyn 生成器补上编解码方法。

`PBProtoCodeGenerator` 把文件解析与目标语言后端分开。内置后端是 C#；实现 `IPBProtoCodeGenBackend` 后可通过 `PBProtoCodeGenerator.RegisterBackend(backend)` 扩展其他语言。

## 设计思路

`IPBMessage` 是唯一运行时协议接口，`PBReader/PBWriter` 直接按 wire type 和字段号读写，错误使用返回值与 reader 状态传播，不把消息布局塞进通用反射器。特性模式把“消息字段声明”留在用户代码，而由增量源生成器生成固定代码，便于调试且可被 Unity 的 Roslyn 分析器管线发现。

Proto 模式先由 `PBProtoParser` 形成文件、消息、字段与枚举模型，再交给生成后端。`ForceGenerate` 适合希望仓库中直接存在完整可读代码的项目；`CompileTime` 减少生成文件体积，但依赖分析器 DLL 与 Unity 的源生成支持。`Roslyn~` 目录以 `~` 结尾，Unity 不会把分析器源码当普通脚本导入。

## 重新构建分析器

分析器源码位于 `Roslyn~/FH.Protobuf.SourceGenerator`。在仓库根目录执行：

```powershell
dotnet build Packages\com.fancyhub.unitylibs.protobuf\Roslyn~\FH.Protobuf.SourceGenerator\FH.Protobuf.SourceGenerator.csproj -c Release
```

把生成的 `bin\Release\netstandard2.0` 中 DLL 复制到 `Runtime\RoslynAnalyzers\FH.Protobuf.SourceGenerator.dll`。修改特性或生成逻辑后应同时更新分析器 DLL；只需旧式手写编解码而不使用特性生成时，仍可使用运行时 reader/writer 和 ForceGenerate 产物。
