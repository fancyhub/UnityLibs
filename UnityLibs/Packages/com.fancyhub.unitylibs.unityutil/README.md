# Unity Util

## 概述

跨多个包复用的 Unity 工具集合。Runtime 包含对象销毁与层级路径、全局协程、资源路径和 AssetPath、CRC32/MD5、整数范围、输入快捷键、Unity 对象字典、主线程调度及平台目录名；Editor 提供 OBJ/碰撞数据导出、树形表视图、内部 ScriptableObject 绘制和 AssetPath Drawer。依赖日志包。

## 使用方法

常用调用直接走静态类或扩展方法：

```csharp
using FH;

GlobalCoroutine.StartCoroutine(MyRoutine());
uint crc = Crc32Helper.ComputeFile(fullPath);
string md5 = MD5Helper.ComputeString(text);
string path = child.ExtGetHierarchyPath(root.transform);
```

- `GlobalCoroutine` 创建隐藏的全局宿主，支持运行时和编辑器协程；`UnityThread.RunInUpdate` 把回调延迟到主线程下一帧。
- `GoUtil` 提供安全销毁、`ExtSetGameObjectActive`、启用状态判断和层级路径；`FileUtil` 创建父目录并把 Assets 路径转为 Resources 相对路径。
- `Range32/64` 与浮点范围处理包含、百分比和夹取；`AssetPath<T>` 适合在配置中保存资源路径并按类型解析；`UnityObjDict<TKey,TValue>` 以 Unity 对象真值作为键。
- `ShortcutHelper` 同时支持旧 Input Manager 和 Input System 的定义；可按项目输入方案选择检测器。
- Editor 中 `ObjFileWriter` 把网格、BoxCollider、MeshCollider、NavMesh 导出为 OBJ；`EdTableView<T>` 提供 TreeView 基类；`InnerSODrawer`/`InnerSOListDrawer` 在 Inspector 中直接显示内部对象。

## 设计思路

这里只放没有更强领域归属且被多个包共同依赖的通用能力，避免各包各自实现路径、哈希或协程宿主。运行时工具不自动初始化业务资源；全局协程宿主按需创建且隐藏，不进入场景序列化。快捷键代码用预处理器隔离旧输入系统和 Input System，避免项目未安装后者时编译失败。

Editor 与 Runtime 分为两个程序集，OBJ 导出和 TreeView 不进入 Player。哈希计算适合完整性校验和缓存键，不用于密码学安全；`AssetPath<T>` 保存路径字符串，跨 Resources、AssetBundle 和编辑器模式的解析由资源层决定。
