# Monopoly Online

Online multiplayer Monopoly implementation built with a Unity WebGL client, a Node.js authoritative backend, and an Nginx layer for delivery and invite-link routing.

The project aims to reproduce core Monopoly gameplay on the web with lobby creation, real-time sync, and reconnect support, rather than stopping at a board-game mockup.

## Core Features

- Multiplayer Monopoly for `2-8` players
- Invite-link based lobby flow with no mandatory account system
- Authoritative server-side game rules
- WebSocket-based real-time communication
- Reconnection support
- Unity WebGL client for browser play
- Dockerized backend and Nginx hosting path

## Game Systems Covered

- property purchase, rent, and trading
- houses and hotels with even-building rules
- chance and community chest cards
- jail rules and release paths
- mortgage and unmortgage actions
- auctions for declined properties
- bankruptcy and player elimination

## Architecture

```text
Unity WebGL client
  -> REST lobby API
  -> WebSocket game channel
  -> Node.js authoritative game server
  -> Nginx for static hosting and invite-link routing
```

Main areas:

- `backend/`: Express, WebSocket server, game state, lobby manager
- `unity-client/`: Unity project and gameplay scripts
- `web/`: landing page and invite flow
- `nginx/`: static hosting and reverse-proxy config
- `docker-compose.yml`: production-style local stack

## Tech Stack

- Unity 2022.3 LTS
- WebGL
- Node.js + Express
- `ws` WebSocket server
- Nginx
- Docker Compose

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/kenshiro-17/Monopoly-WebGame.git
cd Monopoly-WebGame
```

### 2. Run the backend

```bash
cd backend
npm install
npm run dev
```

Backend default:

- `http://localhost:3000`

### 3. Build the Unity client

- open `unity-client/` in Unity 2022.3+
- switch to WebGL target
- build output into `unity-build/`

### 4. Serve the full stack with Docker

From the repo root:

```bash
docker compose up -d
```

This uses:

- backend container
- Nginx container serving the WebGL build and landing page

## REST API

| Method | Endpoint | Purpose |
| --- | --- | --- |
| `POST` | `/api/lobby/create` | create a game lobby |
| `POST` | `/api/lobby/join` | join a lobby |
| `GET` | `/api/lobby/:inviteCode` | fetch lobby state |
| `GET` | `/health` | service health |

## WebSocket Flow

Representative client actions include:

- `JOIN_LOBBY`
- `PLAYER_READY`
- `START_GAME`
- `ROLL_DICE`
- `BUY_PROPERTY`
- `BUILD_HOUSE`
- `PROPOSE_TRADE`
- `END_TURN`

Representative server messages include:

- `LOBBY_UPDATE`
- `GAME_STARTED`
- `GAME_STATE`
- `DICE_ROLLED`
- `PROPERTY_PURCHASED`
- `CARD_DRAWN`
- `GAME_OVER`

## Verification

Suggested checks after setup:

- create a lobby from the landing page
- join using the invite code from another browser session
- start a game with at least two players
- verify dice rolls and property state synchronize across clients
- refresh one client and confirm reconnect behavior still works

## Deployment Notes

- `nginx/nginx.conf` handles static serving and invite-link routing
- `docker-compose.yml` includes a backend healthcheck
- HTTPS can be added by updating the Nginx config and certificate path

## Why This Repo Matters

The interesting part is not just the board rules. It is the combination of:

- authoritative backend validation
- browser-friendly WebGL client delivery
- reconnect-aware real-time communication
- invite-link onboarding without accounts

That makes the repo more substantial than a local single-player board game build.

## Troubleshooting

### Landing page works but game client does not load

Check that the Unity WebGL build exists in `unity-build/` and that Nginx is mounting it correctly.

### Multiplayer sync fails

Inspect the backend WebSocket logs and confirm the Unity client is pointing at the correct `/ws` endpoint.

### Invite links do not resolve properly

Review the routing rules in `nginx/nginx.conf`.

## License

MIT
