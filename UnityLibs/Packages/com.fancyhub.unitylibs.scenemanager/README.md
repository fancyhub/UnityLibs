# Scene Manager

## 概述

以可替换的 `ISceneMgr.IExternalLoader` 加载 Unity 场景，维护 `SceneRef`、加载队列、场景根节点以及加载中的状态。单独使用时不依赖 AssetBundle 或资源管理器；资源服务会把它与 Bundle 连接。依赖日志、内存池、集合和 Unity 工具包。

## 使用方法

实现 `IExternalLoader.CreateSceneRef(path)`，返回能把路径包装成 Unity `AsyncOperation` 的 `IExternalRef`。初始化后通过静态门面加载：

```csharp
SceneMgr.InitMgr(config, externalLoader);
SceneRef scene = SceneMgr.LoadScene("Battle/Main", LoadSceneMode.Additive);

// 每帧驱动队列
SceneMgr.Update();
```

可通过 `scene.IsDone` 和 `scene.Progress` 查询加载，成功后取得 `UnityScene`、`SceneRoot` 或 `ScenePos`；`SceneVisible` 控制场景根节点可见性，`Unload()` 卸载仍持有的场景。`GetAllScenes` 列出当前场景，退出时使用管理器提供的清理流程并卸载。

## 设计思路

加载器只创建 `IExternalRef`，场景管理器负责排队、切离线、激活场景、建立根节点和卸载顺序。`SceneRef` 是带版本的轻量结构，复制后仍指向同一场景项，避免业务直接持有 Unity `Scene` 数值在卸载后误用。Additive 场景的根节点用于整体移动、隐藏和销毁，场景切换时不必遍历业务对象。

加载队列串行处理，一个操作进行中不会阻塞主线程。外部加载器可把同一路径映射到 AssetDatabase、Bundle 或自定义场景包；若项目同时管理资源引用，应在 `IExternalRef` 和 `SceneRef` 生命周期中保持 Bundle 依赖，资源服务包内给出了示例。
