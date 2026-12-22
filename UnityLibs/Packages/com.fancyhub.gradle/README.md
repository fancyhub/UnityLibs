# Gradle

## 概述

仅编辑器的 Android Gradle 工程后处理。当 Unity 选择“导出 Android Gradle 工程”时，把包内 `Editor/Res` 下的 Gradle Wrapper 与调试/发布 APK 批处理脚本复制到导出目录；直接构建 APK 时不执行复制。没有包依赖。

## 使用方法

在 Unity Build Settings 中启用 `Export Project` 并构建 Android，`GradleCopier.OnPostProcessBuild` 会以优先级 1001 自动运行。复制内容保留相对目录，不复制 `.meta`，同名文件会被覆盖。可在导出工程的根目录找到 `gradlew`、`gradlew.bat`、`gradle/wrapper` 和 `build_apk_*.bat`。

这些脚本调用 Unity 导出的 Gradle 工程，使用前应确认 Android SDK、JDK、签名和脚本内的路径符合本机环境；iOS 分支目前为空。

## 设计思路

把 Gradle Wrapper 作为包内资源随编辑器工具发布，避免每台机器另外安装相同版本的 Gradle。构建回调只处理“已导出工程”这一明确场景，所以不会修改 Unity 直接生成的 APK。文件复制逻辑只依赖标准 .NET I/O。

脚本属于项目模板，不是跨环境安装器。JDK、SDK、签名和发布参数应由机器环境或项目的 Gradle 配置提供；更新 Wrapper 时应同时更新 `gradle-wrapper.properties`、JAR 和脚本文档。
