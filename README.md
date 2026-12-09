# 刘德华解冻进度计算器

每年临近春节，超市和商场就开始循环播放《恭喜发财》，网友管这叫「刘德华解冻」。这个小工具把那句玩笑做成了一个桌面小组件：从上一个春节到下一个春节线性计算「解冻」了多少，而画面上还盖着的那块半透明冰，就是还没化完的部分。

区间的起点和终点都是农历正月初一，从 `ChineseLunisolarCalendar` 实时求出来，所以哪一年打开都准，不存在「用到某一年就失效」的问题。

## 特性

- **看得见的解冻** — 冰层高度等于未解冻比例，进度 74% 时只剩 26% 的冰盖在腿上
- **温度映射** — 0% 是 -18℃，100% 是 0℃（冰水混合物）。到 0℃ 冰就化尽了，正好过年
- **手动跨年** — 春节到点会弹出「点击开启新的一年」，点下去才播彩蛋、进入新周期，冰层从零重新冻上
- **农历通用** — 支持 1901–2100，跨公历年不会中断，只有真正过了春节才归零
- **可选精度** — 进度可显示 0–4 位小数
- **零运行时依赖** — 目标框架 net48，Windows 10/11 自带，编译产物双击即开，不装任何东西
- **可选背景音乐** — 循环播放，右上角一键静音

## 快速开始

两种用法，按需要挑一种。

### 方式一：直接跑现成的 exe（推荐）

