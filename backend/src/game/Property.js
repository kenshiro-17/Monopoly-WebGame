/**
 * Property Model
 * Represents a property on the board with ownership and development state
 */

import { BoardSpaces, SpaceType, ColorGroup, MonopolyRequirements, MAX_HOUSES, MAX_HOTELS } from '../shared/GameConstants.js';

export class Property {
  constructor(spaceId) {
    const space = BoardSpaces[spaceId];
    
    if (!space || ![SpaceType.PROPERTY, SpaceType.RAILROAD, SpaceType.UTILITY].includes(space.type)) {
      throw new Error(`Invalid property space ID: ${spaceId}`);
    }

    this.id = spaceId;
    this.name = space.name;
    this.type = space.type;
    this.group = space.group;
    this.price = space.price;
    
    // Property-specific data
    if (space.type === SpaceType.PROPERTY) {
      this.rent = space.rent; // Array: [base, 1house, 2house, 3house, 4house, hotel]
      this.houseCost = space.houseCost;
    }
    
    // State
    this.ownerId = null;
    this.houses = 0;
    this.hotel = false;
    this.isMortgaged = false;
    this.mortgageValue = Math.floor(this.price / 2);
    this.unmortgageCost = Math.floor(this.mortgageValue * 1.1); // 10% interest
  }

  /**
   * Calculate current rent
   */
  calculateRent(gameState, diceRoll = null) {
    if (this.isMortgaged || !this.ownerId) {
      return 0;
    }

    const owner = gameState.players.find(p => p.id === this.ownerId);
    if (!owner) return 0;

    switch (this.type) {
      case SpaceType.PROPERTY:
        return this.calculatePropertyRent(gameState, owner);
      case SpaceType.RAILROAD:
        return this.calculateRailroadRent(gameState, owner);
      case SpaceType.UTILITY:
        return this.calculateUtilityRent(gameState, owner, diceRoll);
      default:
        return 0;
    }
  }

  /**
   * Calculate rent for regular property
   */
  calculatePropertyRent(gameState, owner) {
    if (this.hotel) {
      return this.rent[5]; // Hotel rent
    }
    
    if (this.houses > 0) {
      return this.rent[this.houses];
    }
    
    // Check for monopoly (double rent for unimproved properties)
    if (this.hasMonopoly(gameState, owner)) {
      return this.rent[0] * 2;
    }
    
    return this.rent[0];
  }

  /**
   * Calculate rent for railroad
   */
  calculateRailroadRent(gameState, owner) {
    const railroads = this.countOwnedInGroup(gameState, owner, ColorGroup.RAILROAD);
    const rentTable = [25, 50, 100, 200];
    return rentTable[railroads - 1] || 0;
  }

  /**
   * Calculate rent for utility
   */
  calculateUtilityRent(gameState, owner, diceRoll) {
    if (!diceRoll) return 0;
    
    const utilities = this.countOwnedInGroup(gameState, owner, ColorGroup.UTILITY);
    const multiplier = utilities === 2 ? 10 : 4;
    return diceRoll * multiplier;
  }

  /**
   * Count properties owned by player in a color group
   */
  countOwnedInGroup(gameState, owner, group) {
    let count = 0;
    for (const propId of owner.properties) {
      const prop = gameState.properties[propId];
      if (prop && prop.group === group) {
        count++;
      }
    }
    return count;
  }

  /**
   * Check if owner has a monopoly on this color group
   */
  hasMonopoly(gameState, owner) {
    const required = MonopolyRequirements[this.group];
    const owned = this.countOwnedInGroup(gameState, owner, this.group);
    return owned >= required;
  }

  /**
   * Check if a house can be built
   */
  canBuildHouse(gameState) {
    if (this.type !== SpaceType.PROPERTY) return false;
    if (this.isMortgaged) return false;
    if (this.hotel) return false;
    if (this.houses >= MAX_HOUSES) return false;
    
    const owner = gameState.players.find(p => p.id === this.ownerId);
    if (!owner) return false;
    
    // Must have monopoly
    if (!this.hasMonopoly(gameState, owner)) return false;
    
    // Must have enough money
    if (!owner.canAfford(this.houseCost)) return false;
    
    // Check even building rule
    if (!this.checkEvenBuilding(gameState, owner, 1)) return false;
    
    // Check house availability in bank
    if (gameState.availableHouses <= 0) return false;
    
    return true;
  }

