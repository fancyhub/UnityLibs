# WebView

## 概述

在 Unity 界面中嵌入原生 WebView，统一 Android、iOS、Windows WebView2 和编辑器 Windows 的创建、显示、布局、导航及 JavaScript 双向通信。页面显示在原生视图层，Unity 负责提供归一化矩形和接收事件。

## 使用方法

快速嵌入：在具有 `RectTransform` 的 UI 节点上添加 `UIWebView` 并填写 `Url`。节点启用时创建 WebView，尺寸变化时调整位置；禁用时隐藏，调用 `Close()` 销毁原生视图。直接控制可使用：

```csharp
using FH;

var view = WebViewMgr.Create("https://example.com", new Rect(0.1f, 0.1f, 0.8f, 0.8f));
view.Navigate("https://example.com/next");
view.RunJavaScript("document.title");
view.SetVisible(true);
```

通过 `SetListener(IWebViewListener)` 接收加载、关闭和 JS 消息，通过 `WebViewMgr.RegGlobalJsMessageHandler(key, handler)` 注册按键处理。`ReturnToJs(promissId, data, success)` 回应 JS Promise；`Reload`、`GoBackward`、`GoForward`、`IsLoading`、`GetURL`、`GetTitle`、`Close` 为常用控制。内置按键包括 `Echo`、`GetVersion` 和 `GetNetworkType`，其余按项目协议注册。

## 设计思路

公共层管理 WebView ID、托管包装和 JS 消息路由，平台实现只负责原生视图的创建、布局和命令。原生事件转成统一事件类型与消息对象，因此业务无需直接接触 Android `WebView`、iOS `WKWebView` 或 Windows WebView2。坐标统一使用左上原点的 `[0,1]` 归一化矩形。

Android 原生库、iOS Objective-C++ 桥接和 Windows x64 WebView2 插件均随包提供；`CPP~` 保存 Windows 插件工程，`WebViewTestJsRoot~` 提供测试页面。发布时须检查目标架构、WebView2 Runtime 和平台插件导入设置。原生 WebView 可能覆盖 Unity 的 UGUI 元素，无法像普通 UI 一样被 Canvas 遮罩或排序；页面安全、域名白名单和敏感数据传递应由业务策略控制。
