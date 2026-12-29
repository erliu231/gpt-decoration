# GPT装饰 · 双龙桌面

Windows 桌面主题作品归档。白天是琥珀龙娘的烬金书阁，夜间是月影白龙的星海之约。默认按本地时间 07:00 和 19:00 切换，也可以从桌宠右键菜单临时切换。

| 日间 | 夜间 |
| --- | --- |
| ![烬金书阁](双龙主题/琥珀壁纸/thumbnail.jpg) | ![星海之约](星海之约/壁纸/thumbnail.jpg) |
| [熔金绽放](双龙主题/预览/琥珀龙娘-熔金绽放.mp4) | [蚀月穿云](双龙主题/预览/月影白龙-蚀月穿云.mp4) |

[主题操作说明](双龙主题/使用说明.txt) · [桌宠散步与飞行](双形态桌宠/散步与飞行.mp4) · [悬浮键盘说明](悬浮键盘/使用说明.txt) · [动态候选框说明](拼音皮肤/动态候选框说明.txt)

## 获取全部素材

先安装 Git 和 Git LFS，再用 PowerShell 执行以下命令。网页下载的 ZIP 可能只包含视频指针。

~~~powershell
git lfs install
git clone https://github.com/erliu231/gpt-decoration.git
cd gpt-decoration
git lfs pull
git lfs fsck
~~~

## 文件与环境

- Source 保存 C# 和 WPF 主程序源码及 build.ps1 编译脚本，Assets 保存两套主题的运行素材。根目录保留原机的 MoonEntry.exe 和 MoonDragon.exe。
- 悬浮键盘与拼音皮肤各自包含源码、编译脚本及程序。双龙主题和星海之约目录保存 Lively 壁纸。
- 本仓库用于作品归档。原机的 Lively 路径、Codex 版本、输入法设置及启动项可能与其他电脑不同。运行前请检查 Source/App.cs、Chat.cs 和 StyleSwitch.cs 中的路径。切换主题可能更改桌面和输入法外观。
- 未收录个人快捷方式、原桌面备份、调试日志、输入测试记录及历史构建。未在新电脑上验证安装。
