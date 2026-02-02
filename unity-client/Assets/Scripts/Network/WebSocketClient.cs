// Monopoly Game - WebSocket Client
// Handles WebSocket connection to game server

using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Monopoly.Shared;

namespace Monopoly.Network
{
    public class WebSocketClient : MonoBehaviour
    {
        public static WebSocketClient Instance { get; private set; }
        
        [Header("Connection Settings")]
        [SerializeField] private string serverUrl = "ws://localhost:3000/ws";
        [SerializeField] private float pingInterval = 25f;
        [SerializeField] private float reconnectDelay = 3f;
        [SerializeField] private int maxReconnectAttempts = 5;
        
        // Connection state
        private WebSocket websocket;
        private bool isConnected = false;
        private bool isConnecting = false;
        private int reconnectAttempts = 0;
        private Coroutine pingCoroutine;
        private Coroutine reconnectCoroutine;
        
        // Session data
        private string sessionToken;
        private string playerId;
        private string lobbyId;
        
        // Events
        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<string> OnError;
        public event Action<LobbyData> OnLobbyUpdate;
        public event Action<PlayerData> OnPlayerJoined;
        public event Action<string> OnPlayerLeft;
        public event Action<string, bool> OnPlayerReady;
        public event Action<ChatMessageData> OnChatMessage;
        public event Action<GameStateData> OnGameStarted;
        public event Action<GameStateData> OnGameStateUpdate;
        public event Action<string, int> OnTurnStart;
        public event Action<DiceResult> OnDiceResult;
        public event Action<string, int, int, bool> OnTokenMove;
        public event Action<AuctionData> OnAuctionStart;
        public event Action<AuctionData> OnAuctionUpdate;
        public event Action<AuctionData> OnAuctionEnd;
        public event Action<TradeData> OnTradeOffer;
        public event Action<TradeData> OnTradeUpdate;
        public event Action<CardData> OnCardDrawn;
        public event Action<string> OnGameOver;
        
        // Message queue for thread safety
        private Queue<string> messageQueue = new Queue<string>();
        private readonly object queueLock = new object();
        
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
        
        private void Update()
        {
            // Process message queue on main thread
            ProcessMessageQueue();
        }
        
        private void OnDestroy()
        {
            Disconnect();
        }
        
        #region Connection Methods
        
        public void Connect(string serverAddress = null)
        {
            if (isConnected || isConnecting) return;
            
            if (!string.IsNullOrEmpty(serverAddress))
            {
                serverUrl = serverAddress;
            }
            
            StartCoroutine(ConnectCoroutine());
        }
        
        private IEnumerator ConnectCoroutine()
        {
            isConnecting = true;
            
            Debug.Log($"Connecting to {serverUrl}...");
            
            websocket = new WebSocket(new Uri(serverUrl));
            
            yield return StartCoroutine(websocket.Connect());
            
            if (websocket.error != null)
            {
                Debug.LogError($"WebSocket connection error: {websocket.error}");
                OnError?.Invoke(websocket.error);
                isConnecting = false;
                
                // Attempt reconnect
                if (reconnectAttempts < maxReconnectAttempts)
                {
                    reconnectAttempts++;
                    reconnectCoroutine = StartCoroutine(ReconnectCoroutine());
                }
                
                yield break;
            }
            
            isConnected = true;
            isConnecting = false;
            reconnectAttempts = 0;
            
            Debug.Log("WebSocket connected!");
            OnConnected?.Invoke();
            
            // Start ping coroutine
            pingCoroutine = StartCoroutine(PingCoroutine());
            
            // Start receive loop
            StartCoroutine(ReceiveLoop());
        }
        
        private IEnumerator ReconnectCoroutine()
        {
            Debug.Log($"Reconnecting in {reconnectDelay} seconds... (attempt {reconnectAttempts}/{maxReconnectAttempts})");
            yield return new WaitForSeconds(reconnectDelay);
            
            if (!isConnected && !isConnecting)
            {
                Connect();
            }
        }
        
