# Fixed Math

## 概述

提供以 `1/1000` 为最小单位的定点实现，包括 `Fixed32`、二维至四维向量、四元数和常用数学函数，并支持与 Unity `Vector2/3/4`、`Quaternion` 显式转换。没有外部包依赖。

## 使用方法

```csharp
using FH;
using UnityEngine;

Fixed32 speed = Fixed32.FromFloat(3.5f);
FixedVector3 position = new Vector3(1f, 0f, -2f).ToFixed();
position += FixedVector3.Right * speed;
Vector3 renderPosition = position.ToVector3();
```

`Fixed32.FromFloat` 把浮点值换算成千分位整数，`ToFloat` 转回浮点；`Raw` 保存原始整数。向量提供 `Dot`、`Cross`、`Normalize`、`Lerp`、`Magnitude`，四元数提供轴角构造、欧拉角、插值和向量旋转。三角函数和开方从 `FixedMath` 调用。

## 设计思路

`Fixed32` 内部只含一个 `int`，乘除法在中间结果上放大以保留精度。该实现使用千分位而非 Q16.16，目标是可预测的轻量逻辑计算和协议兼容，不用于高精度物理仿真。Unity 互转方法放在 `FixedMathUnity` 扩展中，把引擎类型隔离在明确的转换边界，逻辑层可保持对 Unity 数学类型的零依赖。

整数和浮点转换约定必须固定，才能保证不同设备的确定性结果；不要在运行中修改缩放常量或混用 `Raw` 与浮点误差比较。
