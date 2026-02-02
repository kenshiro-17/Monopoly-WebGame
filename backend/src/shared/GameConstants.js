/**
 * Monopoly Game Constants
 * All game rules, board data, and configuration
 */

// Starting money for each player
export const STARTING_MONEY = 1500;

// Money received when passing GO
export const GO_SALARY = 200;

// Jail position on board
export const JAIL_POSITION = 10;

// Go to Jail position
export const GO_TO_JAIL_POSITION = 30;

// Bail amount to get out of jail
export const JAIL_BAIL = 50;

// Maximum turns in jail before forced to pay
export const MAX_JAIL_TURNS = 3;

// Maximum houses per property
export const MAX_HOUSES = 4;

// Maximum hotels per property (replaces houses)
export const MAX_HOTELS = 1;

// Turn timer in seconds
export const TURN_TIMER = 60;

// Reconnection grace period in seconds
export const RECONNECT_GRACE_PERIOD = 120;

// Board space types
export const SpaceType = {
  GO: 'GO',
  PROPERTY: 'PROPERTY',
  RAILROAD: 'RAILROAD',
  UTILITY: 'UTILITY',
  TAX: 'TAX',
  CHANCE: 'CHANCE',
  COMMUNITY_CHEST: 'COMMUNITY_CHEST',
  JAIL: 'JAIL',
  FREE_PARKING: 'FREE_PARKING',
  GO_TO_JAIL: 'GO_TO_JAIL'
};

// Property color groups
export const ColorGroup = {
  BROWN: 'BROWN',
  LIGHT_BLUE: 'LIGHT_BLUE',
  PINK: 'PINK',
  ORANGE: 'ORANGE',
  RED: 'RED',
  YELLOW: 'YELLOW',
  GREEN: 'GREEN',
  DARK_BLUE: 'DARK_BLUE',
  RAILROAD: 'RAILROAD',
  UTILITY: 'UTILITY'
};

// Properties per color group needed for monopoly
export const MonopolyRequirements = {
  [ColorGroup.BROWN]: 2,
  [ColorGroup.LIGHT_BLUE]: 3,
  [ColorGroup.PINK]: 3,
  [ColorGroup.ORANGE]: 3,
  [ColorGroup.RED]: 3,
  [ColorGroup.YELLOW]: 3,
  [ColorGroup.GREEN]: 3,
  [ColorGroup.DARK_BLUE]: 2,
  [ColorGroup.RAILROAD]: 4,
  [ColorGroup.UTILITY]: 2
};

