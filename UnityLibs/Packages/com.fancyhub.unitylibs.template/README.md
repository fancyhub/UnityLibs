# Package Template

## 概述

这是 FancyHub UPM 包的空白模板目录，当前仅包含 `package.json`、许可证和由 Unity 扫描生成的空 `Runtime`、`Editor` 目录，没有可运行代码。

## 使用方法

复制此目录创建新包时，应修改包名、显示名、版本、描述和依赖，补充 `Runtime`、`Editor`、`Tests` 下的 `asmdef`，再编写该包自己的 README。新包不能直接保持 `com.fancyhub.unitylibs.template` 标识，否则会与原模板冲突。

## 设计思路

模板保留 Unity 包的基本目录形态，让 Runtime 与 Editor 从开始就分开，避免编辑器 API 进入 Player。它不包含管理器的组合根或具体实现，新增能力应按单一职责放入相应程序集，并通过 `package.json` 显式声明依赖。

完成正式包时应说明概述、使用方法、设计思路、模块结构、兼容平台和验证方式，并在仓库根 README 的索引中加入链接。
