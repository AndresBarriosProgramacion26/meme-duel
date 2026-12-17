# Meme Duel Bot

Meme Duel uses Discord's own onboarding prompts at join time. Choose one or more languages, then optionally choose what you would like to do. Use the button in #start-here or `/roles` to update your roles. Use **Channels & Roles** in Discord to change channel visibility.

| Command | What it does |
| --- | --- |
| `/help` · `/server` | Show the quick start or community links privately |
| `/roles` | Select languages and participation roles for your own account |
| `/card` · `/deck` | Look up cards and decks using the game data |
| `/duel` | Find an opponent for a private LAN session |
| `/poll` | Post a time-limited poll with two to four options |

The last two commands are restricted to general, playtest and language chats. Keep room credentials and personal information out of public posts.

## Development

Use Node 24 or newer. From the repository root, run `npm ci --prefix community/bot --ignore-scripts` and `node --test community/bot/test/*.test.mjs`. Tests use fixtures and game data without Discord credentials. The optional generated `arena/out/guide/library.json` adds reviewed card effects. Generate it with `cargo run --locked -p meme-duel-arena --bin meme-lab -- catalog arena/out/guide`.

## Operations

The bot uses only the Guilds gateway intent. It does not subscribe to chat or member lists. Keep its highest role below staff and above the exact roles listed in [server.json](server.json). These are public identifiers. The bot refuses self-service updates if a registered role gains permissions, an explicit channel grant or an unexpected identity. Role changes only target the person who used the command.

Run only a reviewed deployment in a restricted directory separate from pull request checkouts. Keep credentials outside the repository. On Windows, use [Connect-Token.ps1](windows/Connect-Token.ps1) with `-ApplicationId` and a restricted `-PrivateDir`. The form verifies the bot identity and saves a current-user DPAPI file. Run [Start-Bot.ps1](windows/Start-Bot.ps1) from the deployment with `-Node` pointing to node.exe and the same `-PrivateDir`. Use `-Mode check` to verify access, `-Mode setup` to publish commands and update the welcome panel, then `-Mode serve` to listen. Never put the token in a command line, GitHub secret or issue. Only run setup for the dedicated app. Setup replaces that app's guild commands.

GitHub notifications are independent of the running bot. The Actions secret `MEME_DUEL_DISCORD_WEBHOOK` points only at #github-updates. The unprivileged PR workflow passes no files, secrets or executable content to the sender. The sender checks PR metadata with the GitHub API and only runs trusted code. To rotate a webhook, replace the secret, test the manual workflow on main, then retire the previous webhook.
