# Design

## Context

AppForm 的多个托盘图标共享右键菜单，Localizer 已有「所有窗口」的中英文文案。WindowEnumerator 可枚举顶层窗口；窗口总览还会逐个读取进程信息、标题和图标。清除提醒所需的数据只有窗口句柄。

## Goals / Non-Goals

一次菜单操作处理当前交互会话各虚拟桌面的应用窗口。范围限于 Windows 的窗口注意提醒；应用自行绘制的未读角标、任务进度和通知中心消息由应用管理。

## Decisions

1. **入口**　在共享菜单的「所有窗口」旁新增 Clear Taskbar Highlights，通过现有 Localizer 显示「清除任务栏高亮」。菜单事件调用一次清除操作，结束后让菜单按原有方式关闭。
2. **目标窗口**　在 WindowEnumerator 中复用 EnumWindows 与已有的应用窗口筛选逻辑，保留最小化和其他虚拟桌面的合格窗口。实现时核对具有独立任务栏按钮的 owned app window，并保留窗口总览原有筛选语义。逐个处理句柄即可，避免为每个窗口读取图标和进程路径。
3. **清除方式**　对候选句柄调用 FlashWindowEx 并使用 FLASHW_STOP。按当前进程指针宽度初始化 FLASHWINFO 和 cbSize。直接发送一次停止请求可覆盖启动前已经出现的提醒；持续监听闪动事件会漏掉这批窗口。整个过程只操作提醒状态，逐窗激活或还原会打断输入。
4. **结果判断**　FlashWindowEx 的返回值描述调用前窗口标题栏的活动状态，无法用来统计成功数。命令安静结束。窗口在枚举后退出或无法处理时继续处理下一个。

## Risks / Trade-offs

- **闪完后持续高亮** → 首先用另一个进程生成有限次数的原生闪动，等按钮停在高亮状态再发送停止请求。在 Windows 10、11 上观察按钮和键盘焦点。若仍高亮，记录系统版本与复现方式，调整方案后重新验证，再交付该场景。
- **合并按钮** → 同一应用的两个窗口分别触发提醒，确认全部处理后，合并按钮也恢复正常。普通按钮同步作为对照。
- **提醒再次出现** → 验证时先让目标应用只发出一次提醒，再单独触发新的提醒，以区分本次清除效果与应用重新请求提醒。

[FlashWindowEx](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-flashwindowex) · [FLASHWINFO](https://learn.microsoft.com/windows/win32/api/winuser/ns-winuser-flashwinfo)
