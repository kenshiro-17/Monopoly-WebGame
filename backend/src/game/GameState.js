/**
 * GameState Model
 * Central game state management with all game data
 */

import { v4 as uuidv4 } from 'uuid';
import { Player } from './Player.js';
import { Property, initializeProperties } from './Property.js';
import {
  GamePhase,
  TurnPhase,
  BoardSpaces,
  SpaceType,
  ChanceCards,
  CommunityChestCards,
  GO_SALARY,
  JAIL_POSITION,
  GO_TO_JAIL_POSITION,
  JAIL_BAIL,
  MAX_JAIL_TURNS,
  TURN_TIMER
} from '../shared/GameConstants.js';

export class GameState {
  constructor(lobbyId) {
    this.id = uuidv4();
    this.lobbyId = lobbyId;
    this.createdAt = Date.now();
    this.startedAt = null;
    this.endedAt = null;

    // Game phase
    this.phase = GamePhase.WAITING;
    this.turnPhase = TurnPhase.PRE_ROLL;

    // Players
    this.players = [];
    this.currentPlayerIndex = 0;
    this.turnOrder = [];

    // Turn tracking
    this.turnNumber = 0;
    this.doublesCount = 0;
    this.lastDiceRoll = null;
    this.turnTimer = TURN_TIMER;
    this.turnStartTime = null;

    // Properties
    this.properties = initializeProperties();

    // Bank
    this.availableHouses = 32;
    this.availableHotels = 12;

    // Card decks (shuffled)
    this.chanceDeck = this.shuffleArray([...ChanceCards]);
    this.communityChestDeck = this.shuffleArray([...CommunityChestCards]);
    this.chanceDiscardPile = [];
    this.communityChestDiscardPile = [];

    // Active auctions
    this.activeAuction = null;

    // Active trades
    this.activeTrades = [];

    // Game log
    this.gameLog = [];

    // Winner
    this.winnerId = null;
  }

  /**
   * Shuffle an array using Fisher-Yates algorithm
   */
  shuffleArray(array) {
    for (let i = array.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [array[i], array[j]] = [array[j], array[i]];
    }
    return array;
  }

  /**
   * Add a player to the game
   */
  addPlayer(player) {
    if (this.players.length >= 8) {
      throw new Error('Game is full');
    }
    if (this.phase !== GamePhase.WAITING) {
      throw new Error('Game has already started');
    }
    this.players.push(player);
    return player;
  }

  /**
   * Remove a player from the game
   */
  removePlayer(playerId) {
    const index = this.players.findIndex(p => p.id === playerId);
    if (index > -1) {
      this.players.splice(index, 1);
    }
  }

  /**
   * Get current player
   */
  getCurrentPlayer() {
    if (this.turnOrder.length === 0) return null;
    return this.players.find(p => p.id === this.turnOrder[this.currentPlayerIndex]);
  }

  /**
   * Start the game
   */
  startGame() {
    if (this.players.length < 2) {
      throw new Error('Need at least 2 players to start');
    }

    this.phase = GamePhase.PLAYING;
    this.startedAt = Date.now();

    // Randomize turn order
    this.turnOrder = this.shuffleArray(this.players.map(p => p.id));
    this.currentPlayerIndex = 0;
    this.turnNumber = 1;
    this.turnPhase = TurnPhase.PRE_ROLL;
    this.turnStartTime = Date.now();

    this.addLog('GAME_START', { playerCount: this.players.length });

    return this.getCurrentPlayer();
  }

  /**
   * Roll dice
   */
  rollDice() {
    const die1 = Math.floor(Math.random() * 6) + 1;
    const die2 = Math.floor(Math.random() * 6) + 1;
    const isDoubles = die1 === die2;
    const total = die1 + die2;

    this.lastDiceRoll = { die1, die2, total, isDoubles };

    if (isDoubles) {
      this.doublesCount++;
    } else {
      this.doublesCount = 0;
    }

    return this.lastDiceRoll;
  }

