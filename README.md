<p align="center">
  <img src="Assets/app.png" width="96" height="96" alt="Mode Icon" />
</p>

<h1 align="center">Mode</h1>

<p align="center">
  轻量级 Windows 软件模式一键启动工具 —— 为游戏、工作、创作等不同场景分组管理软件，按一下快捷键即可批量拉起。
</p>

<p align="center">
  <a href="https://vigilancez.github.io/Mode/"><strong>🌐 访问官方宣传页（含在线互动体验）</strong></a> ·
  <a href="https://github.com/vigilancez/Mode/releases/latest"><strong>⬇️ 下载最新版</strong></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4?style=flat-square" alt="Windows" />
  <img src="https://img.shields.io/badge/.NET-11.0%20WPF-512BD4?style=flat-square" alt=".NET 11 WPF" />
  <img src="https://img.shields.io/badge/License-MIT-green?style=flat-square" alt="MIT License" />
</p>

---

## 核心特性

- **多场景模式管理**：自由新建、编辑、删除与拖拽排序模式（如「游戏模式」「工作模式」「AI 模式」），支持自定义主题色与专属直达快捷键。
- **拖拽即用 + 微软商店应用支持**：
  - 直接将桌面 `.lnk` 快捷方式、`.exe`、Steam `.url` 游戏链接、`.bat`/`.cmd` 拖入右侧列表或左侧任意模式卡片即可添加。
  - 内置「从已安装应用添加」搜索弹窗，支持一键添加 **Microsoft Store（UWP / MSIX）应用**（如 ChatGPT 等），自动提取高清图标。
- **防重复启动 & 顺序间隔拉起**：启动前自动检测目标程序与微软商店应用是否已在运行，已运行项自动跳过；支持按可调间隔依次启动，避免同时弹窗卡顿，并支持单项「以管理员身份运行」。
- **常驻托盘 & 居中快捷切换面板**：
  - 按全局快捷键（默认 `Alt+M`）或点击系统托盘图标，在当前屏幕中央呼出极简无滚动条快捷切换面板（超过 6 个模式自动双列展示），点击即启动。
  - 支持独立配置「开机自动启动」与「启动时显示方式」（静默驻留托盘 / 居中快捷面板 / 居中主窗口）。
- **原生 Fluent 界面、深浅色与中英双语**：零第三方依赖，内存占用极低；支持暗色/亮色模式实时切换、简体中文/English 无重启实时切换（支持跟随系统），以及配置文件导出与带自动备份的导入。

---

## 下载与安装

前往本仓库的 **[Releases](../../releases)** 页面下载最新版本：

- **`Mode_Setup.exe`**（推荐，~750 KB）：原生 Fluent 安装向导，自动创建桌面/开始菜单快捷方式，并支持在 Windows 设置中正常卸载。
- **`Mode.exe`**（~425 KB）：单文件绿色便携版，双击即用。

> 运行环境要求：Windows 10 / 11（64 位），需已安装 [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download)。

---

## 本地构建与打包

```powershell
# 编译 Release 版本
dotnet build ModeSwitcher.csproj -c Release

# 一键打包单文件 Mode.exe 与 Mode_Setup.exe 安装包（输出至 publish/app 与 dist）
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

更多架构细节与版本演进记录请参见 [DESIGN.md](DESIGN.md)。

---

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。
