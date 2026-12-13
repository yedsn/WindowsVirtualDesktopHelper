# Design

## Context

AppForm 的多个托盘图标共享右键菜单，Localizer 已有「所有窗口」的中英文文案。WindowEnumerator 可枚举顶层窗口；窗口总览还会逐个读取进程信息、标题和图标。清除提醒所需的数据只有窗口句柄。

## Goals / Non-Goals

一次菜单操作按 Windows 任务栏的桌面显示范围处理应用窗口。范围限于 Windows 的窗口注意提醒；应用自行绘制的未读角标、任务进度和通知中心消息由应用管理。

## Decisions

1. **入口**　在托盘一级菜单的「窗口管理器」下方新增 Clear Taskbar Highlights，通过现有 Localizer 显示「清除任务栏高亮」。菜单关闭后执行清除。如果焦点停在程序自己的隐藏托盘窗口，利用现有的桌面焦点记录，将输入交还给该桌面上仍然可见、已展开的原窗口。
2. **目标窗口**　沿用应用窗口筛选，包含最小化窗口。任务栏设为仅当前桌面时，同时处理 Windows 为虚拟桌面隐藏的窗口，以撤回其跨桌面提醒。DWM 查询失败或窗口仅因应用自身原因隐藏时跳过。
3. **清除方式**　发送 FLASHW_STOP，再调用 ITaskbarList.ActivateTab 通知任务栏已处理提醒。该调用只更新任务栏表示。结束时将任务栏的活动标记交还给实际前台窗口。任务栏接口暂时不可用时，沿用可见按钮的闪动重置方式，对远端窗口只发送停止请求。
4. **结果判断**　FlashWindowEx 的返回值描述调用前窗口标题栏的活动状态，无法用来统计成功数。命令安静结束。窗口在枚举后退出或无法处理时继续处理下一个。

## Risks / Trade-offs

- **闪完后持续高亮** → 首先用另一个进程生成有限次数的原生闪动，等按钮停在高亮状态再发送停止请求。在 Windows 10、11 上观察按钮和键盘焦点。若仍高亮，记录系统版本与复现方式，调整方案后重新验证，再交付该场景。
- **合并按钮** → 同一应用的两个窗口分别触发提醒，确认全部处理后，合并按钮也恢复正常。普通按钮同步作为对照。
- **提醒再次出现** → 验证时先让目标应用只发出一次提醒，再单独触发新的提醒，以区分本次清除效果与应用重新请求提醒。

[FlashWindowEx](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-flashwindowex) · [FLASHWINFO](https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-flashwinfo)
