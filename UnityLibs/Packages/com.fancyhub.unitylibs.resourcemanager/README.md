# Resource Manager

## 概述

统一管理普通资源、GameObject 实例、游戏对象池与预实例化。它通过外部加载器取得 Unity 资源或 Bundle，自身不决定资源来自 Resources、AssetDatabase 还是 AssetBundle。依赖日志、内存池、集合、消息队列和 Unity 工具包。

## 使用方法

实现 `IResMgr.IExternalLoader`，分别提供同步/异步 `IExternalAssetRef`、Atlas 路径解析和 `GetAssetStatus`。启动时调用 `ResMgr.InitMgr(config, loader)`，每帧执行 `ResMgr.Update()`，退出时 `Destroy()`。

```csharp
ResRef sprite = ResMgr.Load("UI/Icon/hero", EAssetPathType.Default);
// 使用结束后归还引用
sprite.Destroy();
```

普通资源使用 `Load` 或 `AsyncLoad`；GameObject 使用 `Create`/`AsyncCreate` 返回 `ResRef`，可传业务 `user` 并在回收时由实现 `IDynamicComponent` 的组件收到 `OnDynamicRelease`。`ReqPreInst` 预先创建并保留指定份数，`CreateHolder` 创建 `IResHolder` 集中持有页面或角色所需资源，最后一次性销毁 Holder。`Snapshot` 用于查看资源和实例状态。

## 设计思路

加载器负责“如何得到 Unity 对象”，管理器负责去重、引用、优先级队列、回收和实例池。异步工作分为资源加载、对象创建和 Atlas 任务，通过优先级和每帧处理上限控制主线程峰值。`ResRef` 记录使用者与版本，释放一份引用时不直接销毁仍被其他对象共享的资源。

一个界面或角色使用独立 `ResHolder`，可以把逻辑归属集中到页面生命周期，减少散落的 `Destroy`。共享对象池中的 GameObject 在被复用时重置，释放时调用 `IDynamicComponent.OnDynamicRelease`；不要绕过 Holder 修改管理器拥有的活跃实例集合。

## 约束

一个 Texture 内含多个 Sprite 时，外部加载器应显式封装子资源，默认按路径只取得一个资源。Atlas 的异步创建与释放时机需由项目保证，GameObject 预实例化数量也应按实际内存预算设置。包本身不负责下载和版本更新。