从 [Releases](https://github.com/fishyucy/LiuDehua-Thaw-Progress/releases/latest) 下载 `LiuDehua-Thaw-Progress-v1.0.0-no-assets.exe`（约 52KB），双击即可运行。

这是**不含素材**的版本，单独跑时画面是占位状态。想要完整效果，把 `samples/` 里的 `bg.jpg` 和 `ice.png` 下载下来，放到**和 exe 同一个文件夹**里，重新打开就行 —— **不需要编译**。（想听音乐就把自己的 `bgm.mp3` 一起放进去。）

素材读取顺序是「exe 同目录 → 编译期内嵌 → 内置占位」，所以同一个 exe 既能光着跑，也能配素材跑。

### 方式二：自己编译（完整效果）

1. 从本仓库 `samples/` 下载 `bg.jpg` 与 `ice.png`，放进 `LiuDehuaThaw/Assets/`（背景音乐 `bgm.mp3` 请自备）
2. 编译：

```bash
cd LiuDehuaThaw
dotnet clean -c Release
dotnet build -c Release
```

产物 `bin/Release/net48/LiuDehuaThaw.exe`，素材会内嵌进去，仍然是单文件。

需要 .NET SDK。`clean` 那一步不能省 —— 素材是编译期用 `Condition="Exists(...)"` 判断的，增量编译不会重新扫描资源。

## 素材说明（重要）

仓库**不包含**以下三个文件，它们受第三方版权保护，不适合公开分发：

| 文件 | 用途 |
|---|---|
| `LiuDehuaThaw/Assets/bg.jpg` | 背景人像照片 |
| `LiuDehuaThaw/Assets/ice.png` | 带透明通道的冰块覆盖层 |
| `LiuDehuaThaw/Assets/bgm.mp3` | 背景音乐 |

缺省时程序照样能编译运行：照片区显示「缺少背景图」提示，冰层退回内置的程序化渐变，音乐按钮自动隐藏。仓库根目录 `samples/` 提供 `bg.jpg` 与 `ice.png`，既可以放到 exe 同目录直接使用（见方式一），也可以按方式二编译内嵌进 exe。

> 素材是编译期用 `Condition="Exists(...)"` 判断是否内嵌的，改完素材必须 clean 一次，增量编译不会重新评估资源列表。

## 使用

| 操作 | 效果 |
|---|---|
| 拖动空白处 | 移动窗口 |
| ⚙ | 选择进度小数位（0–4） |
| ♪ | 静音 / 恢复 |
| ✕ | 关闭 |
| 双击温度 | 预览一次 100% 解冻动画 |

进度到 99.5% 以上时，彩蛋会自动播放一次。

## 计算方式

```
进度 = (现在 - 上一个春节) / (下一个春节 - 上一个春节)
温度 = -18 × (1 - 进度)
冰层高度 = (1 - 进度) × 画面高度
```

周期端点通过 `ChineseLunisolarCalendar.ToDateTime(农历年, 1, 1, 0, 0, 0, 0)` 取得，然后取「小于等于今天的最后一个春节」和「大于今天的第一个春节」。这样即使处在 1 月份（公历已跨年、农历还没到），进度也不会算成负数或超过 100%。

## 许可证

GPL-3.0。程序以 GNU General Public License v3.0 发布，衍生作品需以同样协议分发。

`LiuDehuaThaw/Assets/` 下的三个素材文件（人像、冰块、音乐）属于第三方版权内容，不在本协议覆盖范围内。

---

# Luo Dehua Thaw Progress

Every year as Spring Festival approaches, supermarkets across China start looping Andy Lau's *Gong Xi Fa Cai*, and the internet jokes that "Liu Dehua is thawing". This is that joke as a desktop widget: a linear progress bar between two Spring Festivals, with a translucent ice sheet over a portrait — whatever ice you still see is what hasn't melted yet.

Both endpoints of the interval are the first day of the first lunar month, resolved live through `ChineseLunisolarCalendar`, so it works in any year and never expires.

## Features

- **A visible thaw** — ice height equals the un-melted ratio; at 74% only about a quarter of the ice is left, covering the lower body
- **Temperature mapping** — 0% is -18°C, 100% is 0°C (an ice-water mixture). At 0°C the ice is gone and it's New Year
- **Manual rollover** — when Spring Festival arrives, a button asks whether to start the new year; only after you confirm does it play the celebration and refreeze the ice from scratch
- **Year-agnostic lunar calendar** — covers 1901–2100; crossing the Gregorian new year doesn't reset it, only passing Spring Festival does
- **Configurable precision** — 0 to 4 decimal places
- **No runtime dependency** — targets net48, which ships with Windows 10/11; the built exe just runs
- **Optional background music** with a mute toggle

## Getting Started

Two ways to run it.

### Option 1: download the prebuilt exe (recommended)

Grab `LiuDehua-Thaw-Progress-v1.0.0-no-assets.exe` (~52KB) from [Releases](https://github.com/fishyucy/LiuDehua-Thaw-Progress/releases/latest) and double-click it.

This build ships **without assets**, so it opens with a placeholder on its own. For the full look, download `bg.jpg` and `ice.png` from `samples/`, drop them **next to the exe**, and reopen — **no build step needed**. (Add your own `bgm.mp3` too if you want music.)

Lookup order is "exe folder → embedded resource → built-in placeholder", so the same exe works both bare and with assets.

### Option 2: build it yourself (full experience)

1. Download `bg.jpg` and `ice.png` from `samples/` and drop them into `LiuDehuaThaw/Assets/` (bring your own `bgm.mp3`)
2. Build:

```bash
cd LiuDehuaThaw
dotnet clean -c Release
dotnet build -c Release
```

Output: `bin/Release/net48/LiuDehuaThaw.exe`, with the assets embedded — still a single file.

Requires the .NET SDK. The `clean` step matters: assets are embedded at build time via `Condition="Exists(...)"`, and incremental builds won't rescan for them.

## Assets

This repository deliberately **excludes** three files because they are third-party copyrighted material:

| File | Purpose |
|---|---|
| `LiuDehuaThaw/Assets/bg.jpg` | Background portrait |
| `LiuDehuaThaw/Assets/ice.png` | Ice overlay with alpha channel |
| `LiuDehuaThaw/Assets/bgm.mp3` | Background music |

Without them the app still builds and runs: the photo area shows a "missing background" placeholder, the ice falls back to a procedural gradient, and the music button hides itself. `samples/` at the repo root provides `bg.jpg` and `ice.png` — either drop them next to the exe (see Option 1) or embed them via Option 2.

> Assets are conditionally embedded at build time via `Condition="Exists(...)"`. After changing them you must clean once — incremental builds won't re-evaluate the resource list.

## Usage

Drag anywhere to move the window. Top-right icons: precision / mute / close. Double-click the temperature to preview the 100% animation. A celebration plays automatically above 99.5%.

## How it works

```
progress  = (now - lastSpringFestival) / (nextSpringFestival - lastSpringFestival)
temp      = -18 × (1 - progress)
iceHeight = (1 - progress) × photoHeight
```

Endpoint dates come from `ChineseLunisolarCalendar.ToDateTime(lunarYear, 1, 1, 0, 0, 0, 0)`, then the code picks "the latest Spring Festival on or before today" and "the first one after today" — so January (new Gregorian year, old lunar year) is handled correctly.

## License

GPL-3.0. Released under the GNU General Public License v3.0; derivative works must be distributed under the same terms.

The three asset files under `LiuDehuaThaw/Assets/` are third-party copyrighted material and are not covered by this license.