  /**
   * Check if a hotel can be built
   */
  canBuildHotel(gameState) {
    if (this.type !== SpaceType.PROPERTY) return false;
    if (this.isMortgaged) return false;
    if (this.hotel) return false;
    if (this.houses !== MAX_HOUSES) return false;
    
    const owner = gameState.players.find(p => p.id === this.ownerId);
    if (!owner) return false;
    
    if (!owner.canAfford(this.houseCost)) return false;
    
    // Check hotel availability in bank
    if (gameState.availableHotels <= 0) return false;
    
    return true;
  }

  /**
   * Check even building rule
   * Houses must be built evenly across a color group
   */
  checkEvenBuilding(gameState, owner, additionalHouses) {
    const groupProperties = [];
    for (const propId of owner.properties) {
      const prop = gameState.properties[propId];
      if (prop && prop.group === this.group && prop.type === SpaceType.PROPERTY) {
        groupProperties.push(prop);
      }
    }

    // Get the minimum houses in the group (excluding mortgaged)
    let minHouses = Infinity;
    for (const prop of groupProperties) {
      if (!prop.isMortgaged) {
        const houses = prop.id === this.id ? prop.houses + additionalHouses : prop.houses;
        minHouses = Math.min(minHouses, houses);
      }
    }

    // This property's new house count should not exceed min + 1
    return (this.houses + additionalHouses) <= minHouses + 1;
  }

  /**
   * Build a house on this property
   */
  buildHouse() {
    if (this.houses < MAX_HOUSES) {
      this.houses++;
      return true;
    }
    return false;
  }

  /**
   * Build a hotel on this property
   */
  buildHotel() {
    if (this.houses === MAX_HOUSES && !this.hotel) {
      this.houses = 0;
      this.hotel = true;
      return true;
    }
    return false;
  }

  /**
   * Sell a house from this property
   */
  sellHouse() {
    if (this.houses > 0) {
      this.houses--;
      return Math.floor(this.houseCost / 2);
    }
    return 0;
  }

  /**
   * Sell hotel from this property
   */
  sellHotel() {
    if (this.hotel) {
      this.hotel = false;
      this.houses = MAX_HOUSES;
      return Math.floor(this.houseCost / 2);
    }
    return 0;
  }

  /**
   * Mortgage this property
   */
  mortgage() {
    if (!this.isMortgaged && this.houses === 0 && !this.hotel) {
      this.isMortgaged = true;
      return this.mortgageValue;
    }
    return 0;
  }

  /**
   * Unmortgage this property
   */
  unmortgage() {
    if (this.isMortgaged) {
      this.isMortgaged = false;
      return this.unmortgageCost;
    }
    return 0;
  }

  /**
   * Transfer property to new owner
   */
  transferTo(newOwnerId, clearMortgage = false) {
    this.ownerId = newOwnerId;
    if (clearMortgage) {
      this.isMortgaged = false;
    }
  }

  /**
   * Get public property info
   */
  getPublicInfo() {
    return {
      id: this.id,
      name: this.name,
      type: this.type,
      group: this.group,
      price: this.price,
      ownerId: this.ownerId,
      houses: this.houses,
      hotel: this.hotel,
      isMortgaged: this.isMortgaged,
      mortgageValue: this.mortgageValue,
      unmortgageCost: this.unmortgageCost,
      currentRent: this.rent ? this.rent[0] : null,
      houseCost: this.houseCost || null
    };
  }

  /**
   * Serialize property for persistence
   */
  serialize() {
    return {
      id: this.id,
      ownerId: this.ownerId,
      houses: this.houses,
      hotel: this.hotel,
      isMortgaged: this.isMortgaged
    };
  }

  /**
   * Deserialize property from persistence
   */
  static deserialize(data) {
    const property = new Property(data.id);
    property.ownerId = data.ownerId;
    property.houses = data.houses;
    property.hotel = data.hotel;
    property.isMortgaged = data.isMortgaged;
    return property;
  }
}

/**
 * Initialize all properties for a new game
 */
export function initializeProperties() {
  const properties = {};
  
  for (const space of BoardSpaces) {
    if ([SpaceType.PROPERTY, SpaceType.RAILROAD, SpaceType.UTILITY].includes(space.type)) {
      properties[space.id] = new Property(space.id);
    }
  }
  
  return properties;
}
