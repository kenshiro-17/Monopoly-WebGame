/**
 * WebSocket Connection Handler
 * Manages all WebSocket connections and message routing
 */

import { v4 as uuidv4 } from 'uuid';
import { MessageType, GamePhase, TurnPhase } from '../shared/GameConstants.js';

export class ConnectionHandler {
  constructor(wss, lobbyManager, gameManager) {
    this.wss = wss;
    this.lobbyManager = lobbyManager;
    this.gameManager = gameManager;
    
    // Connection maps
    this.connections = new Map(); // sessionToken -> WebSocket
    this.socketToSession = new Map(); // WebSocket -> sessionToken
    this.sessionToPlayer = new Map(); // sessionToken -> { playerId, lobbyId, gameId }
    
    // Heartbeat interval
    this.heartbeatInterval = 30000;
    
    this.setupWebSocketServer();
  }

  /**
   * Setup WebSocket server event handlers
   */
  setupWebSocketServer() {
    this.wss.on('connection', (ws, req) => {
      console.log('New WebSocket connection');
      
      // Set up connection
      ws.isAlive = true;
      ws.connectionId = uuidv4();
      
      // Handle incoming messages
      ws.on('message', (data) => {
        try {
          const message = JSON.parse(data.toString());
          this.handleMessage(ws, message);
        } catch (error) {
          this.sendError(ws, 'Invalid message format');
        }
      });

      // Handle pong (heartbeat response)
      ws.on('pong', () => {
        ws.isAlive = true;
      });

      // Handle close
      ws.on('close', () => {
        this.handleDisconnect(ws);
      });

      // Handle errors
      ws.on('error', (error) => {
        console.error('WebSocket error:', error);
        this.handleDisconnect(ws);
      });
    });

    // Setup heartbeat
    setInterval(() => {
      this.wss.clients.forEach((ws) => {
        if (ws.isAlive === false) {
          return ws.terminate();
        }
        ws.isAlive = false;
        ws.ping();
      });
    }, this.heartbeatInterval);
  }

  /**
   * Handle incoming WebSocket message
   */
  handleMessage(ws, message) {
    const { type, data } = message;

    switch (type) {
      case MessageType.CONNECT:
        this.handleConnect(ws, data);
        break;

      case MessageType.RECONNECT:
        this.handleReconnect(ws, data);
        break;

      case MessageType.PING:
        this.send(ws, { type: MessageType.PONG, timestamp: Date.now() });
        break;

      // Lobby messages
      case MessageType.PLAYER_READY:
        this.handlePlayerReady(ws, data);
        break;

      case MessageType.START_GAME:
        this.handleStartGame(ws);
        break;

      case MessageType.CHAT_MESSAGE:
        this.handleChatMessage(ws, data);
        break;

      // Game action messages
      case MessageType.ROLL_DICE:
      case MessageType.BUY_PROPERTY:
      case MessageType.AUCTION_BID:
      case MessageType.PAY_RENT:
      case MessageType.BUILD_HOUSE:
      case MessageType.SELL_HOUSE:
      case MessageType.MORTGAGE_PROPERTY:
      case MessageType.UNMORTGAGE_PROPERTY:
      case MessageType.PAY_BAIL:
      case MessageType.USE_GET_OUT_OF_JAIL:
      case MessageType.TRADE_OFFER:
      case MessageType.TRADE_ACCEPT:
      case MessageType.TRADE_REJECT:
        this.handleGameAction(ws, type, data);
        break;

      default:
        this.sendError(ws, `Unknown message type: ${type}`);
    }
  }

