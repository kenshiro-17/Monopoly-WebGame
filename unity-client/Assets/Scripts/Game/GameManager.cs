// Monopoly Game - Game Manager
// Central game state management for the client

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Monopoly.Shared;
using Monopoly.Network;

namespace Monopoly.Game
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        
        [Header("Game State")]
        [SerializeField] private GamePhase currentPhase = GamePhase.Waiting;
        [SerializeField] private TurnPhase currentTurnPhase = TurnPhase.PreRoll;
        
        // Game data
        private string gameId;
        private List<PlayerState> players = new List<PlayerState>();
        private Dictionary<int, PropertyState> properties = new Dictionary<int, PropertyState>();
        private string currentPlayerId;
        private string localPlayerId;
        private int turnNumber;
        private int doublesCount;
        private DiceResult lastDiceRoll;
        private AuctionState activeAuction;
        private List<TradeState> activeTrades = new List<TradeState>();
        
        // Bank resources
        private int availableHouses = 32;
        private int availableHotels = 12;
        
        // Events
        public event Action<GamePhase> OnPhaseChanged;
        public event Action<TurnPhase> OnTurnPhaseChanged;
        public event Action<PlayerState> OnPlayerUpdated;
        public event Action<PropertyState> OnPropertyUpdated;
        public event Action<string> OnTurnChanged;
        public event Action<DiceResult> OnDiceRolled;
        public event Action<int, int> OnTokenMoved;
        public event Action<AuctionState> OnAuctionUpdated;
        public event Action<TradeState> OnTradeUpdated;
        public event Action<CardData> OnCardDrawn;
        public event Action<string, int> OnRentPaid;
        public event Action<string> OnPlayerBankrupt;
        public event Action<string> OnGameEnded;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            InitializeProperties();
            SubscribeToNetworkEvents();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromNetworkEvents();
        }
        
        #region Initialization
        
        private void InitializeProperties()
        {
            properties.Clear();
            
            foreach (var space in BoardData.Spaces)
            {
                if (space.Type == SpaceType.Property || 
                    space.Type == SpaceType.Railroad || 
                    space.Type == SpaceType.Utility)
                {
                    properties[space.Id] = new PropertyState(space);
                }
            }
        }
        
        private void SubscribeToNetworkEvents()
        {
            var client = WebSocketClient.Instance;
            if (client != null)
            {
                client.OnGameStateUpdate += HandleGameStateUpdate;
                client.OnTurnStart += HandleTurnStart;
                client.OnDiceResult += HandleDiceResult;
                client.OnTokenMove += HandleTokenMove;
                client.OnAuctionStart += HandleAuctionStart;
                client.OnAuctionUpdate += HandleAuctionUpdate;
                client.OnTradeOffer += HandleTradeOffer;
                client.OnCardDrawn += HandleCardDrawn;
                client.OnGameOver += HandleGameOver;
            }
        }
        
        private void UnsubscribeFromNetworkEvents()
        {
            var client = WebSocketClient.Instance;
            if (client != null)
            {
                client.OnGameStateUpdate -= HandleGameStateUpdate;
                client.OnTurnStart -= HandleTurnStart;
                client.OnDiceResult -= HandleDiceResult;
                client.OnTokenMove -= HandleTokenMove;
                client.OnAuctionStart -= HandleAuctionStart;
                client.OnAuctionUpdate -= HandleAuctionUpdate;
                client.OnTradeOffer -= HandleTradeOffer;
                client.OnCardDrawn -= HandleCardDrawn;
                client.OnGameOver -= HandleGameOver;
            }
        }
        
        #endregion
        
        #region Network Event Handlers
        
        private void HandleGameStateUpdate(GameStateData state)
        {
            gameId = state.id;
            currentPhase = Enum.Parse<GamePhase>(state.phase, true);
            currentTurnPhase = Enum.Parse<TurnPhase>(state.turnPhase, true);
            currentPlayerId = state.currentPlayerId;
            turnNumber = state.turnNumber;
            doublesCount = state.doublesCount;
            lastDiceRoll = state.lastDiceRoll;
            availableHouses = state.availableHouses;
            availableHotels = state.availableHotels;
            
            // Update players
            players.Clear();
            foreach (var playerData in state.players)
            {
                players.Add(new PlayerState(playerData));
            }
            
            // Update properties
            foreach (var kvp in state.properties)
            {
                if (int.TryParse(kvp.Key, out int propId) && properties.ContainsKey(propId))
                {
                    properties[propId].UpdateFromData(kvp.Value);
                    OnPropertyUpdated?.Invoke(properties[propId]);
                }
            }
            
            // Update auction
            if (state.activeAuction != null)
            {
                activeAuction = new AuctionState(state.activeAuction);
            }
            else
            {
                activeAuction = null;
            }
            
            OnPhaseChanged?.Invoke(currentPhase);
            OnTurnPhaseChanged?.Invoke(currentTurnPhase);
        }
        
        private void HandleTurnStart(string playerId, int turn)
        {
            currentPlayerId = playerId;
            turnNumber = turn;
            currentTurnPhase = TurnPhase.PreRoll;
            doublesCount = 0;
            
            OnTurnChanged?.Invoke(playerId);
            OnTurnPhaseChanged?.Invoke(currentTurnPhase);
        }
        
        private void HandleDiceResult(DiceResult result)
        {
            lastDiceRoll = result;
            if (result.isDoubles)
            {
                doublesCount++;
            }
            
            OnDiceRolled?.Invoke(result);
        }
        
        private void HandleTokenMove(string playerId, int from, int to, bool passedGo)
        {
            var player = GetPlayer(playerId);
            if (player != null)
            {
                player.Position = to;
                if (passedGo)
                {
                    player.Money += GameConstants.GoSalary;
                }
                OnPlayerUpdated?.Invoke(player);
            }
            
            OnTokenMoved?.Invoke(from, to);
        }
        
        private void HandleAuctionStart(AuctionData data)
        {
            activeAuction = new AuctionState(data);
            OnAuctionUpdated?.Invoke(activeAuction);
        }
        
        private void HandleAuctionUpdate(AuctionData data)
        {
            if (data != null)
            {
                activeAuction = new AuctionState(data);
            }
            else
            {
                activeAuction = null;
            }
            OnAuctionUpdated?.Invoke(activeAuction);
        }
        
        private void HandleTradeOffer(TradeData data)
        {
            var trade = new TradeState(data);
            activeTrades.Add(trade);
            OnTradeUpdated?.Invoke(trade);
        }
        
        private void HandleCardDrawn(CardData card)
        {
            OnCardDrawn?.Invoke(card);
        }
        
        private void HandleGameOver(string winnerId)
        {
            currentPhase = GamePhase.Ended;
            OnPhaseChanged?.Invoke(currentPhase);
            OnGameEnded?.Invoke(winnerId);
        }
        
        #endregion
        
        #region Game Actions
        
        public void RollDice()
        {
            if (!IsMyTurn || currentTurnPhase != TurnPhase.PreRoll) return;
            
            currentTurnPhase = TurnPhase.Rolling;
            OnTurnPhaseChanged?.Invoke(currentTurnPhase);
            
            WebSocketClient.Instance?.SendRollDice();
        }
        
        public void BuyProperty(int propertyId)
        {
            if (!IsMyTurn) return;
            
            var property = GetProperty(propertyId);
            if (property == null || property.OwnerId != null) return;
            
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null || localPlayer.Money < property.Price) return;
            
            WebSocketClient.Instance?.SendBuyProperty(propertyId);
        }
        
        public void DeclineProperty(int propertyId)
        {
            if (!IsMyTurn) return;
            
            WebSocketClient.Instance?.SendDeclineProperty(propertyId);
        }
        
        public void PlaceBid(int amount)
        {
            if (activeAuction == null) return;
            
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null || localPlayer.Money < amount) return;
            if (amount <= activeAuction.CurrentBid) return;
            
            WebSocketClient.Instance?.SendAuctionBid(amount);
        }
        
        public void PassAuction()
        {
            if (activeAuction == null) return;
            
            WebSocketClient.Instance?.SendAuctionPass();
        }
        
        public void BuildHouse(int propertyId)
        {
            var property = GetProperty(propertyId);
            if (property == null) return;
            
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null) return;
            
            if (!CanBuildHouse(propertyId)) return;
            
            WebSocketClient.Instance?.SendBuildHouse(propertyId);
        }
        
        public void SellHouse(int propertyId)
        {
            var property = GetProperty(propertyId);
            if (property == null || property.Houses <= 0) return;
            
            WebSocketClient.Instance?.SendSellHouse(propertyId);
        }
        
        public void MortgageProperty(int propertyId)
        {
            var property = GetProperty(propertyId);
            if (property == null || property.IsMortgaged) return;
            if (property.Houses > 0 || property.Hotel) return;
            
            WebSocketClient.Instance?.SendMortgageProperty(propertyId);
        }
        
        public void UnmortgageProperty(int propertyId)
        {
            var property = GetProperty(propertyId);
            if (property == null || !property.IsMortgaged) return;
            
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null || localPlayer.Money < property.UnmortgageCost) return;
            
            WebSocketClient.Instance?.SendUnmortgageProperty(propertyId);
        }
        
        public void PayBail()
        {
            if (!IsMyTurn) return;
            
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null || !localPlayer.InJail) return;
            if (localPlayer.Money < GameConstants.JailBail) return;
            
            WebSocketClient.Instance?.SendPayBail();
        }
        
        public void UseJailFreeCard()
        {
            if (!IsMyTurn) return;
            
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null || !localPlayer.InJail) return;
            if (!localPlayer.HasGetOutOfJailFree) return;
            
            WebSocketClient.Instance?.SendUseJailFreeCard();
        }
        
        public void ProposeTradeAsync(string toPlayerId, TradeOffer offering, TradeOffer requesting)
        {
            WebSocketClient.Instance?.SendTradeOffer(toPlayerId, offering, requesting);
        }
        
        public void AcceptTrade(string tradeId)
        {
            WebSocketClient.Instance?.SendTradeAccept(tradeId);
        }
        
        public void RejectTrade(string tradeId)
        {
            WebSocketClient.Instance?.SendTradeReject(tradeId);
        }
        
        public void EndTurn()
        {
            if (!IsMyTurn) return;
            if (currentTurnPhase != TurnPhase.PostRoll && currentTurnPhase != TurnPhase.PreRoll) return;
            
            WebSocketClient.Instance?.SendEndTurn();
        }
        
        public void DeclareBankruptcy(string creditorId = null)
        {
            WebSocketClient.Instance?.SendDeclareBankruptcy(creditorId);
        }
        
        #endregion
        
        #region Helper Methods
        
        public bool CanBuildHouse(int propertyId)
        {
            var property = GetProperty(propertyId);
            if (property == null) return false;
            if (property.OwnerId != localPlayerId) return false;
            if (property.IsMortgaged) return false;
            if (property.Hotel) return false;
            if (property.Houses >= GameConstants.MaxHouses) return false;
            if (availableHouses <= 0) return false;
            
            // Check monopoly
            if (!HasMonopoly(property.Group)) return false;
            
            // Check even building
            var groupProperties = GetPropertiesInGroup(property.Group);
            int minHouses = groupProperties.Min(p => p.Houses);
            if (property.Houses > minHouses) return false;
            
            // Check affordability
            var localPlayer = GetLocalPlayer();
            if (localPlayer == null || localPlayer.Money < property.HouseCost) return false;
            
            return true;
        }
        
        public bool HasMonopoly(ColorGroup group)
        {
            int required = BoardData.GetMonopolyRequirement(group);
            int owned = GetPropertiesInGroup(group).Count(p => p.OwnerId == localPlayerId);
            return owned >= required;
        }
        
        public List<PropertyState> GetPropertiesInGroup(ColorGroup group)
        {
            return properties.Values.Where(p => p.Group == group).ToList();
        }
        
        public List<PropertyState> GetPlayerProperties(string playerId)
        {
            return properties.Values.Where(p => p.OwnerId == playerId).ToList();
        }
        
        public PlayerState GetPlayer(string playerId)
        {
            return players.FirstOrDefault(p => p.Id == playerId);
        }
        
        public PlayerState GetLocalPlayer()
        {
            return GetPlayer(localPlayerId);
        }
        
        public PropertyState GetProperty(int propertyId)
        {
            return properties.TryGetValue(propertyId, out var prop) ? prop : null;
        }
        
        public void SetLocalPlayerId(string playerId)
        {
            localPlayerId = playerId;
        }
        
        #endregion
        
        #region Properties
        
        public bool IsMyTurn => currentPlayerId == localPlayerId;
        public GamePhase CurrentPhase => currentPhase;
        public TurnPhase CurrentTurnPhase => currentTurnPhase;
        public string CurrentPlayerId => currentPlayerId;
        public string LocalPlayerId => localPlayerId;
        public int TurnNumber => turnNumber;
        public int DoublesCount => doublesCount;
        public DiceResult LastDiceRoll => lastDiceRoll;
        public AuctionState ActiveAuction => activeAuction;
        public List<TradeState> ActiveTrades => activeTrades;
        public int AvailableHouses => availableHouses;
        public int AvailableHotels => availableHotels;
        public List<PlayerState> Players => players;
        
        #endregion
    }
    
    [Serializable]
    public class PlayerState
    {
        public string Id;
        public string Name;
        public int TokenId;
        public int Money;
        public int Position;
        public List<int> Properties;
        public bool InJail;
        public int JailTurns;
        public bool HasGetOutOfJailFree;
        public bool Connected;
        public bool IsReady;
        public bool IsHost;
        public bool IsBankrupt;
        
        public PlayerState(PlayerData data)
        {
            Id = data.id;
            Name = data.name;
            TokenId = data.tokenId;
            Money = data.money;
            Position = data.position;
            Properties = data.properties ?? new List<int>();
            InJail = data.inJail;
            JailTurns = data.jailTurns;
            HasGetOutOfJailFree = data.hasGetOutOfJailFree;
            Connected = data.connected;
            IsReady = data.isReady;
            IsHost = data.isHost;
            IsBankrupt = data.isBankrupt;
        }
        
        public Color GetTokenColor()
        {
            if (TokenId >= 0 && TokenId < BoardData.PlayerTokens.Length)
            {
                return BoardData.PlayerTokens[TokenId].Color;
            }
            return Color.white;
        }
    }
    
    [Serializable]
    public class PropertyState
    {
        public int Id;
        public string Name;
        public SpaceType Type;
        public ColorGroup Group;
        public int Price;
        public int[] Rent;
        public int HouseCost;
        public string OwnerId;
        public int Houses;
        public bool Hotel;
        public bool IsMortgaged;
        public int MortgageValue;
        public int UnmortgageCost;
        
        public PropertyState(BoardSpace space)
        {
            Id = space.Id;
            Name = space.Name;
            Type = space.Type;
            Group = space.Group;
            Price = space.Price;
            Rent = space.Rent;
            HouseCost = space.HouseCost;
            MortgageValue = Price / 2;
            UnmortgageCost = (int)(MortgageValue * 1.1f);
        }
        
        public void UpdateFromData(PropertyData data)
        {
            OwnerId = data.ownerId;
            Houses = data.houses;
            Hotel = data.hotel;
            IsMortgaged = data.isMortgaged;
        }
        
        public int GetCurrentRent(int diceRoll = 0, int ownedInGroup = 1)
        {
            if (IsMortgaged || string.IsNullOrEmpty(OwnerId))
                return 0;
            
            switch (Type)
            {
                case SpaceType.Property:
                    if (Hotel) return Rent[5];
                    if (Houses > 0) return Rent[Houses];
                    return Rent[0];
                    
                case SpaceType.Railroad:
                    return BoardData.RailroadRent[Mathf.Clamp(ownedInGroup - 1, 0, 3)];
                    
                case SpaceType.Utility:
                    int multiplier = ownedInGroup >= 2 ? 10 : 4;
                    return diceRoll * multiplier;
                    
                default:
                    return 0;
            }
        }
        
        public Color GetGroupColor()
        {
            return BoardData.GetGroupColor(Group);
        }
    }
    
    [Serializable]
    public class AuctionState
    {
        public int PropertyId;
        public int CurrentBid;
        public string CurrentBidderId;
        public List<string> Participants;
        public List<string> PassedPlayers;
        public long StartTime;
        
        public AuctionState(AuctionData data)
        {
            PropertyId = data.propertyId;
            CurrentBid = data.currentBid;
            CurrentBidderId = data.currentBidderId;
            Participants = data.participants ?? new List<string>();
            PassedPlayers = data.passedPlayers ?? new List<string>();
            StartTime = data.startTime;
        }
    }
    
    [Serializable]
    public class TradeState
    {
        public string Id;
        public string FromPlayerId;
        public string ToPlayerId;
        public TradeOffer Offering;
        public TradeOffer Requesting;
        public string Status;
        public long CreatedAt;
        
        public TradeState(TradeData data)
        {
            Id = data.id;
            FromPlayerId = data.fromPlayerId;
            ToPlayerId = data.toPlayerId;
            Offering = data.offering;
            Requesting = data.requesting;
            Status = data.status;
            CreatedAt = data.createdAt;
        }
    }
}
