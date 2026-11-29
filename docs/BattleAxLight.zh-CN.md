# BattleAxLight · 战斧显卡灯光

[返回仓库首页](../README.md) · 简体中文 · [English](BattleAxLight.en.md)

给已验证的**七彩虹战斧 RTX 5060** 调整 LOGO 灯光的轻量便携工具。选灯效、配颜色、调亮度，再点击应用。它独立运行，不需要安装 AVOROVA 或七彩虹控制中心。

**[下载 Windows x64 便携包](https://github.com/campbelljian/AVOROVA/releases/download/battleaxlight-2026.11.29/BattleAxLight-Windows-x64-2026.11.29.zip)** · [发行说明与 SHA256 校验文件](https://github.com/campbelljian/AVOROVA/releases/tag/battleaxlight-2026.11.29)

本次为 **2026-11-29 日期版**，EXE 大小 **188,416 字节（184 KiB）**。程序界面目前为中文；下载包附中英文说明。

![BattleAxLight 当前主界面：九种灯效、配色、亮度、速度和独立灯光开关](../assets/battleaxlight-interface.png)

*当前程序的界面渲染，使用默认设置，未向显卡发送指令；不是显卡实物灯效照片。*

## 可以做什么

- **九种灯效**：常亮、呼吸、彩虹、双色渐变、心跳、闪烁、烛光、彩色呼吸、双色交替。
- **独立开关**：立即关闭实际灯光，再打开时恢复上次已应用的设置。
- **配色与亮度**：主色、适用模式的辅色、HEX / RGB 输入和亮度滑杆。
- **速度记忆**：各动态灯效分别保存自己的速度。
- **先预览再应用**：调色和选择卡片只改变界面预览，点击“应用”才发送设置；灯光开关立即生效。
- **托盘与可选自启**：“应用并收起”后释放设置窗口；可选在登录 Windows 后自动应用已保存灯效。

![主色与辅色调节面板，支持 HEX 和 RGB](../assets/battleaxlight-color-picker.png)

## 适配范围

| 项目 | 当前范围 |
| --- | --- |
| 平台 | Windows x64，已安装 .NET Framework 4.8 和 NVIDIA 驱动 |
| 已验证显卡 | 七彩虹战斧 RTX 5060，且必须匹配下列硬件编号 |
| 硬件检查 | PCI DeviceID `2D0510DE`、SubsystemID `21007377`、灯控芯片 `5501` |
| 灯区 | 一个整体灯区，不支持逐灯珠分区跑马 |
| 权限 | 已在普通用户权限下验证，无需以管理员身份运行 |

**其他型号和同名显卡的其他硬件变体尚未验证。** 程序会核对显卡编号与灯控芯片，不匹配时拒绝发送颜色；不能把这一份测试当成整个 RTX 50 系列通用。

## 开始使用

1. 下载 ZIP，**完整解压**到自己有写入权限的文件夹；不要直接在压缩包中运行。
2. 打开 `BattleAxLight.exe`，选择灯效、颜色、亮度和速度，点击“应用”。
3. 点击“应用并收起”留在托盘；双击托盘图标重新打开设置。
4. 如需自启，勾选“登录后自动应用”，再点“应用”。它在当前用户登录后生效。

常亮或关灯只发送一次；动态灯效需要程序在后台运行。直接关闭窗口或从托盘“停止灯效并退出”会停止播放，显卡保留最后发送的颜色。

`settings.json` 在首次成功应用后生成，保存在 EXE 旁；`settings.json.bak` 是上次配置，`last-result.json` 是最近一次执行记录。下载包不含作者的个人配置或运行日志。

移动文件夹前先取消自启并应用，移动后重新启用；快捷方式和自启路径不会自动跟着文件夹变化。停用时先取消自启，再正常退出并删除文件夹；需要保留设置时另存 `settings.json`。

## 已知边界

- 只提供灯光颜色、亮度与软件动画，没有风扇控制、超频、固件或 EEPROM 写入功能。
- 动态效果由电脑计算并发送，不是写入显卡的永久灯效。实际重启后的效果保持尚未验证，也不提供出厂灯效恢复。
- 当前 EXE 没有 Windows 发布者签名。请核对下载来源与 SHA256；系统是否提示取决于本机安全策略。
- 本次发布的是便携可执行程序和使用说明，不包含程序源码、驱动或厂商 DLL。

## 文件校验与反馈

解压后可在 PowerShell 中核对 EXE：

```powershell
Get-FileHash .\BattleAxLight.exe -Algorithm SHA256
```

本次 EXE 的 SHA256：

```text
fa120dbcccb1cd7f21b42c72f648be55e04057f31f231307279a4a1f9ca09995
```

ZIP 自身的校验值见同一发行页的 `SHA256SUMS`。如需反馈，请通过 [GitHub Issues](https://github.com/campbelljian/AVOROVA/issues) 或 [邮件](mailto:8849412@qq.com)，附上显卡完整型号、Windows 版本、复现步骤与必要截图；请勿附带账号口令或完整个人日志。

BattleAxLight 是独立开发的工具，与七彩虹、NVIDIA 无隶属关系，也不是 AVOROVA 的必装组件。品牌与型号仅用于说明适配对象。