  /**
   * Move current player
   */
  moveCurrentPlayer(spaces) {
    const player = this.getCurrentPlayer();
    if (!player) return null;

    const oldPosition = player.position;
    const passedGo = player.moveBy(spaces);

    if (passedGo) {
      player.addMoney(GO_SALARY);
      this.addLog('PASSED_GO', { playerId: player.id, collected: GO_SALARY });
    }

    return {
      oldPosition,
      newPosition: player.position,
      passedGo,
      space: BoardSpaces[player.position]
    };
  }

  /**
   * Handle landing on a space
   */
  handleLanding(player) {
    const space = BoardSpaces[player.position];
    const result = { type: space.type, space, actions: [] };

    switch (space.type) {
      case SpaceType.PROPERTY:
      case SpaceType.RAILROAD:
      case SpaceType.UTILITY:
        result.actions = this.handlePropertyLanding(player, space);
        break;

      case SpaceType.TAX:
        result.actions = this.handleTaxLanding(player, space);
        break;

      case SpaceType.CHANCE:
        result.actions = this.handleChanceLanding(player);
        break;

      case SpaceType.COMMUNITY_CHEST:
        result.actions = this.handleCommunityChestLanding(player);
        break;

      case SpaceType.GO_TO_JAIL:
        result.actions = this.handleGoToJailLanding(player);
        break;

      case SpaceType.FREE_PARKING:
      case SpaceType.JAIL:
      case SpaceType.GO:
        // Nothing special happens
        break;
    }

    return result;
  }

  /**
   * Handle landing on a property
   */
  handlePropertyLanding(player, space) {
    const property = this.properties[space.id];

    if (!property.ownerId) {
      // Property is unowned
      return [{
        type: 'BUY_OR_AUCTION',
        propertyId: space.id,
        price: property.price,
        canAfford: player.canAfford(property.price)
      }];
    }

    if (property.ownerId === player.id) {
      // Player owns this property
      return [];
    }

    if (property.isMortgaged) {
      // No rent on mortgaged property
      return [];
    }

    // Must pay rent
    const diceTotal = this.lastDiceRoll ? this.lastDiceRoll.total : 0;
    const rent = property.calculateRent(this, diceTotal);

    return [{
      type: 'PAY_RENT',
      propertyId: space.id,
      ownerId: property.ownerId,
      amount: rent,
      canAfford: player.canAfford(rent)
    }];
  }

  /**
   * Handle landing on tax space
   */
  handleTaxLanding(player, space) {
    return [{
      type: 'PAY_TAX',
      amount: space.amount,
      canAfford: player.canAfford(space.amount)
    }];
  }

  /**
   * Handle landing on Chance
   */
  handleChanceLanding(player) {
    const card = this.drawChanceCard();
    return [{
      type: 'CHANCE_CARD',
      card
    }];
  }

  /**
   * Handle landing on Community Chest
   */
  handleCommunityChestLanding(player) {
    const card = this.drawCommunityChestCard();
    return [{
      type: 'COMMUNITY_CHEST_CARD',
      card
    }];
  }

  /**
   * Handle landing on Go To Jail
   */
  handleGoToJailLanding(player) {
    this.sendToJail(player);
    return [{
      type: 'GO_TO_JAIL'
    }];
  }

  /**
   * Draw a Chance card
   */
  drawChanceCard() {
    if (this.chanceDeck.length === 0) {
      this.chanceDeck = this.shuffleArray([...this.chanceDiscardPile]);
      this.chanceDiscardPile = [];
    }
    const card = this.chanceDeck.shift();
    
    // Get Out of Jail Free stays with player
    if (card.action !== 'GET_OUT_OF_JAIL_FREE') {
      this.chanceDiscardPile.push(card);
    }
    
    return card;
  }