        public void Disconnect()
        {
            if (pingCoroutine != null)
            {
                StopCoroutine(pingCoroutine);
                pingCoroutine = null;
            }
            
            if (reconnectCoroutine != null)
            {
                StopCoroutine(reconnectCoroutine);
                reconnectCoroutine = null;
            }
            
            if (websocket != null)
            {
                websocket.Close();
                websocket = null;
            }
            
            isConnected = false;
            isConnecting = false;
            
            OnDisconnected?.Invoke();
        }
        
        private IEnumerator PingCoroutine()
        {
            while (isConnected)
            {
                yield return new WaitForSeconds(pingInterval);
                SendMessage(new NetworkMessage { type = "PING" });
            }
        }
        
        private IEnumerator ReceiveLoop()
        {
            while (isConnected && websocket != null)
            {
                string message = websocket.RecvString();
                
                if (message != null)
                {
                    lock (queueLock)
                    {
                        messageQueue.Enqueue(message);
                    }
                }
                
                if (websocket.error != null)
                {
                    Debug.LogError($"WebSocket error: {websocket.error}");
                    OnError?.Invoke(websocket.error);
                    HandleDisconnect();
                    yield break;
                }
                
                yield return null;
            }
        }
        
        private void HandleDisconnect()
        {
            isConnected = false;
            OnDisconnected?.Invoke();
            
            // Attempt reconnect if we have session data
            if (!string.IsNullOrEmpty(sessionToken) && reconnectAttempts < maxReconnectAttempts)
            {
                reconnectAttempts++;
                reconnectCoroutine = StartCoroutine(ReconnectCoroutine());
            }
        }
        
        #endregion
        
        #region Message Processing
        
        private void ProcessMessageQueue()
        {
            while (true)
            {
                string message;
                lock (queueLock)
                {
                    if (messageQueue.Count == 0) break;
                    message = messageQueue.Dequeue();
                }
                
                ProcessMessage(message);
            }
        }
        