  /**
   * Handle new connection with session token
   */
  handleConnect(ws, data) {
    const { sessionToken, lobbyId, playerId } = data;

    if (!sessionToken || !lobbyId || !playerId) {
      this.sendError(ws, 'Missing connection data');
      return;
    }

    // Validate session
    const lobby = this.lobbyManager.getLobby(lobbyId);
    if (!lobby) {
      this.sendError(ws, 'Lobby not found');
      return;
    }

    const player = lobby.players.find(p => p.id === playerId && p.sessionToken === sessionToken);
    if (!player) {
      this.sendError(ws, 'Invalid session');
      return;
    }

    // Store connection
    this.connections.set(sessionToken, ws);
    this.socketToSession.set(ws, sessionToken);
    this.sessionToPlayer.set(sessionToken, { playerId, lobbyId, gameId: null });

    // Update player connection status
    player.updateConnection(true);

    // Send current lobby state
    this.send(ws, {
      type: MessageType.CONNECT,
      success: true,
      lobby: lobby.getPublicInfo(),
      playerId
    });

    // Notify other players
    this.broadcastToLobby(lobbyId, {
      type: MessageType.PLAYER_JOINED,
      player: player.getPublicInfo()
    }, ws);

    console.log(`Player ${player.name} connected to lobby ${lobby.inviteCode}`);
  }

  /**
   * Handle reconnection
   */
  handleReconnect(ws, data) {
    const { sessionToken } = data;

    if (!sessionToken) {
      this.sendError(ws, 'Missing session token');
      return;
    }

    const sessionData = this.sessionToPlayer.get(sessionToken);
    if (!sessionData) {
      this.sendError(ws, 'Invalid session');
      return;
    }

    // Close old connection if exists
    const oldWs = this.connections.get(sessionToken);
    if (oldWs && oldWs !== ws) {
      oldWs.close();
    }

    // Update connection
    this.connections.set(sessionToken, ws);
    this.socketToSession.set(ws, sessionToken);

    const { playerId, lobbyId, gameId } = sessionData;

    // Get current state
    if (gameId) {
      const game = this.gameManager.getGame(gameId);
      if (game) {
        const player = game.players.find(p => p.id === playerId);
        if (player) {
          player.updateConnection(true);
        }

        this.send(ws, {
          type: MessageType.RECONNECT,
          success: true,
          gameState: game.getFullState(),
          playerId
        });

        this.broadcastToGame(gameId, {
          type: MessageType.PLAYER_JOINED,
          playerId,
          reconnected: true
        }, ws);

        return;
      }
    }

    // Fall back to lobby state
    const lobby = this.lobbyManager.getLobby(lobbyId);
    if (lobby) {
      const player = lobby.players.find(p => p.id === playerId);
      if (player) {
        player.updateConnection(true);
      }

      this.send(ws, {
        type: MessageType.RECONNECT,
        success: true,
        lobby: lobby.getPublicInfo(),
        playerId
      });
    } else {
      this.sendError(ws, 'Session expired');
    }
  }

  /**
   * Handle disconnect
   */
  handleDisconnect(ws) {
    const sessionToken = this.socketToSession.get(ws);
    if (!sessionToken) return;

    const sessionData = this.sessionToPlayer.get(sessionToken);
    if (!sessionData) return;

    const { playerId, lobbyId, gameId } = sessionData;

    // Update player connection status
    if (gameId) {
      const game = this.gameManager.getGame(gameId);
      if (game) {
        const player = game.players.find(p => p.id === playerId);
        if (player) {
          player.updateConnection(false);
          this.broadcastToGame(gameId, {
            type: MessageType.DISCONNECT,
            playerId
          });
        }
      }
    } else if (lobbyId) {
      const lobby = this.lobbyManager.getLobby(lobbyId);
      if (lobby) {
        const player = lobby.players.find(p => p.id === playerId);
        if (player) {
          player.updateConnection(false);
          this.broadcastToLobby(lobbyId, {
            type: MessageType.PLAYER_LEFT,
            playerId
          });
        }
      }
    }

    // Clean up connection maps
    this.connections.delete(sessionToken);
    this.socketToSession.delete(ws);
    // Keep sessionToPlayer for reconnection

    console.log(`Player disconnected: ${playerId}`);
  }

