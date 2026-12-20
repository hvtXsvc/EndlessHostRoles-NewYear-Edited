# EndlessHostRoles-NewYear-Edited (EHRNE)

**Fork from [EHR (Endless Host Roles)](https://github.com/Gurge44/EndlessHostRoles).**

EndlessHostRoles-NewYear 是 Among Us 的新年主题模组。原项目作者：**Gurge44**；新年版改制：**中立小黑**；再次编辑者：**hvtXsvc**。本分支以 [EHR v8.1.2](https://github.com/Gurge44/EndlessHostRoles/releases/tag/v8.1.2) 为基础，内部版本号保留为 8.1.2。

## 新年版内容

- **年兽讨伐（NianHunt）**：讨伐者合力投掷鞭炮，击败年兽后撑过守岁倒计时。房主可调整年兽狂暴、驱离、讨伐者复活上限和复活保护等参数。
- **财神爷（Caishen）**：船员职业，使用主动技能给附近玩家发元宝，收到元宝的玩家随机获得加速或护盾；被击杀时原地爆出大量红包和金币，无法被赌杀，并会循环播放刘德华原版《恭喜发财》音乐。
- **刘德华**：公开船员职业，移动碰到其他玩家时送出红包和祝福。
- **新年主菜单**：节日期间使用新年背景，主菜单提供「小黑の私服」网站入口。

## 安装

发布 ZIP 是 **Windows IL2CPP 插件包**，不包含 Among Us 本体或 BepInEx。请先为你的游戏安装兼容的 BepInEx IL2CPP。

1. 关闭游戏，并先备份现有插件。
2. 将解压后的 `BepInEx` 目录合并到含有 `Among Us.exe` 的游戏目录，确认插件位于 `BepInEx/plugins/EHRNE.dll`。
3. 不要同时加载旧版 `EHR.dll` 和 `EHRN.dll` 和 `EHRNE.dll`。如在同一安装目录替换旧版，请先把旧 DLL 移出插件目录，再启动游戏。

本分支不使用 EHR 上游自动更新，更新时请手动替换 EHRNE 插件。编译通过并不代表已验证所有游戏版本或联机端的兼容性。

## 从源码构建

在源码根目录使用 .NET SDK 运行：

```powershell
dotnet build EHR.csproj -c IL2CPP -p:GitVersion=false
```

构建产物为 `bin/IL2CPP/net6.0/EHRNE.dll`。项目文件和内部资源命名空间仍沿用 EHR。

## 调试与测试

- 游戏内输入 `/end`（主机或管理员）可强制以平局结束当前游戏；该命令沿用上游实现。
- 主机输入 `/debug` 可切换调试模式，也可以在 `BepInEx/config/com.gurge44.endlesshostroles.cfg` 中把 `Debug Mode` 设为 `true` 后重启游戏。调试模式开启后可使用调试快捷键（例如 `LSHIFT + K + ENTER` 将击杀冷却清零、`LSHIFT + T + ENTER` 完成全部任务）。

## AI 声明

本项目在维护中使用了 AI（大语言模型）工具：EHRNE 更名及配套的构建配置、GitHub Actions 工作流和文档修改，「财神爷」职业的实现，以及调试模式和游戏结束崩溃修复等改动，由 **DeepSeek Harness**（模型：**deepseek-flash**）协助完成。AI 的使用遵循 [AI Policy](.github/AI_POLICY.md)；提交者应自行审查、理解并对其提交的全部内容负责。

## 源码与许可证

源码和发布包应指向同一版本。发布到 GitHub 时，先推送对应源码并打标签，再将插件 ZIP 上传到同一标签的 Release。许可证见 [LICENSE](LICENSE)（GNU GPL v3）；上游项目与贡献者信息见 [EHR](https://github.com/Gurge44/EndlessHostRoles)。
