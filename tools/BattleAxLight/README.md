# BattleAxLight · 显卡专用呼吸优化版

[中文介绍与下载](../../docs/BattleAxLight.zh-CN.md) · [English guide and download](../../docs/BattleAxLight.en.md)

九种显卡 LOGO 灯效、主辅色、亮度、独立速度记忆、灯光开关、预览和可选登录自启。本开源版本**仅包含显卡灯效**。

本次更新：两种呼吸保留所选亮度的 5% 底光；彩色呼吸下降时保持原色，下次上升缓慢换色，峰值完成过渡。其九色末项改为电光蓝 `#2040FF`；彩虹配色、其他七种灯效和五档周期不变。

## 兼容边界

仅针对单张七彩虹 NVIDIA 显卡，厂商 `10DE`、子厂商 `7377` 与已知 `5501` 回复/格式/校验匹配才发送原 RGB/亮度报文。不固定5060、不绑定电脑或账户；多 NVIDIA 卡不支持，不扫描其他灯控地址或协议。实机仍只验证过作者的战斧 RTX 5060，其他型号尚未实测。

## 构建

Windows x64、.NET Framework 4.8、系统 C# 编译器。无需 NuGet 或厂商 SDK。在本目录使用 Windows PowerShell：

```powershell
.\Build.ps1
```

输出 `BattleAxLight.exe`，图标已内嵌。运行灯效还需要已安装的 NVIDIA 驱动。个人设置、日志和生成 EXE 不纳入源码。

## 验证源码

`--self-test`、`--render-preview`、`--render-picker` 是程序的离线检查/渲染入口，不发送显卡灯控；应在独立可写副本中运行。渲染 PNG 和自检记录写在 EXE 旁。

`verification` 含五份检查源码：StorageChecks 使用隔离设置夹具；OptimizationChecks 的历史对比需另备旧版；StudioUiChecks 用于界面检查。PerformanceProbe 的默认/开关分支会操作真实显卡，ProcessSampler 会观察进程，**不要把所有检查批量当作离线测试运行**。

## 许可证

Copyright (C) 2026 Campbell and contributors. 本目录中的程序、构建输入、图标、验证源码及文档以 **GPL-2.0-or-later** 发布，不提供任何担保。见 [LICENSE](LICENSE) 与 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。许可只覆盖 BattleAxLight，不覆盖 AVOROVA 主程序或仓库其他部分。

本目录保留显卡专用候选的运行源码/测试/构建文件原字节，公开说明及许可另行整理。[SOURCE.json](SOURCE.json) 列明公开文件校验和及成品身份。不分发第三方 DLL、个人数据或协议反编译材料。

## English

GPU-only lighting tool with nine effects, colors, brightness, a light switch and optional startup. The update adds a 5% breathing floor and gradual rise-only color changes; electric blue replaces warm white for Color breathing only.

Build using `Build.ps1` on Windows x64 with .NET Framework 4.8. Runtime requires an NVIDIA driver. Only a single Colorful NVIDIA GPU with matching known `5501` protocol is considered; only the author's BattleAx RTX 5060 has been hardware-tested. Other models remain unverified.

GPL-2.0-or-later covers this subtree and its corresponding GPU-only release, **not AVOROVA or other repository contents**. Full source and binary ZIPs are offered together on the [release page](https://github.com/campbelljian/AVOROVA/releases/tag/battleaxlight-gpu-2026.11.30). Hardware diagnostic branches must not be treated as offline tests.