  /**
   * Handle player ready toggle
   */
  handlePlayerReady(ws, data) {
    const sessionToken = this.socketToSession.get(ws);
    const sessionData = this.sessionToPlayer.get(sessionToken);
    if (!sessionData) return;

    const { playerId, lobbyId } = sessionData;
    const lobby = this.lobbyManager.getLobby(lobbyId);
    if (!lobby) return;

    const player = lobby.players.find(p => p.id === playerId);
    if (!player) return;

    player.isReady = data.ready !== undefined ? data.ready : !player.isReady;

    this.broadcastToLobby(lobbyId, {
      type: MessageType.PLAYER_READY,
      playerId,
      ready: player.isReady,
      lobby: lobby.getPublicInfo()
    });
  }

  /**
   * Handle start game request
   */
  handleStartGame(ws) {
    const sessionToken = this.socketToSession.get(ws);
    const sessionData = this.sessionToPlayer.get(sessionToken);
    if (!sessionData) return;

    const { playerId, lobbyId } = sessionData;
    const lobby = this.lobbyManager.getLobby(lobbyId);
    if (!lobby) return;

    const player = lobby.players.find(p => p.id === playerId);
    if (!player || !player.isHost) {
      this.sendError(ws, 'Only the host can start the game');
      return;
    }

    // Check if all players are ready
    const notReady = lobby.players.filter(p => !p.isReady && p.id !== playerId);
    if (notReady.length > 0) {
      this.sendError(ws, 'Not all players are ready');
      return;
    }

    if (lobby.players.length < 2) {
      this.sendError(ws, 'Need at least 2 players to start');
      return;
    }

    try {
      // Create game from lobby
      const game = this.gameManager.createGame(lobby);
      game.startGame();

      // Update session data for all players
      for (const p of game.players) {
        const playerSession = Array.from(this.sessionToPlayer.entries())
          .find(([_, data]) => data.playerId === p.id);
        if (playerSession) {
          this.sessionToPlayer.set(playerSession[0], {
            ...playerSession[1],
            gameId: game.id
          });
        }
      }

      // Broadcast game start
      this.broadcastToLobby(lobbyId, {
        type: MessageType.START_GAME,
        gameState: game.getFullState()
      });

      // Send turn start to current player
      const currentPlayer = game.getCurrentPlayer();
      if (currentPlayer) {
        this.broadcastToGame(game.id, {
          type: MessageType.TURN_START,
          playerId: currentPlayer.id,
          turnNumber: game.turnNumber
        });
      }

      console.log(`Game started: ${game.id}`);
    } catch (error) {
      this.sendError(ws, error.message);
    }
  }

  /**
   * Handle chat message
   */
  handleChatMessage(ws, data) {
    const sessionToken = this.socketToSession.get(ws);
    const sessionData = this.sessionToPlayer.get(sessionToken);
    if (!sessionData) return;

    const { playerId, lobbyId, gameId } = sessionData;
    
    const message = {
      type: MessageType.CHAT_MESSAGE,
      playerId,
      message: data.message?.substring(0, 200), // Limit message length
      timestamp: Date.now()
    };

    if (gameId) {
      this.broadcastToGame(gameId, message);
    } else if (lobbyId) {
      this.broadcastToLobby(lobbyId, message);
    }
  }

