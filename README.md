# Minecraft Death Counter

**English** | [Türkçe](README.tr.md)

Counts how many times each player dies in Minecraft and shows it on your stream. Works with OBS and Streamlabs Desktop.

**No counting by hand, and setup takes only a few minutes.**

![The counter on stream](docs/overlay.png)

- **Counts automatically:** When someone dies, the number goes up by itself. You don't touch anything during the stream.
- **Ready in a few minutes:** It is one small `.exe`. Download it, open it, paste the address into OBS.
- **Customizable:** Give players a display name and a color; change the font, title and background opacity.
- **Nothing to install on the server:** No mods or plugins. It is used the same way on Realms, rented servers, LAN and single player.
- **English and Turkish:** The app starts in Turkish. Switch to English with the box at the bottom right of the window.

## Setup (a few minutes)

1. Download `OlumSayaci.zip` from the [latest release](../../releases/latest) and extract it to a folder. (*Ölüm sayacı* is Turkish for *death counter*.)
2. Open `OlumSayaci.exe`. If Windows shows a warning, choose **More info > Run anyway**. It appears because the file is not signed.
3. Pick **English** at the bottom right of the window.
4. Add a new **Browser** source in OBS or Streamlabs:
   - URL: `http://localhost:5252/`
   - Width: `420`, height: `500`
5. In the **Appearance** tab, click **Test death effect**. If the counter reacts on stream, you are ready.

When you close the window, the counter keeps running in the hidden icons (**^**) next to the clock. Click the skull icon for settings, right-click it to quit.

## Settings

| Players | Appearance |
|---|---|
| ![Players tab](docs/players.png) | ![Appearance tab](docs/appearance.png) |

## How does it work?

When someone dies, Minecraft writes it in the chat, and the chat is saved to the `latest.log` file on the streamer's computer. The counter reads that file. It sends nothing to the internet.

So:

- The counter must run on the **same computer** as the streamer's Minecraft.
- Deaths that happen while the streamer is not in the game are not counted. You can add them by hand in the settings.
- Only **Java Edition** is supported, not Bedrock.
- The game language must be **English or Turkish**.
- It cannot count on servers that hide or change death messages.

## Something wrong?

| Problem | Fix |
|---|---|
| The number does not go up | In the **Connection** tab, check that the right log is being read. If not, use **Choose file** to pick `logs\latest.log` in your game folder. |
| Nothing shows on stream | Check that the counter is open, then refresh the browser source. |
| Pets are counted too | Tick **Only count players in this list**. |

Counts and settings are kept in `veri.json` next to the exe.

## Building from source

Run `kaynak\derle.bat` on Windows. It uses the compiler that comes with Windows, so there is nothing else to install.

## License

[MIT](LICENSE)

---

Not an official Minecraft product. Not associated with Mojang or Microsoft.
