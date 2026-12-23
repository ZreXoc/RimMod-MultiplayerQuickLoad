# Multiplayer Quick Load

[简体中文](README.md) · English

In RimWorld Multiplayer, loading a save closes the room. Every time you reload, the host has to set up the room again, and everyone else has to go back to the server browser to find it and rejoin.

With this mod, **the host can load a save right from the game menu, and everyone else reconnects automatically**.

## Hosting? Load a save just like in single-player

Press `Esc`, choose **Load multiplayer save** below **Save**, then pick a save and confirm. **You’ll lose any unsaved progress**, so save first if you want to keep it.

![Host’s Esc menu with Load multiplayer save below Save](Screenshots/host-en.png)

The save picker still comes from RimWorld or a mod such as RimSaves. The room stays open while Quick Load checks the save and waits for any active Multiplayer autosave to finish. Closing the message won’t stop the check. The room then reopens with the same settings.

Only the player hosting the game can do this. Dedicated servers and commitment mode aren’t supported.

## Other players: wait for the game to reconnect

Your game reconnects automatically after 2 seconds. Click **Reconnect now** to skip the countdown. Multiplayer keeps trying while the host loads. If a connection attempt fails temporarily, Quick Load waits 4 seconds before trying again. No new attempts start after 5 minutes.

![Waiting for the host to reload, with options to reconnect now or cancel](Screenshots/wait-en.png)

Click **Cancel** or press `Esc` to stop reconnecting. If you cancel or the connection times out, you can still join manually from the Multiplayer menu.

## Installation and load order

The host and all players need the same mod version. Enable the mods in this order:

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [RimWorld Multiplayer](https://steamcommunity.com/sharedfiles/filedetails/?id=3825809806)
3. **Multiplayer Quick Load**

**Compatibility:** Quick Load 1.1.1 supports RimWorld Multiplayer 0.60. Patch installation and reload notification logic were verified in the RimWorld 1.7.5041 runtime. A two-player session on 0.60 hasn’t been tested yet.

On Multiplayer 0.58, one host and one guest tested repeated reloads, automatic reconnection and cancellation over a password-protected direct connection. Steam relay hasn’t been tested.