  /**
   * Draw a Community Chest card
   */
  drawCommunityChestCard() {
    if (this.communityChestDeck.length === 0) {
      this.communityChestDeck = this.shuffleArray([...this.communityChestDiscardPile]);
      this.communityChestDiscardPile = [];
    }
    const card = this.communityChestDeck.shift();
    
    // Get Out of Jail Free stays with player
    if (card.action !== 'GET_OUT_OF_JAIL_FREE') {
      this.communityChestDiscardPile.push(card);
    }
    
    return card;
  }

  /**
   * Execute a card action
   */
  executeCardAction(player, card, isChance = true) {
    const result = { card, effects: [] };

    switch (card.action) {
      case 'MOVE_TO':
        const passedGo = player.moveTo(card.destination);
        if (passedGo && card.destination !== 0) {
          player.addMoney(GO_SALARY);
          result.effects.push({ type: 'COLLECT_GO', amount: GO_SALARY });
        }
        result.effects.push({ type: 'MOVED', position: card.destination });
        break;

      case 'MOVE_TO_NEAREST':
        const nearest = this.findNearestSpace(player.position, card.type);
        const passedGo2 = player.moveTo(nearest.position);
        if (passedGo2) {
          player.addMoney(GO_SALARY);
          result.effects.push({ type: 'COLLECT_GO', amount: GO_SALARY });
        }
        result.effects.push({ 
          type: 'MOVED_NEAREST', 
          position: nearest.position,
          doubleRent: card.doubleRent,
          multiplier: card.multiplier
        });
        break;

      case 'MOVE_BACK':
        player.position = (player.position - card.spaces + 40) % 40;
        result.effects.push({ type: 'MOVED_BACK', spaces: card.spaces, position: player.position });
        break;

      case 'COLLECT':
        player.addMoney(card.amount);
        result.effects.push({ type: 'COLLECTED', amount: card.amount });
        break;

      case 'PAY':
        player.removeMoney(card.amount);
        result.effects.push({ type: 'PAID', amount: card.amount });
        break;

      case 'PAY_EACH_PLAYER':
        const activePlayers = this.getActivePlayers().filter(p => p.id !== player.id);
        const totalPay = card.amount * activePlayers.length;
        player.removeMoney(totalPay);
        activePlayers.forEach(p => p.addMoney(card.amount));
        result.effects.push({ type: 'PAID_EACH', amount: card.amount, total: totalPay });
        break;

      case 'COLLECT_FROM_EACH_PLAYER':
        const otherPlayers = this.getActivePlayers().filter(p => p.id !== player.id);
        otherPlayers.forEach(p => p.removeMoney(card.amount));
        player.addMoney(card.amount * otherPlayers.length);
        result.effects.push({ type: 'COLLECTED_FROM_EACH', amount: card.amount });
        break;

      case 'GO_TO_JAIL':
        this.sendToJail(player);
        result.effects.push({ type: 'SENT_TO_JAIL' });
        break;

      case 'GET_OUT_OF_JAIL_FREE':
        if (isChance) {
          player.hasGetOutOfJailFreeChance = true;
        } else {
          player.hasGetOutOfJailFreeCommunity = true;
        }
        result.effects.push({ type: 'GOT_JAIL_FREE_CARD' });
        break;

      case 'REPAIRS':
        const repairCost = this.calculateRepairCost(player, card.houseCost, card.hotelCost);
        player.removeMoney(repairCost);
        result.effects.push({ type: 'PAID_REPAIRS', amount: repairCost });
        break;
    }

    return result;
  }

  /**
   * Find nearest space of a type
   */
  findNearestSpace(currentPosition, type) {
    const typeMap = {
      RAILROAD: [5, 15, 25, 35],
      UTILITY: [12, 28]
    };

    const positions = typeMap[type];
    if (!positions) return null;

    for (const pos of positions) {
      if (pos > currentPosition) {
        return { position: pos, space: BoardSpaces[pos] };
      }
    }
    // Wrap around to first one
    return { position: positions[0], space: BoardSpaces[positions[0]] };
  }