// Complete board layout (40 spaces, 0-indexed)
export const BoardSpaces = [
  // Row 0: Bottom (right to left when facing board)
  { id: 0, name: 'GO', type: SpaceType.GO },
  { id: 1, name: 'Mediterranean Avenue', type: SpaceType.PROPERTY, group: ColorGroup.BROWN, price: 60, rent: [2, 10, 30, 90, 160, 250], houseCost: 50 },
  { id: 2, name: 'Community Chest', type: SpaceType.COMMUNITY_CHEST },
  { id: 3, name: 'Baltic Avenue', type: SpaceType.PROPERTY, group: ColorGroup.BROWN, price: 60, rent: [4, 20, 60, 180, 320, 450], houseCost: 50 },
  { id: 4, name: 'Income Tax', type: SpaceType.TAX, amount: 200 },
  { id: 5, name: 'Reading Railroad', type: SpaceType.RAILROAD, group: ColorGroup.RAILROAD, price: 200 },
  { id: 6, name: 'Oriental Avenue', type: SpaceType.PROPERTY, group: ColorGroup.LIGHT_BLUE, price: 100, rent: [6, 30, 90, 270, 400, 550], houseCost: 50 },
  { id: 7, name: 'Chance', type: SpaceType.CHANCE },
  { id: 8, name: 'Vermont Avenue', type: SpaceType.PROPERTY, group: ColorGroup.LIGHT_BLUE, price: 100, rent: [6, 30, 90, 270, 400, 550], houseCost: 50 },
  { id: 9, name: 'Connecticut Avenue', type: SpaceType.PROPERTY, group: ColorGroup.LIGHT_BLUE, price: 120, rent: [8, 40, 100, 300, 450, 600], houseCost: 50 },
  
  // Row 1: Left side (bottom to top)
  { id: 10, name: 'Jail / Just Visiting', type: SpaceType.JAIL },
  { id: 11, name: 'St. Charles Place', type: SpaceType.PROPERTY, group: ColorGroup.PINK, price: 140, rent: [10, 50, 150, 450, 625, 750], houseCost: 100 },
  { id: 12, name: 'Electric Company', type: SpaceType.UTILITY, group: ColorGroup.UTILITY, price: 150 },
  { id: 13, name: 'States Avenue', type: SpaceType.PROPERTY, group: ColorGroup.PINK, price: 140, rent: [10, 50, 150, 450, 625, 750], houseCost: 100 },
  { id: 14, name: 'Virginia Avenue', type: SpaceType.PROPERTY, group: ColorGroup.PINK, price: 160, rent: [12, 60, 180, 500, 700, 900], houseCost: 100 },
  { id: 15, name: 'Pennsylvania Railroad', type: SpaceType.RAILROAD, group: ColorGroup.RAILROAD, price: 200 },
  { id: 16, name: 'St. James Place', type: SpaceType.PROPERTY, group: ColorGroup.ORANGE, price: 180, rent: [14, 70, 200, 550, 750, 950], houseCost: 100 },
  { id: 17, name: 'Community Chest', type: SpaceType.COMMUNITY_CHEST },
  { id: 18, name: 'Tennessee Avenue', type: SpaceType.PROPERTY, group: ColorGroup.ORANGE, price: 180, rent: [14, 70, 200, 550, 750, 950], houseCost: 100 },
  { id: 19, name: 'New York Avenue', type: SpaceType.PROPERTY, group: ColorGroup.ORANGE, price: 200, rent: [16, 80, 220, 600, 800, 1000], houseCost: 100 },
  
  // Row 2: Top (left to right)
  { id: 20, name: 'Free Parking', type: SpaceType.FREE_PARKING },
  { id: 21, name: 'Kentucky Avenue', type: SpaceType.PROPERTY, group: ColorGroup.RED, price: 220, rent: [18, 90, 250, 700, 875, 1050], houseCost: 150 },
  { id: 22, name: 'Chance', type: SpaceType.CHANCE },
  { id: 23, name: 'Indiana Avenue', type: SpaceType.PROPERTY, group: ColorGroup.RED, price: 220, rent: [18, 90, 250, 700, 875, 1050], houseCost: 150 },
  { id: 24, name: 'Illinois Avenue', type: SpaceType.PROPERTY, group: ColorGroup.RED, price: 240, rent: [20, 100, 300, 750, 925, 1100], houseCost: 150 },
  { id: 25, name: 'B&O Railroad', type: SpaceType.RAILROAD, group: ColorGroup.RAILROAD, price: 200 },
  { id: 26, name: 'Atlantic Avenue', type: SpaceType.PROPERTY, group: ColorGroup.YELLOW, price: 260, rent: [22, 110, 330, 800, 975, 1150], houseCost: 150 },
  { id: 27, name: 'Ventnor Avenue', type: SpaceType.PROPERTY, group: ColorGroup.YELLOW, price: 260, rent: [22, 110, 330, 800, 975, 1150], houseCost: 150 },
  { id: 28, name: 'Water Works', type: SpaceType.UTILITY, group: ColorGroup.UTILITY, price: 150 },
  { id: 29, name: 'Marvin Gardens', type: SpaceType.PROPERTY, group: ColorGroup.YELLOW, price: 280, rent: [24, 120, 360, 850, 1025, 1200], houseCost: 150 },
  
  // Row 3: Right side (top to bottom)
  { id: 30, name: 'Go To Jail', type: SpaceType.GO_TO_JAIL },
  { id: 31, name: 'Pacific Avenue', type: SpaceType.PROPERTY, group: ColorGroup.GREEN, price: 300, rent: [26, 130, 390, 900, 1100, 1275], houseCost: 200 },
  { id: 32, name: 'North Carolina Avenue', type: SpaceType.PROPERTY, group: ColorGroup.GREEN, price: 300, rent: [26, 130, 390, 900, 1100, 1275], houseCost: 200 },
  { id: 33, name: 'Community Chest', type: SpaceType.COMMUNITY_CHEST },
  { id: 34, name: 'Pennsylvania Avenue', type: SpaceType.PROPERTY, group: ColorGroup.GREEN, price: 320, rent: [28, 150, 450, 1000, 1200, 1400], houseCost: 200 },
  { id: 35, name: 'Short Line Railroad', type: SpaceType.RAILROAD, group: ColorGroup.RAILROAD, price: 200 },
  { id: 36, name: 'Chance', type: SpaceType.CHANCE },
  { id: 37, name: 'Park Place', type: SpaceType.PROPERTY, group: ColorGroup.DARK_BLUE, price: 350, rent: [35, 175, 500, 1100, 1300, 1500], houseCost: 200 },
  { id: 38, name: 'Luxury Tax', type: SpaceType.TAX, amount: 100 },
  { id: 39, name: 'Boardwalk', type: SpaceType.PROPERTY, group: ColorGroup.DARK_BLUE, price: 400, rent: [50, 200, 600, 1400, 1700, 2000], houseCost: 200 }
];

