# 内置窗口总览加载

## Purpose

用户打开「所有窗口」后，可以尽快按标题或进程名查找并操作跨桌面的窗口。即使部分应用响应缓慢，用户也能看到完整的桌面分组、锁定状态和清理数量，并继续使用列表。

## ADDED Requirements

### Requirement: 列表可操作时间独立于图标响应

The built-in overview SHALL make the current grouped window list searchable and actionable as soon as its window data is ready, independently of pending icon requests.

#### Scenario: 首次打开时有应用迟迟未返回图标

- **WHEN** 用户通过托盘或配置的快捷键打开内置总览，所有窗口的列表数据已就绪，部分图标仍在读取
- **THEN** 加载遮罩消失，缺少图标的行显示默认图标，用户可以搜索、用方向键选择和激活窗口
- **AND** 状态栏显示窗口总数，锁定标记和一键清理数量已可用

#### Scenario: 同一进程有多个窗口

- **WHEN** 同一进程的两个窗口位于不同桌面，标题不同，只有其中一个命中锁定规则
- **THEN** 按进程名搜索能找到两个窗口，按各自标题搜索能定位对应窗口，每行显示正确的桌面和锁定状态

#### Scenario: 特殊桌面归属与进程访问受限

- **WHEN** 列表包含固定到所有桌面的窗口、桌面归属未知的窗口，或进程详情读取受限的窗口
- **THEN** 固定窗口在各桌面显示且在总数中只计一次，归属未知的窗口列在「其他窗口」且排除在一键清理之外
- **AND** 进程详情受限的合格窗口仍可按可用标题找到，其余窗口正常显示

### Requirement: 使用最新成功的窗口列表

The overview SHALL request live window data on every open or explicit refresh, keep the last successful list visible while loading, and accept results only from the current refresh.

#### Scenario: 再次打开时窗口已有变化

- **WHEN** 用户隐藏总览后新开、关闭、改名或移动窗口，再次打开总览
- **THEN** 总览先显示上次成功的列表和读取状态，随后反映当前窗口、标题、分组和清理数量
- **AND** 刷新期间输入的搜索词应用到新列表

#### Scenario: 快速关闭并重开

- **WHEN** 前一次读取尚未完成，用户关闭并重新打开总览，新结果先到达
- **THEN** 旧请求随后返回的列表、图标或错误均无法覆盖新页面的内容和状态

#### Scenario: 刷新失败后重试

- **WHEN** 首次读取或手动刷新失败
- **THEN** 总览结束加载提示，显示错误并允许重试，已有的成功列表继续可见
- **AND** 重试成功后显示最新列表并清除错误提示

### Requirement: 图标与当前窗口保持对应

The overview SHALL update icons in place for matching live windows, preserve interaction state, and discard obsolete icon results.

#### Scenario: 搜索或导航期间图标返回

- **WHEN** 用户筛选列表、移动选中行或滚动后，当前结果中的窗口返回图标
- **THEN** 该窗口在所有可见桌面分组中的图标同步更新，搜索词、焦点、选中项和滚动位置保持在用户操作后的位置

#### Scenario: 窗口退出或图标不可用

- **WHEN** 原窗口退出后另一个进程复用其窗口句柄，或某个应用的图标读取超时
- **THEN** 新窗口仅显示自身图标或默认图标，超时的窗口仍可通过标题和进程名操作

### Requirement: 清理和规则使用完整的窗口身份

The application SHALL use fresh window identity and protection checks for confirmed cleanup and retain the matching data required by desktop rules and snapshots.

#### Scenario: 确认清理前目标发生变化

- **WHEN** 清理预览中的窗口已退出、被其他进程的窗口代替，或在执行前被锁定
- **THEN** 清理跳过该目标，替代窗口和受保护窗口继续运行

#### Scenario: 从总览更新桌面规则或使用快照

- **WHEN** 用户在图标尚未加载完时更新桌面规则或使用快照
- **THEN** 同一组窗口的可用身份字段和规则匹配结果与完整读取时一致
