# Localization

## 概述

为 UGUI 提供语言设置、运行时翻译查表和本地化组件。支持字符串键或整数键、回退语言、带参数的文本、按语言切换字体样式，以及 Text、Image、RawImage 三类组件。无运行时包依赖。

## 使用方法

1. 创建或指定 `LangSettingAsset`（默认路径 `Assets/Res/UI/Config/LangSetting.asset`），配置语言列表、回退语言和键模式。编辑器浏览器可查看翻译键与各语言文本。
2. 启动时调用 `LocMgr.Init(logLevel, asset)`，然后把表或其他数据源提供的 `(LocKey, translation)` 列表赋给 `LocMgr.FuncLoader`。赋值会立即加载当前语言。
3. 切换语言时调用 `LocMgr.ChangeLang(lang)`，再调用 `LocMgr.NotiLangChanged(rootCanvas)` 刷新该 Canvas 下已启用的组件；只监听语言事件而不使用组件的系统可订阅 `LocMgr.EventLangChanged`。
4. 给 UGUI `Text` 添加 `LocTextComp`，给 `Image`/`RawImage` 添加 `LocImageComp`/`LocRawImageComp`。组件可选择字符串键或整数键，`LocTextComp` 可配置格式参数和 `LocTextStyleAsset`。

运行时查询用 `LocMgr.Get(key)` 或 `TryGet`；编辑器检查用 `EdContainsKey`、`EdTryGetTrans`。`LocTextStyleAsset` 按语言保存字体、字号、字形和行距。

## 设计思路

`LocMgr` 只保存当前语言到翻译文本的映射，不规定配置表来源；`TranslationLoader` 负责在语言变化时重新提供数据。`LocComp` 将“组件如何显示”与“翻译从哪里取得”分离，组件由 Canvas 广播刷新，不要求每个对象注册全局事件。

字符串键便于配置表直接引用，整数键通过 `LocKeyInt` 减少存储和字典开销；项目可只固定一种模式。语言切换保留回退语言，缺失项留在原值并记录日志。编辑器路径直接读取翻译数据，因此修改后调用 `LocMgr.EdReloadAll()` 和组件编辑器刷新即可预览，不依赖进入 Play 模式。
