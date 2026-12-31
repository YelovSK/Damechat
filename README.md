# Damechat

A small self-hosted chat app for role play with language models. One user, any OpenAI-compatible API, no plugins.

![A chat with its branches and settings next to it](docs/chat.png)

<img src="docs/chats.png" width="77%" alt="All chats by character, with their branches as trees"> <img src="docs/phone.png" width="22%" alt="A chat on a phone">

- Chats are trees. Rerolls and branches share their history, and every branch knows where it split off.
- Several models can answer the same message at once, as alternates to swipe through.
- A model can also write your side: it puts a message into the box, following your instructions if you give any.
- The server writes the replies, so closing the browser doesn't interrupt them.
- Old messages are summarized automatically. Summaries can be edited, and only apply to branches that contain what they cover.
- The exact prompt can be inspected at any time.
- Can be installed as an app from the browser, which needs HTTPS.
- Shows what every model costs over time. Deleting a chat doesn't change that.
- Reads SillyTavern character cards (PNG or JSON), including their lorebooks.
- Imports whole SillyTavern folders: characters with their chats and swipes. Branches are merged back into one chat, and chats you never wrote in are left out.

## Running

Copy `docker-compose.yml` to the machine it should run on and start it. Run the same again to update:

```
docker compose pull
docker compose up -d
```

Every push to `main` that passes the tests publishes a new image. To build it yourself instead, you need Linux, because the server is compiled to native code. Install what [development](#development) needs along with `clang`, start Docker, and run:

```
cd client && pnpm install && pnpm build
cd ../server && dotnet publish Damechat.Server --os linux -t:PublishContainer -p:ContainerRepository=ghcr.io/yelovsk/damechat
```

Open port 8080, add a connection and a model under Settings, and set a default model.

**There is no login unless you set a password.** Anyone who can reach the port can read the chats and spend your API credits. To set one, uncomment `Password` in `docker-compose.yml`, or mount a Docker secret named `Password`. Changing it logs everyone out.

Without HTTPS the password crosses the network readable, so even with one, keep the port on your LAN or behind a VPN, or put a reverse proxy with HTTPS in front. API keys are stored unencrypted in the database.

Everything is in `/data`: a SQLite file, the original avatar images in `avatars`, and in `keys` what logins are encrypted with. The database is backed up next to itself before a new version changes its schema.

## Development

Needs the .NET 11 SDK, Node 22 and pnpm.

```
cd server && dotnet run --project Damechat.Server
cd client && pnpm install && pnpm start
```

The client runs on port 4200 and forwards `/api` to the server. Run the tests with `dotnet test` in `server/` and `pnpm test` in `client/`.

`node dev/seed.mjs` fills the running server with made-up characters and chats. `node dev/screenshots.mjs` retakes the screenshots above with the same data. It needs Chrome, and starts a server of its own.

After changing an entity, add a version with the schema change to `Migrations` in `server/Damechat.Server/Data/DatabaseSetup.cs`. The server applies it on start.

## Architecture

- `server/Damechat.Core`: entities and all logic that needs no database or network: the message tree, prompt building, lore matching, summary planning, card reading, thumbnails. Its only dependency is PhotoSauce, for the images.
- `server/Damechat.Server`: everything that touches the outside.
  - `Features/`: one folder per feature, with its endpoints, DTOs and services. Plain create/read/update/delete talks to the database right in the endpoints; anything with rules has a service.
  - `Completions/`: the client for OpenAI-compatible APIs, behind `ICompletionClient`. Prompts go through `MeteredCompletions`, which logs what they cost.
  - `Data/`: the database, how entities map to it, and migrations.
- `server/Damechat.Tests`: unit tests for Core, and API tests that run the real server with only the model faked.
- `client/src/app`:
  - `api/`: talks to the server.
  - `state/`: what more than one part of the screen needs, such as the open chat and the picked models.
  - `ui/`: building blocks that know nothing about chats: panels, tabs, dialogs, toasts.
  - `frame/`: what surrounds every page: sidebar, details panel, status bar. A page fills the details panel with `<ng-template appDetails>`.
  - `pages/`: one folder per page.
- `client/src/styles.css`: the whole look. Tailwind's own colors are turned off, so templates can only use the ones defined there. Buttons, inputs and the like are utilities in the same file.

### Messages and branches

A `Message` points to its parent. A `Branch` is a named pointer to its latest message (the head), and its history is the path from there to the root. Where two branches split is computed from the tree, never stored.

- Assistant messages with the same parent are alternates. Only the head can be swiped; continuing from anything earlier takes a new branch.
- Editing changes the message in place, for every branch that contains it.
- Deleting a branch deletes the messages no other branch needs. Deleting a message is refused while another branch needs it.
- A `Summary` belongs to a message and stands in for everything up to it, so branches inherit summaries the same way they inherit messages.

### How a reply is written

1. `ReplyService` saves the user's message and one empty reply per model, then hands each reply to `ReplyRunner`.
2. `ReplyRunner` runs a `ReplyWriter` in the background. `ConversationReader` loads the path, `PromptBuilder` turns it into a prompt, and the text is streamed into a `LiveReply`.
3. Clients follow any number of live replies through `GET /api/replies/stream?id=1&id=2`. Every connection starts with the text so far, so reconnecting needs no bookkeeping.
4. The finished message is saved, then `SummaryWorker` checks whether the history has outgrown its summary.

When a model writes the user's message instead, `Impersonator` streams it straight back in the response. Nothing is saved, and it stops when the client disconnects.

To add something to the prompt, add a block to `PromptBuilder.SystemBlocks`.

## License

[MIT](LICENSE)
