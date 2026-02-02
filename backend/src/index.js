/**
 * Monopoly Game Server - Entry Point
 * Authoritative multiplayer game server with WebSocket support
 */

import express from 'express';
import cors from 'cors';
import { createServer } from 'http';
import { WebSocketServer } from 'ws';
import { LobbyManager } from './lobby/LobbyManager.js';
import { GameManager } from './game/GameManager.js';
import { ConnectionHandler } from './network/ConnectionHandler.js';

const PORT = process.env.PORT || 3000;
const app = express();

// Middleware
app.use(cors());
app.use(express.json());

// Create HTTP server
const server = createServer(app);

// Create WebSocket server
const wss = new WebSocketServer({ server, path: '/ws' });

// Initialize managers
const lobbyManager = new LobbyManager();
const gameManager = new GameManager();
const connectionHandler = new ConnectionHandler(wss, lobbyManager, gameManager);

// REST API Routes
app.get('/health', (req, res) => {
  res.json({ status: 'ok', timestamp: Date.now() });
});

// Create a new game lobby
app.post('/api/lobby/create', (req, res) => {
  try {
    const { hostName, maxPlayers = 8 } = req.body;
    const lobby = lobbyManager.createLobby(hostName, Math.min(maxPlayers, 8));
    const host = lobby.players[0];
    res.json({
      success: true,
      lobbyId: lobby.id,
      inviteCode: lobby.inviteCode,
      sessionToken: host ? host.sessionToken : null,
      inviteLink: `${req.protocol}://${req.get('host')}/join/${lobby.inviteCode}`
    });
  } catch (error) {
    res.status(400).json({ success: false, error: error.message });
  }
});

// Join a lobby via invite code
app.post('/api/lobby/join', (req, res) => {
  try {
    const { inviteCode, playerName } = req.body;
    const result = lobbyManager.joinLobby(inviteCode, playerName);
    res.json({
      success: true,
      lobbyId: result.lobbyId,
      playerId: result.playerId,
      sessionToken: result.sessionToken
    });
  } catch (error) {
    res.status(400).json({ success: false, error: error.message });
  }
});

// Get lobby info
app.get('/api/lobby/:inviteCode', (req, res) => {
  try {
    const lobby = lobbyManager.getLobbyByInviteCode(req.params.inviteCode);
    if (!lobby) {
      return res.status(404).json({ success: false, error: 'Lobby not found' });
    }
    res.json({
      success: true,
      lobby: lobby.getPublicInfo()
    });
  } catch (error) {
    res.status(400).json({ success: false, error: error.message });
  }
});

// Start the server
server.listen(PORT, () => {
  console.log(`🎲 Monopoly Game Server running on port ${PORT}`);
  console.log(`   WebSocket: ws://localhost:${PORT}/ws`);
  console.log(`   REST API: http://localhost:${PORT}/api`);
});

export { app, server, wss };
