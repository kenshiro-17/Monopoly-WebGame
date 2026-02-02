/**
 * Lobby Manager
 * Manages all game lobbies
 */

import { Lobby } from './Lobby.js';

export class LobbyManager {
  constructor() {
    this.lobbies = new Map(); // lobbyId -> Lobby
    this.inviteCodeMap = new Map(); // inviteCode -> lobbyId
    this.sessionLobbyMap = new Map(); // sessionToken -> lobbyId
    
    // Cleanup interval (remove old empty lobbies)
    this.cleanupInterval = setInterval(() => this.cleanupLobbies(), 60000);
  }

  /**
   * Create a new lobby
   */
  createLobby(hostName, maxPlayers = 8) {
    const lobby = new Lobby(hostName, maxPlayers);
    
    this.lobbies.set(lobby.id, lobby);
    this.inviteCodeMap.set(lobby.inviteCode, lobby.id);
    
    // Map host session to lobby
    if (lobby.players.length > 0) {
      const host = lobby.players[0];
      this.sessionLobbyMap.set(host.sessionToken, lobby.id);
    }
    
    console.log(`Created lobby ${lobby.inviteCode} by ${hostName}`);
    return lobby;
  }

  /**
   * Join a lobby by invite code
   */
  joinLobby(inviteCode, playerName) {
    const lobbyId = this.inviteCodeMap.get(inviteCode.toUpperCase());
    if (!lobbyId) {
      throw new Error('Invalid invite code');
    }

    const lobby = this.lobbies.get(lobbyId);
    if (!lobby) {
      throw new Error('Lobby not found');
    }

    if (lobby.gameStarted) {
      throw new Error('Game has already started');
    }

    const player = lobby.addPlayer(playerName);
    this.sessionLobbyMap.set(player.sessionToken, lobby.id);

    console.log(`Player ${playerName} joined lobby ${lobby.inviteCode}`);

    return {
      lobbyId: lobby.id,
      playerId: player.id,
      sessionToken: player.sessionToken
    };
  }

  /**
   * Leave a lobby
   */
  leaveLobby(sessionToken) {
    const lobbyId = this.sessionLobbyMap.get(sessionToken);
    if (!lobbyId) {
      throw new Error('Not in a lobby');
    }

    const lobby = this.lobbies.get(lobbyId);
    if (!lobby) {
      this.sessionLobbyMap.delete(sessionToken);
      throw new Error('Lobby not found');
    }

    const player = lobby.getPlayerBySession(sessionToken);
    if (player) {
      lobby.removePlayer(player.id);
    }

    this.sessionLobbyMap.delete(sessionToken);

    // Remove lobby if empty
    if (lobby.players.length === 0) {
      this.removeLobby(lobby.id);
    }

    return true;
  }

  /**
   * Get lobby by ID
   */
  getLobby(lobbyId) {
    return this.lobbies.get(lobbyId);
  }

  /**
   * Get lobby by invite code
   */
  getLobbyByInviteCode(inviteCode) {
    const lobbyId = this.inviteCodeMap.get(inviteCode.toUpperCase());
    if (lobbyId) {
      return this.lobbies.get(lobbyId);
    }
    return null;
  }

  /**
   * Get lobby by session token
   */
  getLobbyBySession(sessionToken) {
    const lobbyId = this.sessionLobbyMap.get(sessionToken);
    if (lobbyId) {
      return this.lobbies.get(lobbyId);
    }
    return null;
  }

  /**
   * Remove a lobby
   */
  removeLobby(lobbyId) {
    const lobby = this.lobbies.get(lobbyId);
    if (lobby) {
      this.inviteCodeMap.delete(lobby.inviteCode);
      
      // Clean up session mappings
      for (const player of lobby.players) {
        this.sessionLobbyMap.delete(player.sessionToken);
      }
      
      this.lobbies.delete(lobbyId);
      console.log(`Removed lobby ${lobby.inviteCode}`);
    }
  }

  /**
   * Mark lobby as game started
   */
  markGameStarted(lobbyId, gameId) {
    const lobby = this.lobbies.get(lobbyId);
    if (lobby) {
      lobby.gameStarted = true;
      lobby.gameId = gameId;
    }
  }

  /**
   * Cleanup old empty lobbies
   */
  cleanupLobbies() {
    const now = Date.now();
    const maxAge = 30 * 60 * 1000; // 30 minutes

    for (const [lobbyId, lobby] of this.lobbies) {
      // Remove empty lobbies older than 30 minutes
      if (lobby.players.length === 0 && now - lobby.createdAt > maxAge) {
        this.removeLobby(lobbyId);
      }
      
      // Remove lobbies with no connected players older than 10 minutes
      if (!lobby.gameStarted) {
        const hasConnected = lobby.players.some(p => p.connected);
        if (!hasConnected && now - lobby.createdAt > 10 * 60 * 1000) {
          this.removeLobby(lobbyId);
        }
      }
    }
  }

  /**
   * Get active lobby count
   */
  getActiveLobbyCount() {
    return this.lobbies.size;
  }

  /**
   * Shutdown cleanup
   */
  shutdown() {
    clearInterval(this.cleanupInterval);
  }
}