  /**
   * Calculate repair costs for all properties
   */
  calculateRepairCost(player, houseCost, hotelCost) {
    let totalHouses = 0;
    let totalHotels = 0;

    for (const propId of player.properties) {
      const prop = this.properties[propId];
      if (prop) {
        if (prop.hotel) {
          totalHotels++;
        } else {
          totalHouses += prop.houses;
        }
      }
    }

    return (totalHouses * houseCost) + (totalHotels * hotelCost);
  }

  /**
   * Send player to jail
   */
  sendToJail(player) {
    player.goToJail();
    this.doublesCount = 0;
    this.addLog('SENT_TO_JAIL', { playerId: player.id });
  }

  /**
   * Handle jail turn options
   */
  getJailOptions(player) {
    const options = [];

    // Can always try to roll doubles
    options.push({ type: 'ROLL_DOUBLES' });

    // Can pay bail
    if (player.canAfford(JAIL_BAIL)) {
      options.push({ type: 'PAY_BAIL', amount: JAIL_BAIL });
    }

    // Can use Get Out of Jail Free card
    if (player.hasGetOutOfJailFreeChance || player.hasGetOutOfJailFreeCommunity) {
      options.push({ type: 'USE_JAIL_FREE_CARD' });
    }

    // After 3 turns, must pay
    if (player.jailTurns >= MAX_JAIL_TURNS - 1) {
      return [{ type: 'MUST_PAY_BAIL', amount: JAIL_BAIL }];
    }

    return options;
  }

  /**
   * Handle player paying bail
   */
  payBail(player) {
    if (player.removeMoney(JAIL_BAIL)) {
      player.releaseFromJail();
      this.addLog('PAID_BAIL', { playerId: player.id, amount: JAIL_BAIL });
      return true;
    }
    return false;
  }

  /**
   * Handle player using Get Out of Jail Free card
   */
  useJailFreeCard(player) {
    if (player.hasGetOutOfJailFreeChance) {
      player.hasGetOutOfJailFreeChance = false;
      this.chanceDiscardPile.push(ChanceCards.find(c => c.action === 'GET_OUT_OF_JAIL_FREE'));
      player.releaseFromJail();
      this.addLog('USED_JAIL_FREE_CARD', { playerId: player.id, deck: 'CHANCE' });
      return true;
    }
    if (player.hasGetOutOfJailFreeCommunity) {
      player.hasGetOutOfJailFreeCommunity = false;
      this.communityChestDiscardPile.push(CommunityChestCards.find(c => c.action === 'GET_OUT_OF_JAIL_FREE'));
      player.releaseFromJail();
      this.addLog('USED_JAIL_FREE_CARD', { playerId: player.id, deck: 'COMMUNITY_CHEST' });
      return true;
    }
    return false;
  }

  /**
   * Buy a property
   */
  buyProperty(player, propertyId) {
    const property = this.properties[propertyId];
    if (!property) {
      throw new Error('Property not found');
    }
    if (property.ownerId) {
      throw new Error('Property already owned');
    }
    if (!player.canAfford(property.price)) {
      throw new Error('Cannot afford property');
    }

    player.removeMoney(property.price);
    property.ownerId = player.id;
    player.addProperty(propertyId);

    this.addLog('BOUGHT_PROPERTY', { playerId: player.id, propertyId, price: property.price });
    return property;
  }

  /**
   * Start an auction for a property
   */
  startAuction(propertyId) {
    const property = this.properties[propertyId];
    if (!property || property.ownerId) {
      throw new Error('Cannot auction this property');
    }

    this.activeAuction = {
      propertyId,
      currentBid: 0,
      currentBidderId: null,
      participants: this.getActivePlayers().map(p => p.id),
      passedPlayers: [],
      startTime: Date.now()
    };

    this.addLog('AUCTION_STARTED', { propertyId });
    return this.activeAuction;
  }