// Railroad rent based on number owned
export const RailroadRent = [25, 50, 100, 200];

// Utility rent multipliers based on number owned
export const UtilityMultiplier = [4, 10];

// Chance cards
export const ChanceCards = [
  { id: 1, text: 'Advance to Boardwalk', action: 'MOVE_TO', destination: 39 },
  { id: 2, text: 'Advance to Go (Collect $200)', action: 'MOVE_TO', destination: 0 },
  { id: 3, text: 'Advance to Illinois Avenue. If you pass Go, collect $200', action: 'MOVE_TO', destination: 24 },
  { id: 4, text: 'Advance to St. Charles Place. If you pass Go, collect $200', action: 'MOVE_TO', destination: 11 },
  { id: 5, text: 'Advance to the nearest Railroad. If unowned, you may buy it. If owned, pay twice the rental.', action: 'MOVE_TO_NEAREST', type: 'RAILROAD', doubleRent: true },
  { id: 6, text: 'Advance to the nearest Railroad. If unowned, you may buy it. If owned, pay twice the rental.', action: 'MOVE_TO_NEAREST', type: 'RAILROAD', doubleRent: true },
  { id: 7, text: 'Advance to the nearest Utility. If unowned, you may buy it. If owned, throw dice and pay 10 times the amount.', action: 'MOVE_TO_NEAREST', type: 'UTILITY', multiplier: 10 },
  { id: 8, text: 'Bank pays you dividend of $50', action: 'COLLECT', amount: 50 },
  { id: 9, text: 'Get Out of Jail Free', action: 'GET_OUT_OF_JAIL_FREE' },
  { id: 10, text: 'Go Back 3 Spaces', action: 'MOVE_BACK', spaces: 3 },
  { id: 11, text: 'Go to Jail. Go directly to Jail, do not pass Go, do not collect $200', action: 'GO_TO_JAIL' },
  { id: 12, text: 'Make general repairs on all your property. For each house pay $25, for each hotel pay $100', action: 'REPAIRS', houseCost: 25, hotelCost: 100 },
  { id: 13, text: 'Speeding fine $15', action: 'PAY', amount: 15 },
  { id: 14, text: 'Take a trip to Reading Railroad. If you pass Go, collect $200', action: 'MOVE_TO', destination: 5 },
  { id: 15, text: 'You have been elected Chairman of the Board. Pay each player $50', action: 'PAY_EACH_PLAYER', amount: 50 },
  { id: 16, text: 'Your building loan matures. Collect $150', action: 'COLLECT', amount: 150 }
];

// Community Chest cards
export const CommunityChestCards = [
  { id: 1, text: 'Advance to Go (Collect $200)', action: 'MOVE_TO', destination: 0 },
  { id: 2, text: 'Bank error in your favor. Collect $200', action: 'COLLECT', amount: 200 },
  { id: 3, text: 'Doctor\'s fee. Pay $50', action: 'PAY', amount: 50 },
  { id: 4, text: 'From sale of stock you get $50', action: 'COLLECT', amount: 50 },
  { id: 5, text: 'Get Out of Jail Free', action: 'GET_OUT_OF_JAIL_FREE' },
  { id: 6, text: 'Go to Jail. Go directly to jail, do not pass Go, do not collect $200', action: 'GO_TO_JAIL' },
  { id: 7, text: 'Holiday fund matures. Receive $100', action: 'COLLECT', amount: 100 },
  { id: 8, text: 'Income tax refund. Collect $20', action: 'COLLECT', amount: 20 },
  { id: 9, text: 'It is your birthday. Collect $10 from every player', action: 'COLLECT_FROM_EACH_PLAYER', amount: 10 },
  { id: 10, text: 'Life insurance matures. Collect $100', action: 'COLLECT', amount: 100 },
  { id: 11, text: 'Pay hospital fees of $100', action: 'PAY', amount: 100 },
  { id: 12, text: 'Pay school fees of $50', action: 'PAY', amount: 50 },
  { id: 13, text: 'Receive $25 consultancy fee', action: 'COLLECT', amount: 25 },
  { id: 14, text: 'You are assessed for street repair. $40 per house, $115 per hotel', action: 'REPAIRS', houseCost: 40, hotelCost: 115 },
  { id: 15, text: 'You have won second prize in a beauty contest. Collect $10', action: 'COLLECT', amount: 10 },
  { id: 16, text: 'You inherit $100', action: 'COLLECT', amount: 100 }
];

