# UGUI Util

## 概述

常用 UGUI 行为和安全区组件：按钮点击包装与防连点、状态显示分组、全屏背景、点击穿透背景、RawImage UV 缩放、屏幕归一化矩形计算、Canvas 分辨率换算、刘海安全区根节点，以及空 raycast 图形。包仅依赖 Unity UGUI。

## 使用方法

- `button.ExtSetClickCallBack(action)` 或 `ButtonExt.SetClickCallBack(selectable, action, cdTime)` 自动挂接点击组件，并可按时间阻止重复点击；事件回调统一在主线程执行。
- 给界面根节点添加 `UISafeAreaRoot`，选择边或整体适配方式，再配合 `UISafeAreaPanel` 作为安全区内的内容容器；横竖屏和分辨率变化时更新边距。
- `UIStateGroup` 用命名状态切换多组 GameObject，`UIBtnStateGroup` 用 Selected、PressedKey、PressedTouch、Disabled 等位标志维护按钮视觉；`UIStateGroup.SetState(name)` 可直接切换页面状态。
- `RectTransformExt.ExtToScreenNormalize`、`RefreshPopoverPosition` 负责屏幕矩形和弹窗定位；`UIResolutionCalculator` 提供 Expand、Shrink、MatchWidthOrHeight 的缩放与结果分辨率；`UIBgFullScreen` 按比例铺满背景。
- 需要接收点击但无图片的透明区域用 `Empty4Raycast`；`UIClickableBG` 可实现点击背景关闭并按 `ContentForPassThrough` 允许内部内容继续响应。

## 设计思路

工具以扩展方法和小型 `MonoBehaviour`/`UIBehaviour` 提供，不替代 CanvasScaler、LayoutGroup 或 Selectable 的原有状态机。屏幕坐标统一先转换为 `[0,1]` 的归一化矩形，并显式区分左上与左下原点，减少 Android Vulkan 翻转、不同摄像头和渲染管线带来的分支。安全区把系统 `Screen.safeArea` 转成 Canvas 边距后应用。

背景穿透通过自定义 `ICanvasRaycastFilter`/`PointerEvent` 判定，避免用透明 Image 增加额外顶点。防连点属于输入节流，不阻止业务逻辑执行失败；重要购买操作仍应由服务器做幂等保护。
