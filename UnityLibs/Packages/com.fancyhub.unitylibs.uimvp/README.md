# UI MVP

## 概述

面向 UI 页面、View 和场景的轻量框架。它管理页面生命周期、View 根节点、资源 Holder、页面组、层级、标签显隐、场景切换、更新列表和多种滚动布局。业务页面继承 `UIPageBase` 或 `UIPageBase<TView>`，视图继承 `UIBaseView`。

## 使用方法

1. 创建应用级 `UIMgr` 派生类，在 `Init()` 中决定层级、标签规则和页面组等扩展点，并可由 `UISceneBase` 派生场景管理界面栈。
2. 页面继承 `UIPageBase<TView>` 或 `UIPageBase`，实现 `OnUI1PrepareRes`、`OnUI2Open`、`OnUI3Show`、`OnUI4Hide`、`OnUI5Close`，分别处理资源准备、首次打开、显示、隐藏和关闭。
3. 用 `UIMgr.OpenUI<T>(...)` 或场景内的 `OpenUI<T>()` 创建页面，传入 `EUIPageGroupChannel`、是否复用唯一页面、是否加入当前场景、`EUIViewLayer`、父节点、标签规则及 `IResHolder`。页面显示后由页面组、标签和场景状态共同计算最终可见性。
4. 业务 View 继承 `UIBaseView`，实现表单资源创建与销毁；可由 UI View Generator 生成 partial 字段初始化代码。复杂列表使用 `FUIScroll.Create(scrollRect, resHolder)`，配置 `IScrollLayout`（纵向、横向、换行、紧凑或循环）和 `ScrollListItem<TView,TData>`。
5. 场景切换用 `UIMgr.ChangeScene<T>()`；需要逐帧逻辑的对象加入 `UIUpdateList`，避免每个页面各建一个 Update 组件。

## 设计思路

页面是 Presenter，View 是 Unity 对象与控件访问层，资源由 `IResHolder` 统一持有。`PageOpenInfo` 把页面归属组合成数据，而不是要求页面预先知道所有管理器；`UIPageBase` 在生命周期各阶段组合页面组可见、标签掩码、父页面可见及自身状态，再决定是否显示节点。

页面组策略分为 Free、Stack、Queue，用于多个同类页面共享一个逻辑槽位；层级管理器生成 Normal、Dialog、Top 等根节点，页面通过 `SetOrder` 调整同级顺序。滚动系统把布局、移动、裁剪和事件绑定分开，`FUIScroll` 负责条目到视口的布局计算，`ScrollListItem<TView,TData>` 负责视图创建、数据绑定和回收，减少大量条目下的实例切换成本。

## 模块与约束

`Runtime/1.core` 定义元素接口和组合信息，`2.*` 管理页面组、标签、层级和更新列表，`3.*` 实现页面与 View 生命周期，`4.scene` 管理场景切换，`5.scroller` 是滚动列表子系统。框架不包含具体游戏的加载器；View 创建与资源路径由项目代码提供，通常与 Resource Manager、UI View Generator 搭配。页面关闭应先停止订阅、释放 Holder，再依赖对象池复用。
