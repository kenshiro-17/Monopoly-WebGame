/**
 * Lobby Model
 * Represents a game lobby where players gather before starting
 */

import { v4 as uuidv4 } from 'uuid';
import { nanoid } from 'nanoid';
import { Player } from '../game/Player.js';
import { PlayerTokens } from '../shared/GameConstants.js';

export class Lobby {
  constructor(hostName, maxPlayers = 8) {
    this.id = uuidv4();
    this.inviteCode = nanoid(8).toUpperCase(); // 8 character invite code
    this.createdAt = Date.now();
    this.maxPlayers = Math.min(maxPlayers, 8);
    this.players = [];
    this.usedTokens = new Set();
    this.gameStarted = false;
    this.gameId = null;

    // Add host as first player
    if (hostName) {
      const host = this.addPlayer(hostName);
      host.isHost = true;
    }
  }

  /**
   * Add a player to the lobby
   */
  addPlayer(name) {
    if (this.players.length >= this.maxPlayers) {
      throw new Error('Lobby is full');
    }
    if (this.gameStarted) {
      throw new Error('Game has already started');
    }

    // Assign an available token
    const tokenId = this.getAvailableToken();
    if (tokenId === null) {
      throw new Error('No tokens available');
    }

    const player = new Player(uuidv4(), name, tokenId);
    this.players.push(player);
    this.usedTokens.add(tokenId);

    return player;
  }

  /**
   * Remove a player from the lobby
   */
  removePlayer(playerId) {
    const index = this.players.findIndex(p => p.id === playerId);
    if (index > -1) {
      const player = this.players[index];
      this.usedTokens.delete(player.tokenId);
      this.players.splice(index, 1);

      // If host left, assign new host
      if (player.isHost && this.players.length > 0) {
        this.players[0].isHost = true;
      }

      return true;
    }
    return false;
  }

  /**
   * Get an available token ID
   */
  getAvailableToken() {
    for (let i = 0; i < PlayerTokens.length; i++) {
      if (!this.usedTokens.has(i)) {
        return i;
      }
    }
    return null;
  }

  /**
   * Change a player's token
   */
  changePlayerToken(playerId, newTokenId) {
    if (this.usedTokens.has(newTokenId)) {
      throw new Error('Token already in use');
    }

    const player = this.players.find(p => p.id === playerId);
    if (!player) {
      throw new Error('Player not found');
    }

    this.usedTokens.delete(player.tokenId);
    player.tokenId = newTokenId;
    player.token = PlayerTokens[newTokenId];
    this.usedTokens.add(newTokenId);

    return player;
  }

  /**
   * Check if all players are ready
   */
  allPlayersReady() {
    return this.players.length >= 2 && this.players.every(p => p.isReady || p.isHost);
  }

  /**
   * Get player by session token
   */
  getPlayerBySession(sessionToken) {
    return this.players.find(p => p.sessionToken === sessionToken);
  }

  /**
   * Get public lobby info (safe to send to clients)
   */
  getPublicInfo() {
    return {
      id: this.id,
      inviteCode: this.inviteCode,
      maxPlayers: this.maxPlayers,
      playerCount: this.players.length,
      players: this.players.map(p => p.getPublicInfo()),
      availableTokens: PlayerTokens.filter((_, i) => !this.usedTokens.has(i)),
      gameStarted: this.gameStarted,
      createdAt: this.createdAt
    };
  }
}
