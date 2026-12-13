# Proposal

## Why

开机后，多个后台应用可能同时让任务栏按钮闪动，有些按钮在闪动结束后还会持续高亮。用户已经知道发生了什么，却需要逐个打开窗口才能恢复任务栏的正常显示。

## What Changes

- 在现有托盘右键菜单的「窗口管理器」旁的一级菜单增加「清除任务栏高亮」。选择一次即可批量清除本次 Windows 窗口提醒。
- 操作后可直接回到原窗口继续输入。后台窗口保持原有的最小化状态、前后顺序和虚拟桌面位置。
- 后续新触发的提醒按 Windows 和应用原有设置显示。

## Capabilities

### New Capabilities

- `taskbar-highlights` 描述托盘命令、批量清除范围及操作后的窗口行为。

### Modified Capabilities

## Impact

涉及托盘菜单、菜单文字本地化、应用窗口枚举和 Windows 闪动接口。交付时需要在 Windows 10 和 Windows 11 上观察任务栏的实际显示效果。
