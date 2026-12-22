# Device

## 概述

汇总 Android、iOS 和 Windows 的设备信息与平台能力，并提供 Android 权限请求和构建后工程修改工具。Runtime 部分通过 Android Java 桥接读取系统属性、存储、内存、屏幕和安装包信息；iOS 包含原生 P/Invoke 入口与免加密设备标识；Editor 部分可修改 Gradle、Info.plist、Xcode 工程和本地 Pods。

## 使用方法

按平台调用静态类：`DeviceInfoAndroid` 查询 Android SDK/机型/存储/APK 签名等，`DeviceInfoIOS` 查询系统版本、Bundle、供应商与广告标识、磁盘空间和发行类型，`DeviceInfoWindows` 提供 Windows 物理内存。Android 权限使用 `PermissionUtilAndroid.HasPermission` 与 `RequestPermission`，通用入口 `PermissionUtil.RequestWriteStorage(callback)` 会分派到当前平台。

`PermissionUtilAndroid` 的工程实现基于 Android 运行时权限流程；Java 兼容类位于 `Runtime/Platforms/Android`。iOS 的 Xcode/Info.plist/Pods 修改和 Android 的 Gradle 修改在 `Editor` 中通过构建回调或相关资产管理器接入。编辑器中的 `DeviceInfoPanel` 与测试脚本用于查看结果。

## 设计思路

平台 API 被保存在独立静态类中，业务侧按 `Application.platform` 或条件编译选择。Android 通过 `AndroidJavaObject` 访问 Java 层，权限代码从 XXPermissions 思路改写以适配直接导入源码；iOS 仅通过 `DllImport("__Internal")` 暴露原生函数，缺少对应原生实现时对应属性不可用。

构建修改器负责把项目级声明写入生成的 Gradle、Plist 或 Xcode 工程，不改变原始模板。IDFA、广告标识、权限和系统属性都是平台敏感能力，接入时应按目标商店政策配置。原生库、插件和 Xcode capability 的安装由宿主工程负责，本包不替代发布签名与权限审查。
