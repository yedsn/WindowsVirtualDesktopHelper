# Taskbar highlights

## Purpose

用户可以通过托盘菜单一次清除多个应用窗口在 Windows 任务栏上产生的注意提醒，继续在当前桌面工作，并在应用发生新活动时照常看到后续提醒。

## ADDED Requirements

### Requirement: 一次清除本次任务栏提醒

The shared tray menu SHALL provide a single action that clears native Windows taskbar attention highlights for application windows within the virtual desktop scope configured for the taskbar.

#### Scenario: 多个窗口正在闪动

- **WHEN** 两个后台窗口的任务栏按钮正在闪动，用户在托盘菜单选择「清除任务栏高亮」
- **THEN** 两个按钮均停止闪动并恢复正常外观，用户无需逐个选择窗口

#### Scenario: 任务栏仅显示当前桌面的窗口

- **WHEN** 任务栏设为仅当前桌面，另一个桌面的窗口未显示在当前任务栏，用户执行清除
- **THEN** 该窗口继续留在自己的桌面，当前任务栏的按钮及合并按钮中的运行窗口数均不会因这次清除而增加

#### Scenario: 远端窗口因提醒临时出现在当前桌面

- **WHEN** 任务栏设为仅当前桌面，另一个桌面的窗口发出提醒并出现在当前任务栏，用户执行清除
- **THEN** 该临时按钮从当前任务栏消失，用户继续在原桌面输入。切换到窗口所属桌面时可见其正常按钮，之后的新提醒仍可显示

#### Scenario: 闪动结束后仍然高亮

- **WHEN** 一个应用的任务栏按钮已经停止闪动但仍保留系统提醒底色，用户执行清除
- **THEN** 该按钮恢复正常底色

#### Scenario: 新活动再次提醒

- **WHEN** 用户执行清除后，应用针对新活动再次请求系统提醒
- **THEN** 用户可以照常看到这次提醒

### Requirement: 保持当前工作位置

The action SHALL preserve the foreground workflow, window placement, minimized state and current virtual desktop.

#### Scenario: 跨桌面和最小化窗口

- **WHEN** 用户正在编辑文本，任务栏显示来自所有桌面的按钮，其中一个最小化窗口和另一个桌面的窗口都在提醒，用户执行清除
- **THEN** 两个提醒均清除，各窗口保留原桌面、前后顺序和最小化状态，菜单关闭后可直接在原编辑窗口继续输入

### Requirement: 独立处理每个窗口

The action SHALL tolerate an empty set of highlights, repeated invocation, and a target becoming unavailable while processing other windows.

#### Scenario: 连续执行

- **WHEN** 任务栏已无高亮，用户再次执行清除
- **THEN** 普通按钮保持正常，操作安静结束

#### Scenario: 一个窗口中途关闭

- **WHEN** 执行清除时，一个提醒窗口退出而另一个仍在运行
- **THEN** 剩余窗口的提醒被清除，托盘菜单仍可使用