  /**
   * Place a bid in an auction
   */
  placeBid(playerId, amount) {
    if (!this.activeAuction) {
      throw new Error('No active auction');
    }
    if (amount <= this.activeAuction.currentBid) {
      throw new Error('Bid must be higher than current bid');
    }
    
    const player = this.players.find(p => p.id === playerId);
    if (!player || !player.canAfford(amount)) {
      throw new Error('Cannot afford bid');
    }

    this.activeAuction.currentBid = amount;
    this.activeAuction.currentBidderId = playerId;
    this.activeAuction.passedPlayers = [];

    this.addLog('AUCTION_BID', { playerId, amount });
    return this.activeAuction;
  }

  /**
   * Pass in an auction
   */
  passAuction(playerId) {
    if (!this.activeAuction) {
      throw new Error('No active auction');
    }
    if (!this.activeAuction.passedPlayers.includes(playerId)) {
      this.activeAuction.passedPlayers.push(playerId);
    }

    // Check if auction is over
    const remainingBidders = this.activeAuction.participants.filter(
      id => !this.activeAuction.passedPlayers.includes(id) && id !== this.activeAuction.currentBidderId
    );

    if (remainingBidders.length === 0 && this.activeAuction.currentBidderId) {
      return this.endAuction();
    }

    return this.activeAuction;
  }

  /**
   * End the current auction
   */
  endAuction() {
    if (!this.activeAuction) return null;

    const { propertyId, currentBid, currentBidderId } = this.activeAuction;
    const property = this.properties[propertyId];

    if (currentBidderId && currentBid > 0) {
      const winner = this.players.find(p => p.id === currentBidderId);
      if (winner) {
        winner.removeMoney(currentBid);
        property.ownerId = currentBidderId;
        winner.addProperty(propertyId);
        this.addLog('AUCTION_WON', { playerId: currentBidderId, propertyId, amount: currentBid });
      }
    } else {
      this.addLog('AUCTION_NO_WINNER', { propertyId });
    }

    const result = { ...this.activeAuction, winner: currentBidderId };
    this.activeAuction = null;
    return result;
  }

  /**
   * Build a house on a property
   */
  buildHouse(player, propertyId) {
    const property = this.properties[propertyId];
    if (!property) throw new Error('Property not found');
    if (property.ownerId !== player.id) throw new Error('You do not own this property');
    if (!property.canBuildHouse(this)) throw new Error('Cannot build house here');

    player.removeMoney(property.houseCost);
    property.buildHouse();
    this.availableHouses--;

    this.addLog('BUILT_HOUSE', { playerId: player.id, propertyId, houses: property.houses });
    return property;
  }

  /**
   * Build a hotel on a property
   */
  buildHotel(player, propertyId) {
    const property = this.properties[propertyId];
    if (!property) throw new Error('Property not found');
    if (property.ownerId !== player.id) throw new Error('You do not own this property');
    if (!property.canBuildHotel(this)) throw new Error('Cannot build hotel here');

    player.removeMoney(property.houseCost);
    property.buildHotel();
    this.availableHouses += 4; // Return 4 houses to bank
    this.availableHotels--;

    this.addLog('BUILT_HOTEL', { playerId: player.id, propertyId });
    return property;
  }

  /**
   * Sell a house from a property
   */
  sellHouse(player, propertyId) {
    const property = this.properties[propertyId];
    if (!property) throw new Error('Property not found');
    if (property.ownerId !== player.id) throw new Error('You do not own this property');
    if (property.houses === 0) throw new Error('No houses to sell');

    const refund = property.sellHouse();
    player.addMoney(refund);
    this.availableHouses++;

    this.addLog('SOLD_HOUSE', { playerId: player.id, propertyId, refund });
    return property;
  }

  /**
   * Mortgage a property
   */
  mortgageProperty(player, propertyId) {
    const property = this.properties[propertyId];
    if (!property) throw new Error('Property not found');
    if (property.ownerId !== player.id) throw new Error('You do not own this property');

    const value = property.mortgage();
    if (value === 0) throw new Error('Cannot mortgage this property');

    player.addMoney(value);
    this.addLog('MORTGAGED_PROPERTY', { playerId: player.id, propertyId, value });
    return property;
  }

