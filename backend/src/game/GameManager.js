/**
 * Game Manager
 * Manages all active games and game lifecycle
 */

import { GameState } from './GameState.js';

export class GameManager {
  constructor() {
    this.games = new Map(); // gameId -> GameState
    this.playerGameMap = new Map(); // playerId -> gameId
  }

  /**
   * Create a new game from a lobby
   */
  createGame(lobby) {
    const game = new GameState(lobby.id);
    
    // Add all players from lobby
    for (const player of lobby.players) {
      game.addPlayer(player);
    }
    
    this.games.set(game.id, game);
    
    // Map players to game
    for (const player of game.players) {
      this.playerGameMap.set(player.id, game.id);
    }
    
    return game;
  }

  /**
   * Get a game by ID
   */
  getGame(gameId) {
    return this.games.get(gameId);
  }

  /**
   * Get game by player ID
   */
  getGameByPlayer(playerId) {
    const gameId = this.playerGameMap.get(playerId);
    if (gameId) {
      return this.games.get(gameId);
    }
    return null;
  }

  /**
   * Start a game
   */
  startGame(gameId) {
    const game = this.games.get(gameId);
    if (!game) {
      throw new Error('Game not found');
    }
    return game.startGame();
  }

  /**
   * Process a player action
   */
  processAction(gameId, playerId, action) {
    const game = this.games.get(gameId);
    if (!game) {
      throw new Error('Game not found');
    }

    const player = game.players.find(p => p.id === playerId);
    if (!player) {
      throw new Error('Player not in game');
    }

    const currentPlayer = game.getCurrentPlayer();
    
    // Most actions require it to be the player's turn
    const turnActions = ['ROLL_DICE', 'BUY_PROPERTY', 'END_TURN', 'PAY_BAIL', 'USE_JAIL_FREE_CARD'];
    if (turnActions.includes(action.type) && currentPlayer?.id !== playerId) {
      throw new Error('Not your turn');
    }

    const result = { success: true, action: action.type, effects: [] };

    switch (action.type) {
      case 'ROLL_DICE':
        result.data = this.handleRollDice(game, player);
        break;

      case 'BUY_PROPERTY':
        result.data = this.handleBuyProperty(game, player, action.propertyId);
        break;

      case 'DECLINE_PROPERTY':
        result.data = this.handleDeclineProperty(game, action.propertyId);
        break;

      case 'AUCTION_BID':
        result.data = this.handleAuctionBid(game, player, action.amount);
        break;

      case 'AUCTION_PASS':
        result.data = this.handleAuctionPass(game, player);
        break;

      case 'PAY_RENT':
        result.data = this.handlePayRent(game, player, action.propertyId, action.amount);
        break;

      case 'PAY_TAX':
        result.data = this.handlePayTax(game, player, action.amount);
        break;

      case 'BUILD_HOUSE':
        result.data = this.handleBuildHouse(game, player, action.propertyId);
        break;

      case 'BUILD_HOTEL':
        result.data = this.handleBuildHotel(game, player, action.propertyId);
        break;

      case 'SELL_HOUSE':
        result.data = this.handleSellHouse(game, player, action.propertyId);
        break;

      case 'MORTGAGE_PROPERTY':
        result.data = this.handleMortgage(game, player, action.propertyId);
        break;

      case 'UNMORTGAGE_PROPERTY':
        result.data = this.handleUnmortgage(game, player, action.propertyId);
        break;

      case 'PAY_BAIL':
        result.data = this.handlePayBail(game, player);
        break;

      case 'USE_JAIL_FREE_CARD':
        result.data = this.handleUseJailFreeCard(game, player);
        break;

      case 'TRADE_OFFER':
        result.data = this.handleTradeOffer(game, player, action.offer);
        break;

      case 'TRADE_ACCEPT':
        result.data = this.handleTradeAccept(game, player, action.tradeId);
        break;

      case 'TRADE_REJECT':
        result.data = this.handleTradeReject(game, player, action.tradeId);
        break;

      case 'END_TURN':
        result.data = this.handleEndTurn(game, player);
        break;

      case 'DECLARE_BANKRUPTCY':
        result.data = this.handleBankruptcy(game, player, action.creditorId);
        break;

      default:
        throw new Error(`Unknown action type: ${action.type}`);
    }

    return result;
  }

