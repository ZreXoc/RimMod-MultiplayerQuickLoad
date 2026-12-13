# Multiplayer Quick Load

[简体中文](README.md) · English

In RimWorld Multiplayer, loading a save closes the room. Every time you reload, the host has to set up the room again, and everyone else has to go back to the server browser to find it and rejoin.

With this mod, **the host can load a save right from the game menu, and everyone else reconnects automatically**.

## Hosting? Load a save just like in single-player

Press `Esc`, choose **Load multiplayer save** below **Save**, then pick a save and confirm. **You’ll lose any unsaved progress**, so save first if you want to keep it.

![Host’s Esc menu with Load multiplayer save below Save](Screenshots/host-en.png)

The room stays open while the mod checks the save. If the check passes, the mod reopens the room with the same settings. Closing the status message won’t stop the check.

Only the player hosting the game can do this. Dedicated servers and commitment mode aren’t supported.

## Other players: wait for the game to reconnect

When the host loads a save, you’ll see the message below. Your game will try to reconnect when the countdown ends. If the room isn’t ready yet, it’ll keep trying for up to 5 minutes.

![Waiting for the host to reload, with four seconds until the first reconnect attempt](Screenshots/wait-en.png)

Click **Cancel** or press `Esc` to stop reconnecting. If you cancel or the connection times out, you can still join manually from the Multiplayer menu.

## Installation and load order

The host and all players need the same mod version. Enable the mods in this order:

1. [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
2. [RimWorld Multiplayer](https://steamcommunity.com/sharedfiles/filedetails/?id=3825809806)
3. **Multiplayer Quick Load**

**Tested with:** RimWorld 1.7.5028 and RimWorld Multiplayer 0.55. In a direct connection test, the host loaded a save and the other player reconnected automatically.
