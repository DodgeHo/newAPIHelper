# newAPIHelper for Windows

newAPIHelper 是一款 Windows 10/11 托盘额度助手，可通过 New API / CC Switch 风格的接口查询余额，并将重点信息显示在可置顶、可半透明的桌面悬浮窗中。

## 功能

- 自定义查询地址、访问令牌、用户 ID、超时时间和自动查询间隔
- 通过 `GET {baseUrl}/api/user/self` 查询套餐、剩余、已用和总额度
- 小型置顶悬浮窗，可调背景透明度和文字透明度
- 按剩余金额阈值显示额度状态：低于低额度为红色，低额度至中额度（含边界）为黄色，高于中额度为绿色
- 低额度默认 `$10`，中额度默认 `$50`，两项都可在设置中修改；输入顺序反向时会自动交换
- “已用 / 总额”行可独立显示或隐藏，默认隐藏
- 自定义背景、主要文字、辅助元素和次要文字颜色
- 内置深夜薄荷、霜白海蓝、曜石金、深海珊瑚、石墨青柠等预设
- 系统托盘常驻、手动刷新、定时刷新和开机启动
- 访问令牌保存在 Windows 凭据管理器，不写入普通配置文件

## 下载

前往 [GitHub Releases](https://github.com/DodgeHo/newAPIHelper/releases/latest) 下载 `newAPIHelper.exe`。程序为 Windows x64 自包含单文件，无需另外安装 .NET。

## 构建

在仓库根目录运行：

```powershell
.\build-windows.ps1
```

成品输出到 `dist/windows/win-x64/newAPIHelper.exe`。

开发运行和自检：

```powershell
.\run-windows.ps1
.\run-windows.ps1 --self-test
```

## 配置与迁移

普通设置位于 `%LOCALAPPDATA%\newAPIHelper\Windows\config.json`，令牌位于 Windows 凭据管理器的 `newAPIHelper.Windows.AccessToken` 项中。

从旧版 CodexHelper Windows 版本升级时，newAPIHelper 会兼容读取旧配置和旧凭据；下一次保存设置后会写入新的位置。

## 接口格式

默认请求头包含：

- `Authorization: Bearer {accessToken}`
- `New-Api-User: {userId}`
- `User-Agent: cc-switch/1.0`

返回数据应包含 `success`、`data.group`、`data.quota` 和 `data.used_quota`。

## 致谢

项目基于 [makerjackie/codex-helper](https://github.com/makerjackie/codex-helper) 的开源代码和设计思路继续开发，遵循仓库中的 MIT License。本仓库及发行版均非 OpenAI 官方产品。