// Player tokens/pieces
export const PlayerTokens = [
  { id: 0, name: 'Car', color: '#E74C3C' },
  { id: 1, name: 'Dog', color: '#3498DB' },
  { id: 2, name: 'Hat', color: '#2ECC71' },
  { id: 3, name: 'Ship', color: '#9B59B6' },
  { id: 4, name: 'Thimble', color: '#F39C12' },
  { id: 5, name: 'Boot', color: '#1ABC9C' },
  { id: 6, name: 'Wheelbarrow', color: '#E91E63' },
  { id: 7, name: 'Cat', color: '#607D8B' }
];

// Game message types
export const MessageType = {
  // Connection
  CONNECT: 'CONNECT',
  DISCONNECT: 'DISCONNECT',
  RECONNECT: 'RECONNECT',
  PING: 'PING',
  PONG: 'PONG',
  ERROR: 'ERROR',
  
  // Lobby
  LOBBY_UPDATE: 'LOBBY_UPDATE',
  PLAYER_JOINED: 'PLAYER_JOINED',
  PLAYER_LEFT: 'PLAYER_LEFT',
  PLAYER_READY: 'PLAYER_READY',
  CHAT_MESSAGE: 'CHAT_MESSAGE',
  START_GAME: 'START_GAME',
  
  // Game state
  GAME_STATE: 'GAME_STATE',
  TURN_START: 'TURN_START',
  TURN_END: 'TURN_END',
  TIMER_UPDATE: 'TIMER_UPDATE',
  
  // Player actions
  ROLL_DICE: 'ROLL_DICE',
  DICE_RESULT: 'DICE_RESULT',
  MOVE_TOKEN: 'MOVE_TOKEN',
  BUY_PROPERTY: 'BUY_PROPERTY',
  AUCTION_START: 'AUCTION_START',
  AUCTION_BID: 'AUCTION_BID',
  AUCTION_END: 'AUCTION_END',
  PAY_RENT: 'PAY_RENT',
  BUILD_HOUSE: 'BUILD_HOUSE',
  SELL_HOUSE: 'SELL_HOUSE',
  MORTGAGE_PROPERTY: 'MORTGAGE_PROPERTY',
  UNMORTGAGE_PROPERTY: 'UNMORTGAGE_PROPERTY',
  
  // Trading
  TRADE_OFFER: 'TRADE_OFFER',
  TRADE_COUNTER: 'TRADE_COUNTER',
  TRADE_ACCEPT: 'TRADE_ACCEPT',
  TRADE_REJECT: 'TRADE_REJECT',
  TRADE_CANCEL: 'TRADE_CANCEL',
  
  // Cards
  DRAW_CARD: 'DRAW_CARD',
  CARD_RESULT: 'CARD_RESULT',
  USE_GET_OUT_OF_JAIL: 'USE_GET_OUT_OF_JAIL',
  
  // Jail
  JAIL_OPTIONS: 'JAIL_OPTIONS',
  PAY_BAIL: 'PAY_BAIL',
  
  // Bankruptcy
  BANKRUPTCY: 'BANKRUPTCY',
  GAME_OVER: 'GAME_OVER'
};

// Game phases
export const GamePhase = {
  WAITING: 'WAITING',
  STARTING: 'STARTING',
  PLAYING: 'PLAYING',
  PAUSED: 'PAUSED',
  ENDED: 'ENDED'
};

// Turn phases
export const TurnPhase = {
  PRE_ROLL: 'PRE_ROLL',
  ROLLING: 'ROLLING',
  MOVING: 'MOVING',
  LANDED: 'LANDED',
  ACTION: 'ACTION',
  POST_ROLL: 'POST_ROLL',
  END_TURN: 'END_TURN'
};

export default {
  STARTING_MONEY,
  GO_SALARY,
  JAIL_POSITION,
  GO_TO_JAIL_POSITION,
  JAIL_BAIL,
  MAX_JAIL_TURNS,
  MAX_HOUSES,
  MAX_HOTELS,
  TURN_TIMER,
  RECONNECT_GRACE_PERIOD,
  SpaceType,
  ColorGroup,
  MonopolyRequirements,
  BoardSpaces,
  RailroadRent,
  UtilityMultiplier,
  ChanceCards,
  CommunityChestCards,
  PlayerTokens,
  MessageType,
  GamePhase,
  TurnPhase
};
