# Bambu Studio · Phrozen Arco 兼容包

把 **Phrozen Arco** 加入 Bambu Studio：机床 / 工艺 / 耗材预设 + 热床模型 + 局域网直连，
并附带打印机的蜂鸣器、左右 Z 调平、宏文件一键上传。

**第一次用请先读 → [使用说明 USAGE.md](USAGE.md)**
（四步装好、每个按钮干什么、出问题怎么修）

---

## 特性

- **多打印机**：每台 Arco 单独保存 IP / 访问码，每台可勾选 0.2 / 0.4 / 0.6 喷嘴；
  勾几个就生成几个机型（`Phrozen_Arco-1号机-0.4`），每个机型**只带自己喷嘴的工艺与耗材**。
- **两个安装版本**：`带启动音乐安装`（起始/结束 G-code 含 `STAR`）与 `标准安装`（无 `STAR`）。
- **热床图 / 封面**：写入 Bambu Studio 安装目录，需一次管理员授权。
- **打印机操作**：`左右 Z 自动调平`(Z_TILT_ADJUST) / `查询状态` / `灯光开关` / `回零 G28`，
  打印中会拒绝执行，避免误动机器。
- **配置上传**：`beep.cfg` / `addon.cfg` / `printer_gcode_macro.cfg`，
  覆盖前自动备份，`include` 插在现有 include 之后以保持加载顺序，之后自动等待 Klipper 就绪。
- **Fluidd 内嵌**（WebView2）+ 文件上传 / 下载 / 删除。

## 快速开始

### 用现成的安装程序

下载 [`release/BambuStudioArco.exe`](release/BambuStudioArco.exe)，双击运行：

1. 「添加…」填打印机名称、IP、访问码，勾选喷嘴
2. 点「安装」
3. 打开 Bambu Studio，打印机列表里就是 `Phrozen_Arco-1号机-0.4` 这样的机型

> IP 可以不写端口，默认 **8808**；写了端口就**严格按你填的**写入。
> 本机实测 8808 与 7125 都提供 Moonraker API。

### 从源码构建

需要 **.NET Framework 4.x**（Windows 自带 `csc.exe`）与 **Python 3** 处理预设：

```powershell
git clone https://github.com/<you>/BambuStudio-Arco-Compat.git
cd BambuStudio-Arco-Compat
powershell -ExecutionPolicy Bypass -File dev\build-setup.ps1
# 产物：dist\BambuStudioArco.exe
```

首次构建会从 NuGet 下载 WebView2 SDK 并缓存到 `_build\webview2`。

## 命令行

```bat
BambuStudioArco.exe /S                               :: 静默安装（带启动音乐）
BambuStudioArco.exe /S /variant standard             :: 标准版
BambuStudioArco.exe /S /cfg /ip 192.168.1.50         :: 顺带上传打印机配置
BambuStudioArco.exe /S /cfg /ip 1.2.3.4 /key CODE    :: 带访问码
BambuStudioArco.exe /U                               :: 卸载
```

日志：`%TEMP%\PhrozenArco-Setup.log`

## 目录结构

```
.
├── Phrozen.json              # 厂商索引（机型 / 工艺 / 耗材清单）
├── Phrozen/                  # 预设本体
│   ├── machine/              #   机床（0.2 / 0.4 / 0.6 喷嘴）
│   ├── process/              #   工艺
│   ├── filament/             #   耗材
│   └── *.stl / *.png         #   热床模型、贴图、封面
├── setup/
│   ├── Setup.cs              # 安装程序全部源码（单文件 WinForms）
│   └── assets/
│       ├── setup.ico/.png    # 程序图标
│       └── cfg/              # 内嵌进 exe、运行时上传到打印机的配置
│           ├── beep.cfg               # PB2 蜂鸣器 + STAR 宏
│           ├── addon.cfg              # 左右 Z 调平 / M600 / 灯光
│           └── printer_gcode_macro.cfg# 打印机核心宏（57 个）
├── dev/                      # 构建与校验脚本
│   ├── build-setup.ps1       # 一键打包 exe
│   ├── convert.py            # Orca → Bambu 预设转换
│   ├── prepare_variants.py   # 生成两个 G-code 版本
│   ├── make_printer_models.py# 多打印机机型生成
│   ├── validate.py / verify_variants.py / typecheck.py
│   └── fake_moonraker2.py    # 离线测试用假服务器
├── tools/                    # 排错小工具
└── release/                  # 现成可执行文件
```

## 自定义

| 想改什么 | 改哪里 |
| --- | --- |
| 起始 / 结束 G-code | `dev/start_gcode.txt`、`dev/end_gcode.txt`，重新构建 |
| 默认工艺、耗材 | `Phrozen/process/`、`Phrozen/filament/` |
| 上传给打印机的配置 | `setup/assets/cfg/*.cfg` |
| 机型命名规则 | `Setup.cs` 的 `PrinterEntry.ModelLabelFor` |
| 默认端口 | `Setup.cs` 的 `MoonrakerUrlFor` |

## 已知限制

- 只支持 **Windows**（安装程序是 WinForms + `csc.exe`）。
- 热床图需要写入 `C:\Program Files\Bambu Studio\resources\profiles\Phrozen\`，因此会请求一次管理员权限。
- Bambu Studio 只在**首次发现**厂商时把预设同步到 `%APPDATA%\BambuStudio\system\`。
  若改完预设看不到变化：删除该目录下的 `Phrozen` 与 `Phrozen.json`，再运行一次安装程序。
- 程序按你添加的列表生成机型，**不校验对方是不是 Arco**；别把其它打印机加进来。

## 许可

[MIT](LICENSE)

预设数据改编自 Phrozen 官方 Orca 配置；`printer_gcode_macro.cfg` 等打印机配置版权归原作者。
本项目与 Phrozen、Bambu Lab 均无隶属关系。
