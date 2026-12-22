# UGUI Res Util

## 概述

在 UGUI 与资源管理器之间提供图片赋值、资源映射表和富文本辅助。`Image`/`RawImage` 可按逻辑名称同步或异步加载 Sprite/Texture 并跟随组件销毁释放引用；`UIResMapConfig` 将短名称映射到资源目录；`UIRichText` 在文本中嵌入图片并支持打字机进度。

## 使用方法

准备 `UIResMapConfig`（默认路径 `Assets/Res/UI/Config/UIResMapConfig.asset`），填入 Sprite、Texture、Prefab 的目录映射，编辑器可扫描资源并生成字典；发布前构建回调也会重建字典。运行时调用：

```csharp
using FH.UI;
using UnityEngine.UI;

Image image = GetComponent<Image>();
image.ExtAsyncSetSprite("Icon_Hero");
rawImage.ExtSyncSetTexture("Bg_Loading");
holder.ExtPreloadSprite("Icon_Skill");
```

同步和异步的 `Ext*SetSprite/Texture` 会自动挂接加载辅助组件，路径不存在时记录错误；`ExtSetOverrideTexture` 可临时覆盖原始图片纹理。`UIRichText` 继承 `Text`，设置 `TypeWriterProgress` 可逐字显示，并使用资源映射中的图片名生成内嵌图元。

## 设计思路

逻辑名到物理路径的映射保存在 ScriptableObject，让 Prefab 不必保存资源路径或重复硬编码目录。赋值组件持有正式的 `ResRef`，切换资源与销毁时释放旧引用，避免只替换 UI 属性却让资源管理器仍认为引用存在。

`ImageSetter` 与 `RawImageSetter` 分别针对 Sprite 和 Texture 类型，不混合图集和普通纹理。富文本继承 UGUI Text 并重写网格生成，内嵌图片的矩形和可见性在文本几何更新时计算。当前 asmdef 引用了资源管理相关程序集，接入整个包时需同时启用 Resource Manager 等依赖；单独使用映射表或富文本也应保证这些程序集可解析。