  /**
   * Handle dice roll
   */
  handleRollDice(game, player) {
    if (player.inJail) {
      // Special jail roll handling
      return this.handleJailRoll(game, player);
    }

    const diceResult = game.rollDice();
    
    // Check for three doubles (go to jail)
    if (game.doublesCount >= 3) {
      game.sendToJail(player);
      return {
        diceResult,
        sentToJail: true,
        reason: 'THREE_DOUBLES'
      };
    }

    // Move player
    const moveResult = game.moveCurrentPlayer(diceResult.total);
    
    // Handle landing
    const landingResult = game.handleLanding(player);

    game.turnPhase = 'LANDED';

    return {
      diceResult,
      moveResult,
      landingResult
    };
  }

  /**
   * Handle jail roll attempt
   */
  handleJailRoll(game, player) {
    const diceResult = game.rollDice();

    if (diceResult.isDoubles) {
      // Released from jail
      player.releaseFromJail();
      const moveResult = game.moveCurrentPlayer(diceResult.total);
      const landingResult = game.handleLanding(player);
      
      return {
        diceResult,
        releasedFromJail: true,
        moveResult,
        landingResult
      };
    }

    player.jailTurns++;
    
    // After 3 failed attempts, must pay bail
    if (player.jailTurns >= 3) {
      return {
        diceResult,
        mustPayBail: true,
        jailTurns: player.jailTurns
      };
    }

    return {
      diceResult,
      stayInJail: true,
      jailTurns: player.jailTurns
    };
  }

  /**
   * Handle buying property
   */
  handleBuyProperty(game, player, propertyId) {
    const property = game.buyProperty(player, propertyId);
    game.turnPhase = 'POST_ROLL';
    return { property: property.getPublicInfo() };
  }

  /**
   * Handle declining to buy property (starts auction)
   */
  handleDeclineProperty(game, propertyId) {
    const auction = game.startAuction(propertyId);
    return { auction };
  }

  /**
   * Handle auction bid
   */
  handleAuctionBid(game, player, amount) {
    const auction = game.placeBid(player.id, amount);
    return { auction };
  }

  /**
   * Handle auction pass
   */
  handleAuctionPass(game, player) {
    const result = game.passAuction(player.id);
    if (!game.activeAuction) {
      return { auctionEnded: true, result };
    }
    return { auction: game.activeAuction };
  }

  /**
   * Handle paying rent
   */
  handlePayRent(game, player, propertyId, amount) {
    const property = game.properties[propertyId];
    const owner = game.players.find(p => p.id === property.ownerId);
    
    if (!player.canAfford(amount)) {
      return { cannotAfford: true, amount };
    }

    player.removeMoney(amount);
    owner.addMoney(amount);
    game.turnPhase = 'POST_ROLL';
    
    return { paid: amount, to: owner.id };
  }

  /**
   * Handle paying tax
   */
  handlePayTax(game, player, amount) {
    if (!player.canAfford(amount)) {
      return { cannotAfford: true, amount };
    }

    player.removeMoney(amount);
    game.turnPhase = 'POST_ROLL';
    
    return { paid: amount };
  }

  /**
   * Handle building a house
   */
  handleBuildHouse(game, player, propertyId) {
    const property = game.buildHouse(player, propertyId);
    return { property: property.getPublicInfo() };
  }

  /**
   * Handle building a hotel
   */
  handleBuildHotel(game, player, propertyId) {
    const property = game.buildHotel(player, propertyId);
    return { property: property.getPublicInfo() };
  }

  /**
   * Handle selling a house
   */
  handleSellHouse(game, player, propertyId) {
    const property = game.sellHouse(player, propertyId);
    return { property: property.getPublicInfo() };
  }

