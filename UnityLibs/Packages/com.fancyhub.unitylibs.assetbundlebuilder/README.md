# Asset Bundle Builder

## 概述

仅编辑器使用的 AssetBundle 构建管线。它从配置收集资源，分析依赖，按命名规则划分 Bundle，再按策略拆分过大包或规则不合理的包，最终调用 Unity 构建接口并执行后处理。依赖 `com.fancyhub.unitylibs.unityutil`。

## 使用方法

默认配置路径为 `Assets/fancyhub/AssetBundleBuilderConfig.asset`，可通过 `AssetBundleBuilderConfig.GetDefault()` 取得。在 Inspector 中配置资源输入、分组规则、各平台输出目录、拆分策略和构建器后，可使用菜单 `Tools/FancyHub/Res/AssetBundle/Build`；批处理可调用 `BuilderMain.Build()` 或传入显式 `config`、`BuildTarget` 和 `EBuildPipeline` 的 `BuilderMain.Build(...)`。`Tools/FancyHub/Res/AssetBundle/Asset Graph Viewer` 可查看收集后的资源关系。

配置中的 `BundleBuilder.BuildType` 支持 `Legacy`、SBP Simple 和 SBP Custom 三种构建后端。`EBuildPipeline.Simulate` 用于只跑分析而不执行实际构建；接入测试可在 `BuildContextUserData` 和 `IBuildStepCallback` 观察每一步。

## 设计思路

管线把可替换阶段拆成 `IPreBuild`、`IAssetCollector`、`IAssetDependency`、`IBundleRuler`、`ITagRuler`、`IBundleBuilder` 和 `IPostBuild`。资源先形成带地址的图，再依据依赖规则分配 Bundle；Tag 与 Export 配置影响命名，拆分器负责控制单包大小和纯资源包。每一步都留在 `ABBuildContext` 中，方便日志、资源图查看和模拟构建复用。

最终包不应存在循环 Bundle 依赖。`EBundleGroupPolicy.Strict` 在规则要求与依赖图冲突时报告错误；`IgnoreCycleGroupRequest` 放弃冲突的显式分组；`AutoBreakGroup` 仅为继续生成而断开资源分组，仍可能得到循环包，适合诊断，不建议直接作为发布配置。

## 注意事项

本包只负责生成文件、清单和可选后处理。下载与运行时索引由文件管理、Bundle 管理或资源服务模块负责。资源图和依赖缓存依赖 Unity 编辑器导入结果，切换平台后应重新构建。