  /**
   * Unmortgage a property
   */
  unmortgageProperty(player, propertyId) {
    const property = this.properties[propertyId];
    if (!property) throw new Error('Property not found');
    if (property.ownerId !== player.id) throw new Error('You do not own this property');
    if (!property.isMortgaged) throw new Error('Property is not mortgaged');

    const cost = property.unmortgageCost;
    if (!player.canAfford(cost)) throw new Error('Cannot afford to unmortgage');

    player.removeMoney(cost);
    property.unmortgage();
    this.addLog('UNMORTGAGED_PROPERTY', { playerId: player.id, propertyId, cost });
    return property;
  }

  /**
   * End the current player's turn
   */
  endTurn() {
    const currentPlayer = this.getCurrentPlayer();
    if (!currentPlayer) return null;

    // Reset turn state
    this.turnPhase = TurnPhase.PRE_ROLL;
    this.lastDiceRoll = null;

    // Check if current player rolled doubles and is not in jail
    if (this.doublesCount > 0 && !currentPlayer.inJail) {
      // Player gets another turn
      this.turnStartTime = Date.now();
      this.addLog('DOUBLES_EXTRA_TURN', { playerId: currentPlayer.id });
      return currentPlayer;
    }

    // Move to next player
    this.doublesCount = 0;
    this.advanceToNextPlayer();
    this.turnNumber++;
    this.turnStartTime = Date.now();

    const nextPlayer = this.getCurrentPlayer();
    this.addLog('TURN_END', { playerId: currentPlayer.id, nextPlayerId: nextPlayer?.id });
    
    return nextPlayer;
  }

  /**
   * Advance to next non-bankrupt player
   */
  advanceToNextPlayer() {
    const activePlayers = this.getActivePlayers();
    if (activePlayers.length === 0) return;

    do {
      this.currentPlayerIndex = (this.currentPlayerIndex + 1) % this.turnOrder.length;
    } while (this.players.find(p => p.id === this.turnOrder[this.currentPlayerIndex])?.isBankrupt);
  }

  /**
   * Get all active (non-bankrupt) players
   */
  getActivePlayers() {
    return this.players.filter(p => !p.isBankrupt);
  }

  /**
   * Handle player bankruptcy
   */
  declareBankruptcy(player, creditorId = null) {
    player.goBankrupt(this.turnNumber);

    // Transfer assets to creditor or return to bank
    for (const propId of [...player.properties]) {
      const property = this.properties[propId];
      if (creditorId) {
        // Transfer to creditor
        const creditor = this.players.find(p => p.id === creditorId);
        if (creditor) {
          property.transferTo(creditorId);
          creditor.addProperty(propId);
          
          // If mortgaged, creditor must pay interest or it stays mortgaged
          if (property.isMortgaged) {
            // For simplicity, it stays mortgaged
          }
        }
      } else {
        // Return to bank
        property.ownerId = null;
        property.isMortgaged = false;
        property.houses = 0;
        property.hotel = false;
        this.availableHouses += property.houses;
        if (property.hotel) this.availableHotels++;
      }
    }

    // Return Get Out of Jail Free cards
    if (player.hasGetOutOfJailFreeChance) {
      this.chanceDiscardPile.push(ChanceCards.find(c => c.action === 'GET_OUT_OF_JAIL_FREE'));
    }
    if (player.hasGetOutOfJailFreeCommunity) {
      this.communityChestDiscardPile.push(CommunityChestCards.find(c => c.action === 'GET_OUT_OF_JAIL_FREE'));
    }

    player.properties = [];
    this.addLog('BANKRUPTCY', { playerId: player.id, creditorId });

    // Check for game over
    this.checkGameOver();
  }

  /**
   * Check if game is over
   */
  checkGameOver() {
    const activePlayers = this.getActivePlayers();
    
    if (activePlayers.length === 1) {
      this.winnerId = activePlayers[0].id;
      this.phase = GamePhase.ENDED;
      this.endedAt = Date.now();
      this.addLog('GAME_OVER', { winnerId: this.winnerId });
      return true;
    }
    
    if (activePlayers.length === 0) {
      this.phase = GamePhase.ENDED;
      this.endedAt = Date.now();
      this.addLog('GAME_OVER', { winnerId: null });
      return true;
    }

    return false;
  }

