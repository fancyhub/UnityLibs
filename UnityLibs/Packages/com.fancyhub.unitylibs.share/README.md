# Share

## 概述

Unity 截图、系统分享和保存图片到相册的跨平台入口。编辑器与未知平台使用空实现；Android 通过 Java 桥接和 `share.androidlib` 调用系统能力，iOS 通过 `Runtime/Plugins/iOS/share.mm` 暴露原生函数。无包依赖。

## 使用方法

`ShareUtil.Capture(callback, targetArea, nodesToHide)` 在全局协程中抓取屏幕或指定 `RectTransform` 区域，可临时隐藏节点，完成后回调 `Texture2D`。拿到图片文件后：

```csharp
using FH;

ShareUtil.ShareText("标题", "正文", EShareTarget.None);
ShareUtil.ShareImageWithText("标题", "正文", imagePath);
ShareUtil.ShareImage(imagePath);
var result = ShareUtil.CopyLocalImage2Gallery(imagePath, "my_image");
```

`EShareTarget.None` 使用系统分享面板；其他枚举表示目标应用提示。`StartScreenshotListen`/`StopScreenshotListen` 用于系统截图事件监听。保存相册返回 `EShareCopyImageResult`，权限不足时为 `NoPermission`。截图回调中的 `Texture2D` 由调用方决定保存或释放。

## 设计思路

`ShareUtil` 只暴露稳定门面，`IPlatformShareUtil` 按编译平台选择 Android、iOS 或 Empty 实现。截图逻辑放在公共层，使用规范化屏幕区域和平台 Y 轴差异；系统相册、分享 Intent、iOS Activity 和原生监听由平台插件处理。Android Java 类随 `.androidlib` 打包，iOS `.mm` 作为原生插件导入。

空实现会静默跳过能力，因此编辑器内可以执行 UI 流程但无法验证真实分享。发布前必须在目标 Android/iOS 设备检查文件权限、FileProvider、目标 URL Scheme 和相册授权；分享目标枚举是应用筛选或分享意图的业务约定，实际是否出现在系统面板由设备安装情况决定。
