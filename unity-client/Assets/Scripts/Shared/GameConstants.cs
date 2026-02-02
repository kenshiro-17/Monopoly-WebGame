// Monopoly Game - Shared Constants
// This file contains all game constants used by the Unity client

namespace Monopoly.Shared
{
    public static class GameConstants
    {
        // Starting money for each player
        public const int StartingMoney = 1500;
        
        // Money received when passing GO
        public const int GoSalary = 200;
        
        // Jail position on board
        public const int JailPosition = 10;
        
        // Go to Jail position
        public const int GoToJailPosition = 30;
        
        // Bail amount to get out of jail
        public const int JailBail = 50;
        
        // Maximum turns in jail before forced to pay
        public const int MaxJailTurns = 3;
        
        // Maximum houses per property
        public const int MaxHouses = 4;
        
        // Maximum hotels per property
        public const int MaxHotels = 1;
        
        // Turn timer in seconds
        public const int TurnTimer = 60;
        
        // Reconnection grace period in seconds
        public const int ReconnectGracePeriod = 120;
        
        // Total board spaces
        public const int TotalBoardSpaces = 40;
        
        // Maximum players
        public const int MaxPlayers = 8;
        
        // Minimum players to start
        public const int MinPlayers = 2;
    }
    
    public enum SpaceType
    {
        Go,
        Property,
        Railroad,
        Utility,
        Tax,
        Chance,
        CommunityChest,
        Jail,
        FreeParking,
        GoToJail
    }
    
    public enum ColorGroup
    {
        Brown,
        LightBlue,
        Pink,
        Orange,
        Red,
        Yellow,
        Green,
        DarkBlue,
        Railroad,
        Utility
    }
    
    public enum GamePhase
    {
        Waiting,
        Starting,
        Playing,
        Paused,
        Ended
    }
    
    public enum TurnPhase
    {
        PreRoll,
        Rolling,
        Moving,
        Landed,
        Action,
        PostRoll,
        EndTurn
    }
    
    public enum MessageType
    {
        // Connection
        Connect,
        Disconnect,
        Reconnect,
        Ping,
        Pong,
        Error,
        
        // Lobby
        LobbyUpdate,
        PlayerJoined,
        PlayerLeft,
        PlayerReady,
        ChatMessage,
        StartGame,
        
        // Game state
        GameState,
        TurnStart,
        TurnEnd,
        TimerUpdate,
        
        // Player actions
        RollDice,
        DiceResult,
        MoveToken,
        BuyProperty,
        AuctionStart,
        AuctionBid,
        AuctionEnd,
        PayRent,
        BuildHouse,
        SellHouse,
        MortgageProperty,
        UnmortgageProperty,
        
        // Trading
        TradeOffer,
        TradeCounter,
        TradeAccept,
        TradeReject,
        TradeCancel,
        
        // Cards
        DrawCard,
        CardResult,
        UseGetOutOfJail,
        
        // Jail
        JailOptions,
        PayBail,
        
        // Bankruptcy
        Bankruptcy,
        GameOver
    }
}