  /**
   * Add entry to game log
   */
  addLog(type, data = {}) {
    this.gameLog.push({
      timestamp: Date.now(),
      turnNumber: this.turnNumber,
      type,
      ...data
    });
  }

  /**
   * Get full game state for client
   */
  getFullState() {
    return {
      id: this.id,
      phase: this.phase,
      turnPhase: this.turnPhase,
      players: this.players.map(p => p.getPublicInfo()),
      currentPlayerId: this.getCurrentPlayer()?.id,
      turnNumber: this.turnNumber,
      turnTimer: this.turnTimer,
      turnStartTime: this.turnStartTime,
      lastDiceRoll: this.lastDiceRoll,
      doublesCount: this.doublesCount,
      properties: Object.fromEntries(
        Object.entries(this.properties).map(([id, prop]) => [id, prop.getPublicInfo()])
      ),
      availableHouses: this.availableHouses,
      availableHotels: this.availableHotels,
      activeAuction: this.activeAuction,
      activeTrades: this.activeTrades,
      winnerId: this.winnerId,
      gameLog: this.gameLog.slice(-50) // Last 50 entries
    };
  }

  /**
   * Serialize game state for persistence
   */
  serialize() {
    return {
      id: this.id,
      lobbyId: this.lobbyId,
      createdAt: this.createdAt,
      startedAt: this.startedAt,
      endedAt: this.endedAt,
      phase: this.phase,
      turnPhase: this.turnPhase,
      players: this.players.map(p => p.serialize()),
      currentPlayerIndex: this.currentPlayerIndex,
      turnOrder: this.turnOrder,
      turnNumber: this.turnNumber,
      doublesCount: this.doublesCount,
      lastDiceRoll: this.lastDiceRoll,
      properties: Object.fromEntries(
        Object.entries(this.properties).map(([id, prop]) => [id, prop.serialize()])
      ),
      availableHouses: this.availableHouses,
      availableHotels: this.availableHotels,
      chanceDeck: this.chanceDeck,
      communityChestDeck: this.communityChestDeck,
      chanceDiscardPile: this.chanceDiscardPile,
      communityChestDiscardPile: this.communityChestDiscardPile,
      activeAuction: this.activeAuction,
      activeTrades: this.activeTrades,
      gameLog: this.gameLog,
      winnerId: this.winnerId
    };
  }

  /**
   * Deserialize game state from persistence
   */
  static deserialize(data) {
    const game = new GameState(data.lobbyId);
    
    game.id = data.id;
    game.createdAt = data.createdAt;
    game.startedAt = data.startedAt;
    game.endedAt = data.endedAt;
    game.phase = data.phase;
    game.turnPhase = data.turnPhase;
    game.players = data.players.map(p => Player.deserialize(p));
    game.currentPlayerIndex = data.currentPlayerIndex;
    game.turnOrder = data.turnOrder;
    game.turnNumber = data.turnNumber;
    game.doublesCount = data.doublesCount;
    game.lastDiceRoll = data.lastDiceRoll;
    
    for (const [id, propData] of Object.entries(data.properties)) {
      game.properties[id] = Property.deserialize(propData);
    }
    
    game.availableHouses = data.availableHouses;
    game.availableHotels = data.availableHotels;
    game.chanceDeck = data.chanceDeck;
    game.communityChestDeck = data.communityChestDeck;
    game.chanceDiscardPile = data.chanceDiscardPile;
    game.communityChestDiscardPile = data.communityChestDiscardPile;
    game.activeAuction = data.activeAuction;
    game.activeTrades = data.activeTrades;
    game.gameLog = data.gameLog;
    game.winnerId = data.winnerId;
    
    return game;
  }
}
