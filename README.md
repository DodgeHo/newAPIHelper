# newAPIHelper

newAPIHelper 是一款面向 Windows 10/11 的桌面额度助手。它支持 New API / CC Switch 风格的自定义查询接口，并提供系统托盘、定时刷新、半透明置顶悬浮窗和主题配色。

> 非 OpenAI 官方项目。访问令牌仅保存在本机 Windows 凭据管理器中。

## 下载

从 [GitHub Releases](https://github.com/DodgeHo/newAPIHelper/releases/latest) 下载最新的 `newAPIHelper.exe`。当前公开构建面向 Windows x64，程序为自包含单文件，无需另外安装 .NET。

## 主要功能

- 自定义请求地址、访问令牌、用户 ID、超时时间和查询间隔
- 查询套餐、剩余额度、已用额度与总额度
- 可置顶、可半透明、可拖动记忆位置的桌面悬浮窗
- 背景与文字透明度独立设置
- 剩余额度按低额度和中额度阈值显示红、黄、绿状态
- 悬浮窗“已用 / 总额”信息可独立开关，默认隐藏
- 背景、主要文字、辅助元素、次要文字四类颜色可自定义
- 五套内置主题预设，支持即时预览
- 托盘常驻、开机启动和自动刷新

## 构建

```powershell
.\build-windows.ps1
```

生成文件：`dist/windows/win-x64/newAPIHelper.exe`

开发运行与自检：

```powershell
.\run-windows.ps1
.\run-windows.ps1 --self-test
```

更多接口、配置和迁移说明见 [Windows 文档](Windows/README.md)。

## 开源说明

本项目由 [makerjackie/codex-helper](https://github.com/makerjackie/codex-helper) 的开源项目继续开发，并保留原项目历史与 MIT License。仓库中的 macOS 源码来自上游；GitHub Release 提供的是 newAPIHelper Windows 版本。
