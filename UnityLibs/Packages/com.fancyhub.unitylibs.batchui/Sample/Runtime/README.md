# HUD 示例

`Res/Prefab/HUDHeaderMonster.prefab` 和 `HUDHeaderPlayer.prefab` 是头顶血条的静态美术结构。它们使用 `BatchImage`，自身不带 Canvas；放到有 `BatchCanvas` 的 HUD 层级下查看。图片位于 `Res/Sprites/HUD/Header`，已纳入示例的 HUD SpriteAtlas。图片按示例用途命名：`hud_progress1_*` 是普通怪物，`hud_progress2_*` 是 Boss，`hud_player_*` 是玩家，`hud_status_*` 是状态图标；`bg`、`fg` 分别表示背景和前景。

结构参考项目中的 `Assets/AssetBox/ResFolder/UI/Prefab/Battle/UIBattleDynamicPanel.prefab`，显示分支参考 `Packages/com.husunren.hsr_ugui@1.0.0/Runtime/Core/HsrBattleText_Job.cs`：

- 怪物 Prefab 只保留普通怪物 `Style0Normal` 与 Boss `Style3Boss` 两套进度条。默认显示普通怪物；Boss 组关闭。原项目的 `key_targettype` 2、3 分支未放入示例。锁定框按锁定状态开启；Boss 的 `AlternateHealthFrame` 和 `AlternateLockFrame` 对应韧性小于 -1 时切换的外框。
- 玩家 Prefab 默认显示队友 `Teammate`。`EnemyPlayer` 是敌方玩家分支，含普通与竞技场锁定框。队友和敌人的血条图可以共用 Sprite，但运行时颜色、护盾和限制血量的处理不同。`HealthLimitLost` 使用右侧 Sprite，仅对应血量上限损失段。
- `Buffs` 默认关闭。原 Job 最多在血条右侧排列 4 个增益图标；示例只保留 2 个槽位和 2 张图标。每个槽位依次绘制底、图标、圆形进度、遮罩和层数底图；可在运行时替换 Sprite。

`HealthFill`、`ResilienceFill`、`EquipmentShieldFill` 使用 `BatchImage` 的水平填充，Prefab 中的填充值仅供静态预览。原 Job 还按血量生成多段渐变颜色、受伤延迟尾条和特殊状态；这部分动态绘制逻辑没有搬进 Prefab。需要逐像素复现时，可以基于 `BatchGraphic` 与 `QuadPoint` 实现专门的血条组件，再由业务逻辑输入状态。

进度条图片已裁去大块透明画布，并保留 1 像素透明边。对应 `RectTransform` 的尺寸和位置已同步调整，使完整图片仍在原位置叠合；前景图的 `fillAmount` 现在按可见进度条的宽度计算。

## 攻击按钮

`Res/Prefab/HudSkillButton.prefab` 对应原项目 `UIBattleMoveJoystick.prefab` 中的 Skill1 普攻按钮。原项目用 128×128 的区域检测按下，背景和技能图标分别绘制；按住时换成按下状态图标。非 Type2 操作模式下，长按或拖动超过配置阈值会显示 186×186 的方向区，并在其中移动 46×46 的摇杆。`IsSkillBtnDisable` 显示禁用遮罩，`IsBan` 显示禁止使用图标；技能图标由运行时配置提供。

示例保留 128×128 的输入区和上述可见层，图标用固定的拳头图片预览。根节点的透明 UGUI Image 负责接收 EventSystem 射线，其他图层是 `BatchImage`；Prefab 自身不带 Canvas。`HudSkillButton` 组件通过 `Pressed`、`Released`（含是否在区域内释放及方向）和 `AimChanged` 暴露输入，提供 `SetIcon`、`SetDisabled`、`SetBanned` 更新显示。长按和移动阈值可在组件上调整；实际技能施放、取消与禁用提示由接入方处理。使用指针输入时，父 Canvas 需要 GraphicRaycaster，场景需要 EventSystem。
