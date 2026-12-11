# Multiplayer Quick Load（联机读档）

让《环世界》联机房主从游戏菜单读档，不必手动退房再开房。模组会按原房间设置重开会话，其他玩家自动重新加入；不是在旧会话中直接切换存档。

## 安装与加载

房主和每位客户端都要安装相同版本。将本模组目录放到 `RimWorld/Mods/MultiplayerQuickLoad/`，确保该目录下直接包含 `About/`、`Assemblies/` 和 `Languages/`。仓库已附编译好的 DLL，玩家无需自行构建。

在游戏的模组列表中启用 [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)、[RimWorld Multiplayer](https://steamcommunity.com/sharedfiles/filedetails/?id=3825809806) 和 **Multiplayer Quick Load**，将本模组排在这两个依赖之后。

## 使用

1. **房主**在联机游戏中按 `Esc` → **联机读档**，选择目标存档。确认前可以取消，原房间不受影响。确认后，模组先检查存档，再关闭旧房间并用所选存档重开。**当前未保存的进度会丢失。** 此入口仅供普通房主使用，不适用于专用服务器或承诺模式。
2. **客户端**收到“房主正在读档”提示后，保留等待窗口即可自动重连，无需重新输入地址或密码。等待时可点 **取消** 或按 `Esc` 停止自己的重连，不影响房主和其他玩家。
3. 房间尚未就绪时，客户端会继续尝试，自动重试窗口为 5 分钟。取消或超时后，仍可从联机菜单手动加入。普通掉线或房主正常退出不会触发这套自动重连流程。

## 从源码构建

需要 .NET 10 SDK，以及已安装的游戏和上述两个依赖。在仓库根目录运行（将路径换成自己的 Steam 库）：

```sh
dotnet build Source/MultiplayerQuickLoad.csproj -c Release -p:SteamAppsDir="/path/to/SteamLibrary/steamapps"
```

工程默认从 `steamapps/common/RimWorld` 读取游戏程序集，从 `steamapps/workshop/content/294100` 读取模组程序集；若两者不在同一个 Steam 库，可分别用 `-p:GameDir=...` 和 `-p:WorkshopDir=...` 指定这两个目录。输出为 `Assemblies/MultiplayerQuickLoad.dll`。

## 验证范围

已在 **RimWorld 1.7.5028 + RimWorld Multiplayer 0.55** 的隔离环境中通过双端直接连接测试：房主读档后，客户端可自动重新加入。**Steam 联机和整套用户模组组合均未测试。**
