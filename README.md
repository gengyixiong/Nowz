# Nowz

Nowz 是一个轻量的 Windows 托盘文件名生成器。按下全局快捷键，在屏幕下方选择命名字段并填写主题；复制后窗口会自动隐藏，随后可在资源管理器中通过 `Ctrl+V` 粘贴名称。

Nowz 只生成文本并写入剪贴板，不读取、移动、修改或重命名任何文件。

## 功能

- 常驻 Windows 系统托盘，不占用任务栏；
- 默认使用 `Ctrl + Alt + N` 唤出，支持在设置中重新录制；
- 可选的开机自动启动；
- 状态、时间、分类、受众、场景、语言和版本字段；
- 紧凑长条界面，按住窗口左侧双线区域即可拖动；
- 分类自动联动默认受众与常用场景；
- 下拉框支持直接输入一次性自定义值；
- 右键下拉框可将当前值保存为常用项或移除自定义项；
- 实时预览并自动修正 Windows 文件名非法字符；
- `Enter` 复制并自动隐藏，`Esc` 直接隐藏；
- 默认只复制文件名主体，不包含扩展名；
- 所有设置保存在本机，不联网、不上传数据。

## 直接使用

打开 [`dist/Nowz.exe`](dist/Nowz.exe)。首次手动启动时会显示命名窗口；以后程序会常驻托盘。

当前开源构建没有商业代码签名证书。Windows 首次运行时可能显示 Microsoft Defender SmartScreen 提示；可以选择“更多信息”并核对发布包内的 `SHA256SUMS.txt` 后运行。不要从无法确认来源的位置下载可执行文件。

基本流程：

1. 按 `Ctrl + Alt + N`；
2. 选择字段并输入主题；
3. 点击 `Copy` 或按 `Enter`；
4. 在资源管理器中右键重命名或按 `F2`；
5. 按 `Ctrl + V` 粘贴。

右键托盘图标可以打开 Nowz、进入设置或退出程序。设置页目前只有两个选项：

- 登录 Windows 后自动启动；
- 自定义全局快捷键。

如果新快捷键已被其他程序占用，Nowz 会拒绝保存并继续使用原快捷键。

## 命名格式

```text
【状态】_时间_分类_受众_场景_主题[_语言][_版本]
```

示例：

```text
【草稿】_20260813_产品资料_通用_功能需求_GstarBIM_完整技术介绍_中文_v0.1
```

语言和版本可以留空；其他字段和主题为必填项。下划线是合法字符，会在主题中原样保留。每个下拉框均可直接输入一次性值。需要长期保留时，右键该下拉框并选择“保存当前值为常用选项”。

内置标准选项为：

- 分类：产品资料、演示案例、市场品牌、汇报报告、人财行政；
- 受众：通用、客户、代理商；
- 场景：解决方案、功能需求、竞品分析、产品Bug、学习、投标、成功故事；
- 语言：中文、EN、其他。

## 本地数据

Nowz 的设置与自定义选项位于：

```text
%LOCALAPPDATA%\Nowz\settings.json
```

启用开机启动后，Nowz 只在当前 Windows 用户的启动项中登记：

```text
HKCU\Software\Microsoft\Windows\CurrentVersion\Run
```

该操作不需要管理员权限。

## 从源码构建

系统要求：Windows 10/11，.NET Framework 4.8。项目不使用第三方 NuGet 包。

双击 `build.cmd`，或在 PowerShell 中运行：

```powershell
.\build.ps1
```

构建脚本会：

1. 生成 Nowz 图标；
2. 编译应用；
3. 编译并运行烟雾测试；
4. 生成 `dist/Nowz.exe`；
5. 生成 `releases/Nowz-0.2.0-windows.zip`。

本仓库使用 Windows 自带的 .NET Framework C# 编译器，因此无需安装 Node.js、Python 或第三方依赖。也可以使用 Visual Studio 打开 `Nowz.csproj`。

发布包中的完整性校验可以通过 PowerShell 验证：

```powershell
Get-FileHash .\Nowz.exe -Algorithm SHA256
```

其结果应与 `SHA256SUMS.txt` 中的值一致。

## 开源许可

Nowz 使用 [MIT License](LICENSE)。贡献方式参见 [CONTRIBUTING.md](CONTRIBUTING.md)，安全问题报告方式参见 [SECURITY.md](SECURITY.md)。