  /**
   * Handle game action
   */
  handleGameAction(ws, actionType, data) {
    const sessionToken = this.socketToSession.get(ws);
    const sessionData = this.sessionToPlayer.get(sessionToken);
    if (!sessionData) {
      this.sendError(ws, 'Not connected');
      return;
    }

    const { playerId, gameId } = sessionData;
    if (!gameId) {
      this.sendError(ws, 'Not in a game');
      return;
    }

    const game = this.gameManager.getGame(gameId);
    if (!game) {
      this.sendError(ws, 'Game not found');
      return;
    }

    try {
      // Map message type to action type
      const actionMap = {
        [MessageType.ROLL_DICE]: 'ROLL_DICE',
        [MessageType.BUY_PROPERTY]: 'BUY_PROPERTY',
        [MessageType.AUCTION_BID]: 'AUCTION_BID',
        [MessageType.PAY_RENT]: 'PAY_RENT',
        [MessageType.BUILD_HOUSE]: 'BUILD_HOUSE',
        [MessageType.SELL_HOUSE]: 'SELL_HOUSE',
        [MessageType.MORTGAGE_PROPERTY]: 'MORTGAGE_PROPERTY',
        [MessageType.UNMORTGAGE_PROPERTY]: 'UNMORTGAGE_PROPERTY',
        [MessageType.PAY_BAIL]: 'PAY_BAIL',
        [MessageType.USE_GET_OUT_OF_JAIL]: 'USE_JAIL_FREE_CARD',
        [MessageType.TRADE_OFFER]: 'TRADE_OFFER',
        [MessageType.TRADE_ACCEPT]: 'TRADE_ACCEPT',
        [MessageType.TRADE_REJECT]: 'TRADE_REJECT'
      };

      const action = {
        type: actionMap[actionType] || actionType,
        ...data
      };

      const result = this.gameManager.processAction(gameId, playerId, action);

      // Broadcast result to all players
      this.broadcastToGame(gameId, {
        type: actionType,
        playerId,
        result,
        gameState: game.getFullState()
      });

      // Handle special cases
      if (result.data?.diceResult) {
        this.broadcastToGame(gameId, {
          type: MessageType.DICE_RESULT,
          playerId,
          dice: result.data.diceResult
        });
      }

      if (result.data?.moveResult) {
        this.broadcastToGame(gameId, {
          type: MessageType.MOVE_TOKEN,
          playerId,
          from: result.data.moveResult.oldPosition,
          to: result.data.moveResult.newPosition,
          passedGo: result.data.moveResult.passedGo
        });
      }

      // Check for game over
      if (game.phase === GamePhase.ENDED) {
        this.broadcastToGame(gameId, {
          type: MessageType.GAME_OVER,
          winnerId: game.winnerId,
          gameState: game.getFullState()
        });
      }

    } catch (error) {
      this.sendError(ws, error.message);
    }
  }

  /**
   * Send message to a WebSocket
   */
  send(ws, message) {
    if (ws.readyState === ws.OPEN) {
      ws.send(JSON.stringify(message));
    }
  }

  /**
   * Send error message
   */
  sendError(ws, error) {
    this.send(ws, {
      type: MessageType.ERROR,
      error,
      timestamp: Date.now()
    });
  }

  /**
   * Broadcast to all players in a lobby
   */
  broadcastToLobby(lobbyId, message, excludeWs = null) {
    const lobby = this.lobbyManager.getLobby(lobbyId);
    if (!lobby) return;

    for (const player of lobby.players) {
      const sessionEntry = Array.from(this.sessionToPlayer.entries())
        .find(([_, data]) => data.playerId === player.id);
      
      if (sessionEntry) {
        const ws = this.connections.get(sessionEntry[0]);
        if (ws && ws !== excludeWs && ws.readyState === ws.OPEN) {
          this.send(ws, message);
        }
      }
    }
  }

  /**
   * Broadcast to all players in a game
   */
  broadcastToGame(gameId, message, excludeWs = null) {
    const game = this.gameManager.getGame(gameId);
    if (!game) return;

    for (const player of game.players) {
      const sessionEntry = Array.from(this.sessionToPlayer.entries())
        .find(([_, data]) => data.playerId === player.id);
      
      if (sessionEntry) {
        const ws = this.connections.get(sessionEntry[0]);
        if (ws && ws !== excludeWs && ws.readyState === ws.OPEN) {
          this.send(ws, message);
        }
      }
    }
  }

  /**
   * Send to specific player
   */
  sendToPlayer(playerId, message) {
    const sessionEntry = Array.from(this.sessionToPlayer.entries())
      .find(([_, data]) => data.playerId === playerId);
    
    if (sessionEntry) {
      const ws = this.connections.get(sessionEntry[0]);
      if (ws && ws.readyState === ws.OPEN) {
        this.send(ws, message);
      }
    }
  }
}
