// Monopoly Game - Network Messages
// Message types for WebSocket communication

using System;
using System.Collections.Generic;

namespace Monopoly.Network
{
    [Serializable]
    public class NetworkMessage
    {
        public string type;
        public object data;
    }
    
    [Serializable]
    public class ConnectData
    {
        public string sessionToken;
        public string lobbyId;
        public string playerId;
    }
    
    [Serializable]
    public class ReconnectData
    {
        public string sessionToken;
    }
    
    [Serializable]
    public class ConnectResponse
    {
        public bool success;
        public LobbyData lobby;
        public string playerId;
    }
    
    [Serializable]
    public class ReconnectResponse
    {
        public bool success;
        public LobbyData lobby;
        public GameStateData gameState;
        public string playerId;
    }
    
    [Serializable]
    public class LobbyData
    {
        public string id;
        public string inviteCode;
        public int maxPlayers;
        public int playerCount;
        public List<PlayerData> players;
        public bool gameStarted;
        public long createdAt;
    }
    
    [Serializable]
    public class PlayerData
    {
        public string id;
        public string name;
        public int tokenId;
        public int money;
        public int position;
        public List<int> properties;
        public bool inJail;
        public int jailTurns;
        public bool hasGetOutOfJailFree;
        public bool connected;
        public bool isReady;
        public bool isHost;
        public bool isBankrupt;
    }
    
    [Serializable]
    public class PropertyData
    {
        public int id;
        public string name;
        public string type;
        public string group;
        public int price;
        public string ownerId;
        public int houses;
        public bool hotel;
        public bool isMortgaged;
        public int mortgageValue;
        public int unmortgageCost;
        public int? currentRent;
        public int? houseCost;
    }
    
    [Serializable]
    public class GameStateData
    {
        public string id;
        public string phase;
        public string turnPhase;
        public List<PlayerData> players;
        public string currentPlayerId;
        public int turnNumber;
        public int turnTimer;
        public long? turnStartTime;
        public DiceResult lastDiceRoll;
        public int doublesCount;
        public Dictionary<string, PropertyData> properties;
        public int availableHouses;
        public int availableHotels;
        public AuctionData activeAuction;
        public List<TradeData> activeTrades;
        public string winnerId;
    }
    
    [Serializable]
    public class DiceResult
    {
        public int die1;
        public int die2;
        public int total;
        public bool isDoubles;
    }
    
    [Serializable]
    public class AuctionData
    {
        public int propertyId;
        public int currentBid;
        public string currentBidderId;
        public List<string> participants;
        public List<string> passedPlayers;
        public long startTime;
    }
    
    [Serializable]
    public class TradeData
    {
        public string id;
        public string fromPlayerId;
        public string toPlayerId;
        public TradeOffer offering;
        public TradeOffer requesting;
        public string status;
        public long createdAt;
    }
    
    [Serializable]
    public class TradeOffer
    {
        public int money;
        public List<int> properties;
        public bool jailFreeCard;
    }
    
    [Serializable]
    public class CardData
    {
        public int id;
        public string text;
        public string action;
        public int? destination;
        public string type;
        public bool? doubleRent;
        public int? multiplier;
        public int? amount;
        public int? spaces;
        public int? houseCost;
        public int? hotelCost;
    }
    
    [Serializable]
    public class ChatMessageData
    {
        public string playerId;
        public string message;
        public long timestamp;
    }
    
    [Serializable]
    public class RollDiceResponse
    {
        public DiceResult diceResult;
        public MoveResult moveResult;
        public LandingResult landingResult;
        public bool sentToJail;
        public string reason;
        public bool releasedFromJail;
        public bool mustPayBail;
        public bool stayInJail;
        public int jailTurns;
    }
    
    [Serializable]
    public class MoveResult
    {
        public int oldPosition;
        public int newPosition;
        public bool passedGo;
    }
    
    [Serializable]
    public class LandingResult
    {
        public string type;
        public List<LandingAction> actions;
    }
    
    [Serializable]
    public class LandingAction
    {
        public string type;
        public int? propertyId;
        public int? price;
        public bool? canAfford;
        public string ownerId;
        public int? amount;
        public CardData card;
    }
    
    [Serializable]
    public class ErrorMessage
    {
        public string error;
        public long timestamp;
    }
    
    [Serializable]
    public class GameActionResult
    {
        public bool success;
        public string action;
        public object data;
    }
}