        private void ProcessMessage(string json)
        {
            try
            {
                var baseMessage = JsonUtility.FromJson<NetworkMessage>(json);
                
                switch (baseMessage.type)
                {
                    case "CONNECT":
                        HandleConnectResponse(json);
                        break;
                    case "RECONNECT":
                        HandleReconnectResponse(json);
                        break;
                    case "PONG":
                        // Heartbeat received
                        break;
                    case "ERROR":
                        HandleError(json);
                        break;
                    case "LOBBY_UPDATE":
                        HandleLobbyUpdate(json);
                        break;
                    case "PLAYER_JOINED":
                        HandlePlayerJoined(json);
                        break;
                    case "PLAYER_LEFT":
                        HandlePlayerLeft(json);
                        break;
                    case "PLAYER_READY":
                        HandlePlayerReady(json);
                        break;
                    case "CHAT_MESSAGE":
                        HandleChatMessage(json);
                        break;
                    case "START_GAME":
                        HandleGameStart(json);
                        break;
                    case "GAME_STATE":
                        HandleGameState(json);
                        break;
                    case "TURN_START":
                        HandleTurnStart(json);
                        break;
                    case "DICE_RESULT":
                        HandleDiceResult(json);
                        break;
                    case "MOVE_TOKEN":
                        HandleMoveToken(json);
                        break;
                    case "AUCTION_START":
                        HandleAuctionStart(json);
                        break;
                    case "AUCTION_BID":
                    case "AUCTION_END":
                        HandleAuctionUpdate(json);
                        break;
                    case "TRADE_OFFER":
                    case "TRADE_ACCEPT":
                    case "TRADE_REJECT":
                        HandleTradeUpdate(json);
                        break;
                    case "DRAW_CARD":
                    case "CARD_RESULT":
                        HandleCardDrawn(json);
                        break;
                    case "GAME_OVER":
                        HandleGameOver(json);
                        break;
                    default:
                        Debug.LogWarning($"Unknown message type: {baseMessage.type}");
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Error processing message: {e.Message}\n{json}");
            }
        }
        
        #endregion
        
        #region Message Handlers
        
        private void HandleConnectResponse(string json)
        {
            // Parse connect response and store session data
            Debug.Log("Connection confirmed by server");
        }
        
        private void HandleReconnectResponse(string json)
        {
            Debug.Log("Reconnection confirmed by server");
        }
        
        private void HandleError(string json)
        {
            var error = JsonUtility.FromJson<ErrorMessage>(json);
            Debug.LogError($"Server error: {error.error}");
            OnError?.Invoke(error.error);
        }
        
        private void HandleLobbyUpdate(string json)
        {
            // Parse and invoke event
            Debug.Log("Lobby updated");
        }
        
        private void HandlePlayerJoined(string json)
        {
            Debug.Log("Player joined");
        }
        
        private void HandlePlayerLeft(string json)
        {
            Debug.Log("Player left");
        }
        
        private void HandlePlayerReady(string json)
        {
            Debug.Log("Player ready status changed");
        }
        
        private void HandleChatMessage(string json)
        {
            var message = JsonUtility.FromJson<ChatMessageData>(json);
            OnChatMessage?.Invoke(message);
        }
        
        private void HandleGameStart(string json)
        {
            Debug.Log("Game started!");
        }
        
        private void HandleGameState(string json)
        {
            Debug.Log("Game state updated");
        }
        
        private void HandleTurnStart(string json)
        {
            Debug.Log("Turn started");
        }
        
        private void HandleDiceResult(string json)
        {
            Debug.Log("Dice rolled");
        }
        
        private void HandleMoveToken(string json)
        {
            Debug.Log("Token moved");
        }
        
        private void HandleAuctionStart(string json)
        {
            Debug.Log("Auction started");
        }
        
        private void HandleAuctionUpdate(string json)
        {
            Debug.Log("Auction updated");
        }
        
        private void HandleTradeUpdate(string json)
        {
            Debug.Log("Trade updated");
        }
        
        private void HandleCardDrawn(string json)
        {
            Debug.Log("Card drawn");
        }
        
        private void HandleGameOver(string json)
        {
            Debug.Log("Game over!");
        }
        
        #endregion
        
        #region Send Methods
        
        public void SendMessage(NetworkMessage message)
        {
            if (!isConnected || websocket == null) return;
            
            string json = JsonUtility.ToJson(message);
            websocket.SendString(json);
        }
        
        public void SendConnect(string token, string lobby, string player)
        {
            sessionToken = token;
            lobbyId = lobby;
            playerId = player;
            
            SendMessage(new NetworkMessage
            {
                type = "CONNECT",
                data = new ConnectData
                {
                    sessionToken = token,
                    lobbyId = lobby,
                    playerId = player
                }
            });
        }
        
        public void SendReconnect()
        {
            if (string.IsNullOrEmpty(sessionToken)) return;
            
            SendMessage(new NetworkMessage
            {
                type = "RECONNECT",
                data = new ReconnectData { sessionToken = sessionToken }
            });
        }
        
        public void SendPlayerReady(bool ready)
        {
            SendMessage(new NetworkMessage
            {
                type = "PLAYER_READY",
                data = new { ready = ready }
            });
        }
        
        public void SendStartGame()
        {
            SendMessage(new NetworkMessage { type = "START_GAME" });
        }
        
        public void SendChatMessage(string message)
        {
            SendMessage(new NetworkMessage
            {
                type = "CHAT_MESSAGE",
                data = new { message = message }
            });
        }
        
        public void SendRollDice()
        {
            SendMessage(new NetworkMessage { type = "ROLL_DICE" });
        }
        
        public void SendBuyProperty(int propertyId)
        {
            SendMessage(new NetworkMessage
            {
                type = "BUY_PROPERTY",
                data = new { propertyId = propertyId }
            });
        }
        
        public void SendDeclineProperty(int propertyId)
        {
            SendMessage(new NetworkMessage
            {
                type = "DECLINE_PROPERTY",
                data = new { propertyId = propertyId }
            });
        }
        
        public void SendAuctionBid(int amount)
        {
            SendMessage(new NetworkMessage
            {
                type = "AUCTION_BID",
                data = new { amount = amount }
            });
        }
        
        public void SendAuctionPass()
        {
            SendMessage(new NetworkMessage { type = "AUCTION_PASS" });
        }
        
        public void SendBuildHouse(int propertyId)
        {
            SendMessage(new NetworkMessage
            {
                type = "BUILD_HOUSE",
                data = new { propertyId = propertyId }
            });
        }
        
        public void SendSellHouse(int propertyId)
        {
            SendMessage(new NetworkMessage
            {
                type = "SELL_HOUSE",
                data = new { propertyId = propertyId }
            });
        }
        
        public void SendMortgageProperty(int propertyId)
        {
            SendMessage(new NetworkMessage
            {
                type = "MORTGAGE_PROPERTY",
                data = new { propertyId = propertyId }
            });
        }
        
        public void SendUnmortgageProperty(int propertyId)
        {
            SendMessage(new NetworkMessage
            {
                type = "UNMORTGAGE_PROPERTY",
                data = new { propertyId = propertyId }
            });
        }
        
        public void SendPayBail()
        {
            SendMessage(new NetworkMessage { type = "PAY_BAIL" });
        }
        
        public void SendUseJailFreeCard()
        {
            SendMessage(new NetworkMessage { type = "USE_GET_OUT_OF_JAIL" });
        }
        
        public void SendTradeOffer(string toPlayerId, TradeOffer offering, TradeOffer requesting)
        {
            SendMessage(new NetworkMessage
            {
                type = "TRADE_OFFER",
                data = new
                {
                    offer = new
                    {
                        toPlayerId = toPlayerId,
                        offering = offering,
                        requesting = requesting
                    }
                }
            });
        }
        
        public void SendTradeAccept(string tradeId)
        {
            SendMessage(new NetworkMessage
            {
                type = "TRADE_ACCEPT",
                data = new { tradeId = tradeId }
            });
        }
        
        public void SendTradeReject(string tradeId)
        {
            SendMessage(new NetworkMessage
            {
                type = "TRADE_REJECT",
                data = new { tradeId = tradeId }
            });
        }
        
        public void SendEndTurn()
        {
            SendMessage(new NetworkMessage { type = "END_TURN" });
        }
        
        public void SendDeclareBankruptcy(string creditorId = null)
        {
            SendMessage(new NetworkMessage
            {
                type = "DECLARE_BANKRUPTCY",
                data = new { creditorId = creditorId }
            });
        }
        
        #endregion
        
        #region Properties
        
        public bool IsConnected => isConnected;
        public string SessionToken => sessionToken;
        public string PlayerId => playerId;
        public string LobbyId => lobbyId;
        
        #endregion
    }
    
    // Simple WebSocket wrapper for WebGL compatibility
    // In production, use a proper WebSocket library like NativeWebSocket
    public class WebSocket
    {
        private Uri url;
        public string error;
        private Queue<string> messages = new Queue<string>();
        private bool isConnected = false;
        
        public WebSocket(Uri url)
        {
            this.url = url;
        }
        
        public IEnumerator Connect()
        {
            // In WebGL, use browser's WebSocket via JavaScript interop
            // This is a placeholder - implement using jslib in Unity WebGL
            Debug.Log($"WebSocket connecting to {url}");
            
            #if UNITY_WEBGL && !UNITY_EDITOR
            // WebGL implementation would go here
            yield return new WaitForSeconds(0.5f);
            isConnected = true;
            #else
            // For editor/standalone, use a proper WebSocket library
            yield return new WaitForSeconds(0.1f);
            isConnected = true;
            #endif
        }
        
        public void SendString(string message)
        {
            if (!isConnected) return;
            Debug.Log($"WebSocket Send: {message}");
            // Actual send implementation
        }
        
        public string RecvString()
        {
            if (messages.Count > 0)
            {
                return messages.Dequeue();
            }
            return null;
        }
        
        public void Close()
        {
            isConnected = false;
        }
    }
}
