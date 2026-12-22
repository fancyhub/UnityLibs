# Day Night Weather

## 概述

昼夜与天气的渲染数据框架：按时间关键帧和天气选择场景参数，在两种天气间插值，再叠加场景或角色的高优先级覆盖，最后应用到灯光、RenderSettings 和 Volume。它不包含具体 Shader 或画面效果，效果由目标项目自己的材质、Volume Profile 和渲染设置提供。依赖日志、集合、时钟和时间工具包。

## 使用方法

1. 给场景中的方向光、点光或 RenderSettings 所在对象添加所需的 `RenderDst_*` 组件；它们的 `OnEnable` 会向 `RenderDataMgr.Inst` 注册，`OnDisable` 时注销。
2. 给数据来源对象添加 `RenderSrc_SceneEnv`、`RenderSrc_MainLightRot`、`RenderSrc_VolumeProfile` 等组件，配置一天内不同小时的关键帧。组件启用时把自己的数据写入管理器，禁用时移除。
3. 配置 `RenderTimeWeather` 的天气及过渡：默认时长为 0，可直接用 `SetWeather` 指定两种天气和插值系数。游戏运行时创建 `RenderDataCalc` 并在每帧调用 `Update()`，由它计算结果、判断脏位并调用各目标 `Apply`。编辑器中可用 `TestDayWeather` 手动预览时间和天气。
4. 角色展示或特殊场景用 `RenderSrc_HeroShowEnv`、`RenderSrc_VolumeProfileOverride` 设置覆盖值；覆盖优先级高于昼夜场景数据。

## 设计思路

所有参数先被抽象为按“大类 + 子类型”寻址的 `RenderDataSlot`，值类型槽、对象槽和结构体槽采用统一键。`RenderData_Weather` 对每个键保存按时分排序的关键帧，`RenderDataSrc` 在时间与两种天气之间算出场景层结果；`RenderData_Priority` 再按优先级选出覆盖数据。

计算结果和显示目标分离，所以同一份时间天气数据可以同时驱动主光、环境光、雾、Bloom、Volume Profile 或自定义 MonoBehaviour。`RenderDataSlotGroup` 只保留最终值及脏标记，`RenderDataCalc` 每帧计算并仅在变化时通知目标，避免重复写入。

## 扩展与限制

新参数通过实现 `IRenderDataSlot<T>` 或 `IRDSStruct<T>` 接入，新显示端实现 `IRenderDst.Apply` 并注册到管理器。框架只提供混合和传递数据，不保证某组值在项目使用的渲染管线中可见；具体 Shader、后处理参数和材质映射需要项目自行实现与验收。
