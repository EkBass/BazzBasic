# BazzBot 0.5 · A Discord bot in BazzBasic

[BazzBot.bas](BazzBot.bas) reads mentions from one Discord text channel and sends Markdown replies or announcements. Each invocation runs one command and exits. A person, a script or an AI agent can decide what to write. The program itself uses the Discord REST API and needs no AI service, Discord SDK or background listener.

This directory is a standalone snapshot of version 0.5. You can copy it out of the examples tree. The optional [SKILL.md](SKILL.md) gives an agent a short operating guide.

## Try it on Windows

1. Install BazzBasic and make `BazzBasic.exe` available on your PATH. Open PowerShell in this directory. Run `BazzBasic.exe BazzBot.bas --help` to check the interpreter without contacting Discord.
2. Create a bot in the [Discord Developer Portal](https://discord.com/developers/applications) and install it on a test server. Give it **View Channel**, **Read Message History** and **Send Messages** in a test text channel. Enable Developer Mode in Discord to copy the bot's user ID and the channel ID.
3. Create the local folders and copy the [settings template](config.example) once. These commands preserve an existing configuration.

```powershell
$homeDir = Join-Path $env:LOCALAPPDATA 'BazzBot'
New-Item -ItemType Directory -Force -Path $homeDir, "$homeDir\outbox", "$homeDir\sent" | Out-Null
if (!(Test-Path "$homeDir\config.ini")) {
    Copy-Item .\config.example "$homeDir\config.ini"
}
notepad "$homeDir\config.ini"
```

4. Fill in `BOT_ID` and `CHANNEL_ID` with the two decimal IDs. Leave both IDs unquoted. The defaults keep sent copies for 30 calendar days (`KEEP_DAYS=30`, range 1–3650) and include up to ten earlier turns (`CONTEXT_DEPTH=10`, range 0–100).
5. Create `%LOCALAPPDATA%\BazzBot\.env` in a text editor. Enter `DISCORD_BOT_TOKEN=` followed by the bot token, without quotes or a `Bot ` prefix. Save as UTF-8 and check that the filename has no extra `.txt` extension. Keep the token out of prompts, logs and version control.
6. Mention the bot using Discord's mention picker, then run the following command.

```powershell
BazzBasic.exe BazzBot.bas --inbox
```

An empty array `[]` means the scan found no pending mentions. If you expected a message, check the channel ID, mention and [channel permissions](https://docs.discord.com/developers/resources/message#get-channel-messages). Discord can return an empty list when the bot lacks permission to read history.

## Follow one conversation

A follow-up might produce this JSON. IDs are strings so large Discord identifiers retain every digit.

```json
[
  {
    "id": "103",
    "author_id": "42",
    "author": "Alex",
    "content": "Can I use a string as the key?",
    "context": [
      {"id":"101","author_id":"42","author":"Alex","content":"How do I declare an array?"},
      {"id":"102","author_id":"43","author":"BazzBot","content":"Try DIM names$."}
    ]
  }
]
```

Use the **top-level message ID** for the reply. In this example, save the following text in `%LOCALAPPDATA%\BazzBot\outbox\103.md`.

````markdown
Yes. Here is a string key in BazzBasic.

```basic
DIM names$
names$("captain") = "Alex"
PRINT names$("captain")
```
````

Replace the example ID with a real pending ID in both the filename and command. The following command sends the reply immediately.

```powershell
BazzBasic.exe BazzBot.bas --reply 103.md
```

Check for `"success":true` and a returned Discord message ID. A successful reply marks the original message handled. Run `--inbox` again to see what remains.

## Command reference

Append one command to `BazzBasic.exe BazzBot.bas`. Running without arguments prints help.

| Command | Effect |
|---|---|
| `--inbox` | Clean the archive and list pending mentions, newest first. Reading leaves them pending. |
| `--reply ID.md` | Check the target mention again and send a reply from the outbox. |
| `--ack ID` | Mark a mention handled without sending a reply. |
| `--post news.md` | Send a new standalone message from the outbox. Each call creates a new post. |
| `--clean` | Remove expired, unchanged archive copies locally. |
| `--ban USER_ID 7 "Repeated spam"` | Ignore a user locally for seven 24-hour periods. Use `forever` for an indefinite block. |
| `--unban USER_ID` | End a local block. |
| `--banlist` | List active blocks and their reasons. |
| `--help` | Show command syntax. |

Use plain UTF-8 Markdown files in `outbox`. Pass only the filename. A post filename may contain ASCII letters, digits, underscores and hyphens before `.md`. Replies use digits only. Empty drafts and drafts over 2,000 UTF-16 code units are rejected before sending. Line breaks count and some emoji take two units. Shorten long replies or link to a guide. BazzBot disables mention notifications in outgoing messages.

## How the example works

- **Finding mentions.** The first scan reads up to 100 recent messages. Later scans page back to the saved boundary or oldest pending mention. BazzBot checks the Discord `mentions` array and ignores bots and webhooks. A reply is eligible only when Discord includes the bot in that array.
- **Reading context.** The program follows same-channel reply references, reuses cached messages and fetches missing parents by ID. Context is oldest first. Deleted, inaccessible or blocked messages can shorten it. Set the depth to zero to skip it.
- **Sending.** `ASJSON` escapes the draft. `HTTPPOST` sends it to the [Create Message endpoint](https://docs.discord.com/developers/resources/message#create-message). The program checks the returned channel, author and reply target before recording success.
- **Keeping state.** Use one process at a time. Copies run under the same Windows account share the same local BazzBot folder. Use a separate Windows profile for an independent test setup. Channel-specific files keep the cursor, handled IDs, archive receipts and moderation history.
- **Archiving.** After confirmation the program verifies a copy in `sent` before removing an unchanged draft. Cleanup uses the local calendar date, recorded filename and checksum. It leaves edited copies, drafts, receipts and Discord messages alone.
- **Local moderation.** Use the author's `author_id` for blocks. They affect only this bot on the configured channel. Discord membership and permissions stay unchanged. Expired blocks leave the active list. The private `moderation-CHANNEL_ID.jsonl` journal retains reasons and time intervals so messages written during a block stay hidden. Report each change privately to the administrator. The program returns a reminder, and the operator delivers the report.

## Troubleshooting

| Result | What to check |
|---|---|
| `CONFIG_DIR_MISSING` | Check which LOCALAPPDATA the current environment uses. A sandbox may use a different directory. |
| `CONFIG_FILE_MISSING` or `CONFIG_INVALID` | Check the name `config.ini`, both IDs and the numeric ranges above. |
| `TOKEN_MISSING` | Check the local filename and key without printing the secret. |
| `MESSAGE_TOO_LONG` | Use the returned length and limit to shorten the draft. |
| `DISCORD` | Inspect the returned Discord error code and channel permissions. |
| `SEND_UNCERTAIN` or an interrupted send | Inspect the channel before retrying. If the reply arrived, use `--ack` only if it is still pending. |
| `SENT_ARCHIVE_FAILED` | The message was sent. Check the local archive and preserve the draft. Do not send it again. |

The two empty files in `ext_docs` are placeholders from the sample project. Supply your own privacy policy and terms if your deployment needs them.
