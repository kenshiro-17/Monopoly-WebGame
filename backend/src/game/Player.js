/**
 * Player Model
 * Represents a player in the game with all their state
 */

import { v4 as uuidv4 } from 'uuid';
import { STARTING_MONEY, PlayerTokens } from '../shared/GameConstants.js';

export class Player {
  constructor(id, name, tokenId) {
    this.id = id || uuidv4();
    this.name = name;
    this.tokenId = tokenId;
    this.token = PlayerTokens[tokenId];
    
    // Game state
    this.money = STARTING_MONEY;
    this.position = 0;
    this.properties = []; // Array of property IDs
    this.inJail = false;
    this.jailTurns = 0;
    this.hasGetOutOfJailFreeChance = false;
    this.hasGetOutOfJailFreeCommunity = false;
    
    // Connection state
    this.connected = true;
    this.sessionToken = uuidv4();
    this.lastSeen = Date.now();
    
    // Lobby state
    this.isReady = false;
    this.isHost = false;
    
    // Game status
    this.isBankrupt = false;
    this.bankruptTurn = null;
  }

  /**
   * Add money to player
   */
  addMoney(amount) {
    this.money += amount;
    return this.money;
  }

  /**
   * Remove money from player
   * Returns true if successful, false if insufficient funds
   */
  removeMoney(amount) {
    if (this.money >= amount) {
      this.money -= amount;
      return true;
    }
    return false;
  }

  /**
   * Check if player can afford an amount
   */
  canAfford(amount) {
    return this.money >= amount;
  }

  /**
   * Get total assets value (money + properties + buildings)
   */
  getTotalAssets(gameState) {
    let total = this.money;
    
    for (const propId of this.properties) {
      const property = gameState.properties[propId];
      if (property) {
        // Add property value (mortgage value)
        total += property.mortgageValue || Math.floor(property.price / 2);
        
        // Add building value
        if (property.houses > 0) {
          total += property.houses * (property.houseCost / 2);
        }
        if (property.hotel) {
          total += property.houseCost / 2; // Hotel sells for half house cost
        }
      }
    }
    
    return total;
  }

  /**
   * Add a property to player's ownership
   */
  addProperty(propertyId) {
    if (!this.properties.includes(propertyId)) {
      this.properties.push(propertyId);
    }
  }

  /**
   * Remove a property from player's ownership
   */
  removeProperty(propertyId) {
    const index = this.properties.indexOf(propertyId);
    if (index > -1) {
      this.properties.splice(index, 1);
    }
  }

  /**
   * Move player to a new position
   * Returns true if passed GO
   */
  moveTo(position, collectGo = true) {
    const passedGo = position < this.position && collectGo;
    this.position = position;
    return passedGo;
  }

  /**
   * Move player by a number of spaces
   * Returns true if passed GO
   */
  moveBy(spaces) {
    const newPosition = (this.position + spaces) % 40;
    const passedGo = newPosition < this.position;
    this.position = newPosition;
    return passedGo;
  }

  /**
   * Send player to jail
   */
  goToJail() {
    this.position = 10; // Jail position
    this.inJail = true;
    this.jailTurns = 0;
  }

  /**
   * Release player from jail
   */
  releaseFromJail() {
    this.inJail = false;
    this.jailTurns = 0;
  }

  /**
   * Mark player as bankrupt
   */
  goBankrupt(turnNumber) {
    this.isBankrupt = true;
    this.bankruptTurn = turnNumber;
    this.money = 0;
    this.properties = [];
  }

  /**
   * Update connection status
   */
  updateConnection(connected) {
    this.connected = connected;
    if (connected) {
      this.lastSeen = Date.now();
    }
  }

  /**
   * Get public player info (safe to send to all clients)
   */
  getPublicInfo() {
    return {
      id: this.id,
      name: this.name,
      tokenId: this.tokenId,
      token: this.token,
      money: this.money,
      position: this.position,
      properties: this.properties,
      inJail: this.inJail,
      jailTurns: this.jailTurns,
      hasGetOutOfJailFree: this.hasGetOutOfJailFreeChance || this.hasGetOutOfJailFreeCommunity,
      connected: this.connected,
      isReady: this.isReady,
      isHost: this.isHost,
      isBankrupt: this.isBankrupt
    };
  }

  /**
   * Get private player info (only for the player themselves)
   */
  getPrivateInfo() {
    return {
      ...this.getPublicInfo(),
      sessionToken: this.sessionToken,
      hasGetOutOfJailFreeChance: this.hasGetOutOfJailFreeChance,
      hasGetOutOfJailFreeCommunity: this.hasGetOutOfJailFreeCommunity
    };
  }

  /**
   * Serialize player for persistence
   */
  serialize() {
    return {
      id: this.id,
      name: this.name,
      tokenId: this.tokenId,
      money: this.money,
      position: this.position,
      properties: this.properties,
      inJail: this.inJail,
      jailTurns: this.jailTurns,
      hasGetOutOfJailFreeChance: this.hasGetOutOfJailFreeChance,
      hasGetOutOfJailFreeCommunity: this.hasGetOutOfJailFreeCommunity,
      connected: this.connected,
      sessionToken: this.sessionToken,
      isReady: this.isReady,
      isHost: this.isHost,
      isBankrupt: this.isBankrupt,
      bankruptTurn: this.bankruptTurn
    };
  }

  /**
   * Deserialize player from persistence
   */
  static deserialize(data) {
    const player = new Player(data.id, data.name, data.tokenId);
    Object.assign(player, data);
    player.token = PlayerTokens[data.tokenId];
    return player;
  }
}
