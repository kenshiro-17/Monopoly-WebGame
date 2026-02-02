# Monopoly Online - Multiplayer Web Game

A full-featured online multiplayer Monopoly game supporting up to 8 players, built with Unity WebGL and Node.js backend.

## 🎮 Features

- **Classic Monopoly Rules**: All original game mechanics including:
  - Property buying, renting, and trading
  - Houses and hotels with even building rule
  - Chance and Community Chest cards
  - Jail system (pay, roll doubles, or use card)
  - Mortgaging properties
  - Auctions when properties are declined
  - Bankruptcy and elimination

- **Multiplayer**: 2-8 players per game
- **No Account Required**: Instant play with invite links
- **Cross-Platform**: Works on any device with a web browser
- **Real-time Sync**: WebSocket-based communication
- **Reconnection Support**: Resume if disconnected

## 🏗️ Architecture

```
┌─────────────────┐     ┌─────────────────┐
│  Unity WebGL    │────▶│   Nginx (Web)   │
│    Client       │     │                 │
└─────────────────┘     └────────┬────────┘
                                 │
                        ┌────────▼────────┐
                        │  Node.js Server │
                        │   (Game Logic)  │
                        └─────────────────┘
```

### Backend (Node.js)
- **Express**: REST API for lobby management
- **WebSocket (ws)**: Real-time game communication
- **Authoritative Server**: All game logic validated server-side

### Frontend (Unity WebGL)
- **Universal Render Pipeline**: Modern graphics
- **Responsive UI**: Works on desktop and mobile
- **Animations**: Smooth token movement, dice rolling

## 🚀 Quick Start

### Prerequisites
- Node.js 18+ (for backend)
- Unity 2022.3 LTS (for building client)
- Docker & Docker Compose (for deployment)

### Development Setup

#### Backend
```bash
cd backend
npm install
npm run dev
```

Server runs on `http://localhost:3000`

#### Unity Client
1. Open `unity-client` in Unity 2022.3+
2. Install required packages (TextMeshPro, etc.)
3. Build for WebGL to `unity-build` folder

### Production Deployment

1. Build Unity WebGL:
   - Target: WebGL
   - Output: `./unity-build/`

2. Deploy with Docker:
```bash
docker-compose up -d
```

3. For HTTPS (recommended):
   - Update domain in `nginx/nginx.conf`
   - Run certbot for SSL certificate
   - Uncomment HTTPS server block

## 📁 Project Structure

```
monopoly-game/
├── backend/
│   ├── src/
│   │   ├── index.js           # Server entry point
│   │   ├── game/
│   │   │   ├── GameManager.js # Game lifecycle
│   │   │   ├── GameState.js   # Game state & rules
│   │   │   ├── Player.js      # Player model
│   │   │   └── Property.js    # Property model
│   │   ├── lobby/
│   │   │   ├── Lobby.js       # Lobby model
│   │   │   └── LobbyManager.js
│   │   ├── network/
│   │   │   └── ConnectionHandler.js
│   │   └── shared/
│   │       └── GameConstants.js
│   ├── package.json
│   └── Dockerfile
│
├── unity-client/
│   └── Assets/
│       └── Scripts/
│           ├── GameController.cs
│           ├── Game/
│           ├── Network/
│           ├── Shared/
│           ├── UI/
│           ├── Animation/
│           └── Audio/
│
├── web/
│   └── index.html             # Landing page
│
├── nginx/
│   ├── nginx.conf
│   └── mime.types
│
├── docker-compose.yml
└── README.md
```

## 🎯 API Endpoints

### REST API

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/lobby/create` | Create new game lobby |
| POST | `/api/lobby/join` | Join existing lobby |
| GET | `/api/lobby/:inviteCode` | Get lobby info |
| GET | `/health` | Health check |

### WebSocket Messages

#### Client → Server
- `JOIN_LOBBY` - Join a lobby
- `PLAYER_READY` - Toggle ready status
- `START_GAME` - Start game (host only)
- `ROLL_DICE` - Roll dice
- `BUY_PROPERTY` - Buy current property
- `AUCTION_BID` - Place auction bid
- `BUILD_HOUSE` - Build house/hotel
- `SELL_HOUSE` - Sell house/hotel
- `MORTGAGE_PROPERTY` - Mortgage property
- `UNMORTGAGE_PROPERTY` - Unmortgage
- `PROPOSE_TRADE` - Propose trade
- `RESPOND_TRADE` - Accept/reject trade
- `PAY_JAIL_FINE` - Pay $50 to leave jail
- `USE_JAIL_CARD` - Use Get Out of Jail card
- `DECLARE_BANKRUPTCY` - Declare bankruptcy
- `END_TURN` - End current turn
- `CHAT_MESSAGE` - Send chat message

#### Server → Client
- `LOBBY_UPDATE` - Lobby state changed
- `GAME_STARTED` - Game has started
- `GAME_STATE` - Full game state
- `DICE_ROLLED` - Dice roll result
- `PLAYER_MOVED` - Player movement
- `PROPERTY_PURCHASED` - Property bought
- `AUCTION_STARTED` / `AUCTION_UPDATE` / `AUCTION_ENDED`
- `CARD_DRAWN` - Chance/Community Chest
- `TRADE_PROPOSED` / `TRADE_COMPLETED`
- `PLAYER_BANKRUPT` - Player eliminated
- `GAME_OVER` - Game ended

## 🎲 Game Rules Implemented

### Properties
- 22 color properties in 8 groups
- 4 railroads ($25-$200 rent based on count)
- 2 utilities (4x or 10x dice roll)
- Monopoly bonus (2x rent without houses)
- Houses (1-4) and Hotels
- Even building rule enforced
- Mortgaging at 50% value

### Special Spaces
- GO - Collect $200 (exact landing optional)
- Jail - Just Visiting or In Jail
- Free Parking - No action
- Go To Jail - Go directly to jail
- Tax spaces - $200 Income Tax, $100 Luxury Tax

### Cards
- 16 Chance cards
- 16 Community Chest cards
- Get Out of Jail Free cards (tradeable)

### Bankruptcy
- Owed to bank: All properties return to bank
- Owed to player: Assets transfer to creditor

## 🔧 Configuration

Environment variables (backend):
```
PORT=3000
NODE_ENV=production
WS_HEARTBEAT_INTERVAL=30000
LOBBY_CLEANUP_INTERVAL=300000
```

## 📝 License

MIT License - Feel free to use and modify!

## 🤝 Contributing

Contributions welcome! Please read the contributing guidelines first.
