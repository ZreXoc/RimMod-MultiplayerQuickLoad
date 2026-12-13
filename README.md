# Multiplayer Quick Load · 联机读档

简体中文 · [English](README.en.md)

当使用 RimWorld Multiplayer 联机时，房主读档会自动解散房间。房主需要重新手动开房，其他玩家需要重新回到房间列表，非常麻烦。

装上这个模组后，**房主可以直接读档，而其他玩家会自动重连**。

## 房主：像单人游戏一样读档

按 `Esc`，点击「保存」下方的 **联机读档**，选中要读的存档并确认。**未保存的进度会丢失**，想保留当前进度的话，记得先保存。

![房主的 Esc 菜单，保存下方是「联机读档」](Screenshots/host-zh.png)

模组会先检查存档，检查通过后才会解散房间，按原设置重新开房。检查期间房间仍然在线，关掉提示也不会中断检查。

只有在游戏里开房的房主能使用这个入口。专用服务器和承诺模式不支持联机读档。

## 其他玩家：等游戏自动重连

房主读档时，你会看到下面的提示。倒计时结束后游戏会自动尝试重连。如果房间还没开好，游戏会继续重试，最长等 5 分钟。

![等待房主读档，4 秒后开始第 1 次重连](Screenshots/wait-zh.png)

![重新连接后加载世界的进度条](Screenshots/reconnect-zh.png)

点 **取消** 或按 `Esc` 可以停止自己的重连。取消或超时后，仍可从多人游戏菜单手动加入。

## 安装与加载顺序

房主和所有玩家都要安装相同版本的模组，并按以下顺序启用：

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [RimWorld Multiplayer](https://steamcommunity.com/sharedfiles/filedetails/?id=3825809806)
3. **Multiplayer Quick Load**

**测试范围：** RimWorld 1.7.5028 + RimWorld Multiplayer 0.55，已通过房主与一名玩家直连读档、自动重连测试。
