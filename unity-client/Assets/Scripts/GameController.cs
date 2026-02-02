// Monopoly Game - Game Controller
// Main entry point that coordinates all game systems

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Monopoly.Shared;
using Monopoly.Network;
using Monopoly.Game;
using Monopoly.UI;
using Monopoly.Audio;
using Monopoly.Animation;

namespace Monopoly
{
    public class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }
        
        [Header("Server Configuration")]
        [SerializeField] private string serverUrl = "http://localhost:3000";
        [SerializeField] private string wsUrl = "ws://localhost:3000/ws";
        
        [Header("Debug")]
        [SerializeField] private bool debugMode = true;
        
        // Current session data
        private string currentLobbyId;
        private string currentPlayerId;
        private string currentSessionToken;
        private string currentInviteCode;
        private bool isHost;
        
        // State
        private bool isConnected;
        private bool isInGame;
        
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
            InitializeSystems();
            SubscribeToEvents();
            
            // Start at main menu
            UIManager.Instance?.ShowMainMenu();
            AudioManager.Instance?.PlayMainMenuMusic();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }
        
        #region Initialization
        
        private void InitializeSystems()
        {
            // Ensure all singleton systems are initialized
            if (debugMode)
            {
                Debug.Log("GameController: Initializing systems...");
            }
        }
        
        private void SubscribeToEvents()
        {
            // UI Events
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OnCreateGame += HandleCreateGame;
                UIManager.Instance.OnJoinGame += HandleJoinGame;
                UIManager.Instance.OnReadyToggle += HandleReadyToggle;
                UIManager.Instance.OnStartGame += HandleStartGame;
            }
            
            // Network Events
            if (WebSocketClient.Instance != null)
            {
                WebSocketClient.Instance.OnConnected += HandleWebSocketConnected;
                WebSocketClient.Instance.OnDisconnected += HandleWebSocketDisconnected;
                WebSocketClient.Instance.OnError += HandleNetworkError;
                WebSocketClient.Instance.OnGameStarted += HandleGameStarted;
                WebSocketClient.Instance.OnGameOver += HandleGameOver;
                WebSocketClient.Instance.OnChatMessage += HandleChatMessage;
            }
            
            // Game Events
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTurnChanged += HandleTurnChanged;
                GameManager.Instance.OnDiceRolled += HandleDiceRolled;
                GameManager.Instance.OnTokenMoved += HandleTokenMoved;
                GameManager.Instance.OnCardDrawn += HandleCardDrawn;
                GameManager.Instance.OnPlayerBankrupt += HandlePlayerBankrupt;
            }
        }
        
        private void UnsubscribeFromEvents()
        {
            // Clean up event subscriptions
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OnCreateGame -= HandleCreateGame;
                UIManager.Instance.OnJoinGame -= HandleJoinGame;
                UIManager.Instance.OnReadyToggle -= HandleReadyToggle;
                UIManager.Instance.OnStartGame -= HandleStartGame;
            }
        }
        
        #endregion
        
        #region Lobby Management
        
        private void HandleCreateGame(string playerName)
        {
            StartCoroutine(CreateGameCoroutine(playerName));
        }
        
        private IEnumerator CreateGameCoroutine(string playerName)
        {
            if (debugMode) Debug.Log($"Creating game as {playerName}...");
            
            // Create lobby via REST API
            var requestBody = $"{{\"hostName\":\"{playerName}\",\"maxPlayers\":8}}";
            
            using (var request = new UnityWebRequest($"{serverUrl}/api/lobby/create", "POST"))
            {
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(requestBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                
                yield return request.SendWebRequest();
                
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"Create game failed: {request.error}");
                    UIManager.Instance?.ShowNotification("Failed to create game");
                    yield break;
                }
                
                var response = JsonUtility.FromJson<CreateLobbyResponse>(request.downloadHandler.text);
                
                if (response.success)
                {
                    currentLobbyId = response.lobbyId;
                    currentInviteCode = response.inviteCode;
                    isHost = true;
                    
                    // Join the created lobby
                    yield return JoinLobbyCoroutine(response.inviteCode, playerName);
                }
                else
                {
                    UIManager.Instance?.ShowNotification("Failed to create game");
                }
            }
        }
        
        private void HandleJoinGame(string playerName, string inviteCode)
        {
            StartCoroutine(JoinLobbyCoroutine(inviteCode, playerName));
        }
        
        private IEnumerator JoinLobbyCoroutine(string inviteCode, string playerName)
        {
            if (debugMode) Debug.Log($"Joining lobby {inviteCode} as {playerName}...");
            
            var requestBody = $"{{\"inviteCode\":\"{inviteCode}\",\"playerName\":\"{playerName}\"}}";
            
            using (var request = new UnityWebRequest($"{serverUrl}/api/lobby/join", "POST"))
            {
                byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(requestBody);
                request.uploadHandler = new UploadHandlerRaw(bodyRaw);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                
                yield return request.SendWebRequest();
                
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"Join lobby failed: {request.error}");
                    UIManager.Instance?.ShowNotification("Failed to join game");
                    yield break;
                }
                
                var response = JsonUtility.FromJson<JoinLobbyResponse>(request.downloadHandler.text);
                
                if (response.success)
                {
                    currentLobbyId = response.lobbyId;
                    currentPlayerId = response.playerId;
                    currentSessionToken = response.sessionToken;
                    currentInviteCode = inviteCode;
                    
                    GameManager.Instance?.SetLocalPlayerId(currentPlayerId);
                    
                    // Connect WebSocket
                    ConnectWebSocket();
                }
                else
                {
                    UIManager.Instance?.ShowNotification("Failed to join game");
                }
            }
        }
        
        private void ConnectWebSocket()
        {
            if (debugMode) Debug.Log("Connecting WebSocket...");
            
            var client = WebSocketClient.Instance;
            if (client != null)
            {
                client.Connect(wsUrl);
            }
        }
        
        #endregion
        
        #region Network Event Handlers
        
        private void HandleWebSocketConnected()
        {
            if (debugMode) Debug.Log("WebSocket connected!");
            
            isConnected = true;
            
            // Send connect message
            WebSocketClient.Instance?.SendConnect(currentSessionToken, currentLobbyId, currentPlayerId);
            
            // Show lobby
            UIManager.Instance?.ShowLobby(currentInviteCode);
            AudioManager.Instance?.PlayLobbyMusic();
        }
        
        private void HandleWebSocketDisconnected()
        {
            if (debugMode) Debug.Log("WebSocket disconnected!");
            
            isConnected = false;
            UIManager.Instance?.ShowNotification("Connection lost. Reconnecting...");
        }
        
        private void HandleNetworkError(string error)
        {
            Debug.LogError($"Network error: {error}");
            UIManager.Instance?.ShowNotification($"Error: {error}");
            AudioManager.Instance?.PlayError();
        }
        
        #endregion
        
        #region Lobby Event Handlers
        
        private void HandleReadyToggle()
        {
            WebSocketClient.Instance?.SendPlayerReady(true);
        }
        
        private void HandleStartGame()
        {
            if (!isHost)
            {
                UIManager.Instance?.ShowNotification("Only the host can start the game");
                return;
            }
            
            WebSocketClient.Instance?.SendStartGame();
        }
        
        #endregion
        
        #region Game Event Handlers
        
        private void HandleGameStarted(GameStateData gameState)
        {
            if (debugMode) Debug.Log("Game started!");
            
            isInGame = true;
            
            UIManager.Instance?.ShowGame();
            AudioManager.Instance?.PlayGameMusic();
            
            // Initialize board with players
            foreach (var player in gameState.players)
            {
                BoardController.Instance?.CreateToken(player.id, player.tokenId, player.position);
            }
        }
        
        private void HandleTurnChanged(string playerId)
        {
            var player = GameManager.Instance?.GetPlayer(playerId);
            bool isMyTurn = playerId == currentPlayerId;
            
            UIManager.Instance?.UpdateTurnDisplay(player?.Name ?? "Unknown", isMyTurn);
            
            if (isMyTurn)
            {
                AudioManager.Instance?.PlayTurnStart();
                UIManager.Instance?.ShowNotification("Your turn!");
            }
        }
        
        private void HandleDiceRolled(DiceResult result)
        {
            AudioManager.Instance?.PlayDiceRoll();
            
            if (result.isDoubles)
            {
                AudioManager.Instance?.PlayDoubles();
                UIManager.Instance?.ShowNotification("Doubles!");
            }
        }
        
        private void HandleTokenMoved(int from, int to)
        {
            // Check if passed GO
            if (from > to && to != 10 && to != 30) // Not going to jail
            {
                AudioManager.Instance?.PlayPassGo();
                AnimationManager.Instance?.PlayMoneyEffect(BoardController.Instance?.GetSpacePosition(0) ?? Vector3.zero);
            }
        }
        
        private void HandleCardDrawn(CardData card)
        {
            AudioManager.Instance?.PlayDrawCard();
            
            bool isChance = true; // Determine from context
            UIManager.Instance?.ShowCard(card, isChance);
        }
        
        private void HandlePlayerBankrupt(string playerId)
        {
            var player = GameManager.Instance?.GetPlayer(playerId);
            
            AudioManager.Instance?.PlayBankruptcy();
            UIManager.Instance?.ShowNotification($"{player?.Name ?? "A player"} is bankrupt!");
            
            // Play bankruptcy animation
            // AnimationManager.Instance?.AnimateBankruptcy(playerToken.transform);
        }
        
        private void HandleGameOver(string winnerId)
        {
            if (debugMode) Debug.Log($"Game over! Winner: {winnerId}");
            
            isInGame = false;
            
            var winner = GameManager.Instance?.GetPlayer(winnerId);
            
            if (winnerId == currentPlayerId)
            {
                AudioManager.Instance?.PlayVictoryMusic();
                AnimationManager.Instance?.PlayCelebration(Vector3.zero);
            }
            
            UIManager.Instance?.ShowGameOver(winnerId, GameManager.Instance?.Players);
        }
        
        private void HandleChatMessage(ChatMessageData message)
        {
            var player = GameManager.Instance?.GetPlayer(message.playerId);
            UIManager.Instance?.AddChatMessage(player?.Name ?? "Unknown", message.message);
            AudioManager.Instance?.PlayChat();
        }
        
        #endregion
        
        #region Utility
        
        public void Disconnect()
        {
            WebSocketClient.Instance?.Disconnect();
            isConnected = false;
            isInGame = false;
            
            currentLobbyId = null;
            currentPlayerId = null;
            currentSessionToken = null;
            currentInviteCode = null;
            isHost = false;
        }
        
        public void QuitGame()
        {
            Disconnect();
            
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
        
        #endregion
        
        #region Properties
        
        public bool IsConnected => isConnected;
        public bool IsInGame => isInGame;
        public bool IsHost => isHost;
        public string InviteCode => currentInviteCode;
        public string PlayerId => currentPlayerId;
        
        #endregion
    }
    
    // Response classes for REST API
    [Serializable]
    public class CreateLobbyResponse
    {
        public bool success;
        public string lobbyId;
        public string inviteCode;
        public string inviteLink;
    }
    
    [Serializable]
    public class JoinLobbyResponse
    {
        public bool success;
        public string lobbyId;
        public string playerId;
        public string sessionToken;
    }
}
