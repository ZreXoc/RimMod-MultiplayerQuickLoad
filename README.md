# Multiplayer Quick Load · 联机读档

简体中文 · [English](README.en.md)

当使用 RimWorld Multiplayer 联机时，房主读档会自动解散房间。房主需要重新手动开房，其他玩家需要重新回到房间列表，非常麻烦。

装上这个模组后，**房主可以直接读档，而其他玩家会自动重连**。

## 房主：像单人游戏一样读档

按 `Esc`，点击「保存」下方的 **联机读档**，选中要读的存档并确认。**未保存的进度会丢失**，想保留当前进度的话，记得先保存。

![房主的 Esc 菜单，保存下方是「联机读档」](Screenshots/host-zh.png)

存档列表仍由原版或 RimSaves 等模组提供。检查存档时房间仍然在线，关掉提示也不会中断检查。如果 Multiplayer 正在自动保存，房主会等它完成后再按原设置重新开房。

只有在游戏里开房的房主能使用这个入口。专用服务器和承诺模式不支持联机读档。

## 其他玩家：等游戏自动重连

房主读档时，游戏会在 2 秒后自动重连，也可以点 **立即重连** 跳过倒计时。房间还没开好时，由 Multiplayer 继续尝试连接。连接失败后会等 4 秒再试，5 分钟后不再发起新一轮连接。

![等待房主读档，可立即重连或取消](Screenshots/wait-zh.png)

![重新连接后加载世界的进度条](Screenshots/reconnect-zh.png)

点 **取消** 或按 `Esc` 可以停止自己的重连。取消或超时后，仍可从多人游戏菜单手动加入。

## 安装与加载顺序

房主和所有玩家都要安装相同版本的模组，并按以下顺序启用：

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [RimWorld Multiplayer](https://steamcommunity.com/sharedfiles/filedetails/?id=3825809806)
3. **Multiplayer Quick Load**

**兼容性：** Quick Load 1.1.2 适配 RimWorld Multiplayer 0.61 和 0.62。使用 Multiplayer 0.60 时请保留 Quick Load 1.1.1。

**测试范围：** RimWorld 1.7.5041 + Multiplayer 0.62。房主与一名玩家通过密码房直连，已验证读档后自动重连、密码和端口保留，以及双方地图和游戏时钟同步。未测试 Steam 中继。