  /**
   * Handle mortgaging
   */
  handleMortgage(game, player, propertyId) {
    const property = game.mortgageProperty(player, propertyId);
    return { property: property.getPublicInfo() };
  }

  /**
   * Handle unmortgaging
   */
  handleUnmortgage(game, player, propertyId) {
    const property = game.unmortgageProperty(player, propertyId);
    return { property: property.getPublicInfo() };
  }

  /**
   * Handle paying bail
   */
  handlePayBail(game, player) {
    const success = game.payBail(player);
    return { success, released: success };
  }

  /**
   * Handle using jail free card
   */
  handleUseJailFreeCard(game, player) {
    const success = game.useJailFreeCard(player);
    return { success, released: success };
  }

  /**
   * Handle trade offer
   */
  handleTradeOffer(game, player, offer) {
    const trade = {
      id: Date.now().toString(),
      fromPlayerId: player.id,
      toPlayerId: offer.toPlayerId,
      offering: offer.offering, // { money, properties, jailFreeCards }
      requesting: offer.requesting, // { money, properties, jailFreeCards }
      status: 'PENDING',
      createdAt: Date.now()
    };

    game.activeTrades.push(trade);
    return { trade };
  }

  /**
   * Handle trade acceptance
   */
  handleTradeAccept(game, player, tradeId) {
    const tradeIndex = game.activeTrades.findIndex(t => t.id === tradeId);
    if (tradeIndex === -1) {
      throw new Error('Trade not found');
    }

    const trade = game.activeTrades[tradeIndex];
    if (trade.toPlayerId !== player.id) {
      throw new Error('Not your trade to accept');
    }

    const fromPlayer = game.players.find(p => p.id === trade.fromPlayerId);
    const toPlayer = player;

    // Execute trade
    // Transfer money
    if (trade.offering.money > 0) {
      fromPlayer.removeMoney(trade.offering.money);
      toPlayer.addMoney(trade.offering.money);
    }
    if (trade.requesting.money > 0) {
      toPlayer.removeMoney(trade.requesting.money);
      fromPlayer.addMoney(trade.requesting.money);
    }

    // Transfer properties
    for (const propId of (trade.offering.properties || [])) {
      const prop = game.properties[propId];
      prop.transferTo(toPlayer.id);
      fromPlayer.removeProperty(propId);
      toPlayer.addProperty(propId);
    }
    for (const propId of (trade.requesting.properties || [])) {
      const prop = game.properties[propId];
      prop.transferTo(fromPlayer.id);
      toPlayer.removeProperty(propId);
      fromPlayer.addProperty(propId);
    }

    // Remove trade
    game.activeTrades.splice(tradeIndex, 1);
    trade.status = 'ACCEPTED';

    return { trade };
  }

  /**
   * Handle trade rejection
   */
  handleTradeReject(game, player, tradeId) {
    const tradeIndex = game.activeTrades.findIndex(t => t.id === tradeId);
    if (tradeIndex === -1) {
      throw new Error('Trade not found');
    }

    const trade = game.activeTrades[tradeIndex];
    game.activeTrades.splice(tradeIndex, 1);
    trade.status = 'REJECTED';

    return { trade };
  }

  /**
   * Handle ending turn
   */
  handleEndTurn(game, player) {
    const nextPlayer = game.endTurn();
    return {
      nextPlayerId: nextPlayer?.id,
      turnNumber: game.turnNumber
    };
  }

  /**
   * Handle bankruptcy
   */
  handleBankruptcy(game, player, creditorId) {
    game.declareBankruptcy(player, creditorId);
    return {
      bankruptPlayerId: player.id,
      gameOver: game.phase === 'ENDED',
      winnerId: game.winnerId
    };
  }

  /**
   * End a game
   */
  endGame(gameId) {
    const game = this.games.get(gameId);
    if (game) {
      // Clean up player mappings
      for (const player of game.players) {
        this.playerGameMap.delete(player.id);
      }
      this.games.delete(gameId);
    }
  }

  /**
   * Get active game count
   */
  getActiveGameCount() {
    return this.games.size;
  }
}
