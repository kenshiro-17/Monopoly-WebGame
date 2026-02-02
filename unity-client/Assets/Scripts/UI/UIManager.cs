// Monopoly Game - UI Manager
// Manages all game UI elements and screens

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Monopoly.Shared;
using Monopoly.Network;

namespace Monopoly.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        
        [Header("Screen Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private GameObject gamePanel;
        [SerializeField] private GameObject gameOverPanel;
        
        [Header("Main Menu")]
        [SerializeField] private TMP_InputField playerNameInput;
        [SerializeField] private Button createGameButton;
        [SerializeField] private Button joinGameButton;
        [SerializeField] private TMP_InputField inviteCodeInput;
        
        [Header("Lobby")]
        [SerializeField] private TextMeshProUGUI inviteCodeText;
        [SerializeField] private Button copyInviteButton;
        [SerializeField] private Transform playerListContainer;
        [SerializeField] private GameObject playerListItemPrefab;
        [SerializeField] private Button readyButton;
        [SerializeField] private Button startGameButton;
        [SerializeField] private TextMeshProUGUI lobbyStatusText;
        
        [Header("Game HUD")]
        [SerializeField] private Transform playerPanelsContainer;
        [SerializeField] private GameObject playerPanelPrefab;
        [SerializeField] private TextMeshProUGUI currentTurnText;
        [SerializeField] private TextMeshProUGUI turnTimerText;
        [SerializeField] private Button rollDiceButton;
        [SerializeField] private Button endTurnButton;
        
        [Header("Property Card")]
        [SerializeField] private GameObject propertyCardPanel;
        [SerializeField] private Image propertyColorBar;
        [SerializeField] private TextMeshProUGUI propertyNameText;
        [SerializeField] private TextMeshProUGUI propertyPriceText;
        [SerializeField] private TextMeshProUGUI propertyRentText;
        [SerializeField] private Button buyPropertyButton;
        [SerializeField] private Button auctionPropertyButton;
        
        [Header("Auction Panel")]
        [SerializeField] private GameObject auctionPanel;
        [SerializeField] private TextMeshProUGUI auctionPropertyText;
        [SerializeField] private TextMeshProUGUI currentBidText;
        [SerializeField] private TextMeshProUGUI highestBidderText;
        [SerializeField] private TMP_InputField bidAmountInput;
        [SerializeField] private Button placeBidButton;
        [SerializeField] private Button passAuctionButton;
        
        [Header("Trade Panel")]
        [SerializeField] private GameObject tradePanel;
        [SerializeField] private Transform tradeOfferingContainer;
        [SerializeField] private Transform tradeRequestingContainer;
        [SerializeField] private Button acceptTradeButton;
        [SerializeField] private Button rejectTradeButton;
        [SerializeField] private Button proposeTradeButton;
        
        [Header("Card Display")]
        [SerializeField] private GameObject cardPanel;
        [SerializeField] private Image cardBackground;
        [SerializeField] private TextMeshProUGUI cardTitleText;
        [SerializeField] private TextMeshProUGUI cardDescriptionText;
        [SerializeField] private Button cardOkButton;
        
        [Header("Jail Panel")]
        [SerializeField] private GameObject jailPanel;
        [SerializeField] private Button payBailButton;
        [SerializeField] private Button useJailCardButton;
        [SerializeField] private Button rollForDoublesButton;
        
        [Header("Build Panel")]
        [SerializeField] private GameObject buildPanel;
        [SerializeField] private Transform buildablePropertiesContainer;
        [SerializeField] private GameObject buildPropertyItemPrefab;
        
        [Header("Chat")]
        [SerializeField] private GameObject chatPanel;
        [SerializeField] private Transform chatMessagesContainer;
        [SerializeField] private GameObject chatMessagePrefab;
        [SerializeField] private TMP_InputField chatInput;
        [SerializeField] private Button sendChatButton;
        [SerializeField] private ScrollRect chatScrollRect;
        
        [Header("Notifications")]
        [SerializeField] private GameObject notificationPanel;
        [SerializeField] private TextMeshProUGUI notificationText;
        [SerializeField] private float notificationDuration = 3f;
        
        [Header("Game Over")]
        [SerializeField] private TextMeshProUGUI winnerText;
        [SerializeField] private Transform finalStandingsContainer;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;
        
        // State
        private Dictionary<string, GameObject> playerPanels = new Dictionary<string, GameObject>();
        private Coroutine notificationCoroutine;
        private string currentInviteCode;
        
        // Events
        public event Action<string> OnCreateGame;
        public event Action<string, string> OnJoinGame;
        public event Action OnReadyToggle;
        public event Action OnStartGame;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            SetupButtonListeners();
            ShowMainMenu();
        }
        
        private void SetupButtonListeners()
        {
            // Main Menu
            createGameButton?.onClick.AddListener(HandleCreateGame);
            joinGameButton?.onClick.AddListener(HandleJoinGame);
            
            // Lobby
            copyInviteButton?.onClick.AddListener(CopyInviteCode);
            readyButton?.onClick.AddListener(() => OnReadyToggle?.Invoke());
            startGameButton?.onClick.AddListener(() => OnStartGame?.Invoke());
            
            // Game
            rollDiceButton?.onClick.AddListener(HandleRollDice);
            endTurnButton?.onClick.AddListener(HandleEndTurn);
            
            // Property
            buyPropertyButton?.onClick.AddListener(HandleBuyProperty);
            auctionPropertyButton?.onClick.AddListener(HandleAuctionProperty);
            
            // Auction
            placeBidButton?.onClick.AddListener(HandlePlaceBid);
            passAuctionButton?.onClick.AddListener(HandlePassAuction);
            
            // Trade
            acceptTradeButton?.onClick.AddListener(HandleAcceptTrade);
            rejectTradeButton?.onClick.AddListener(HandleRejectTrade);
            
            // Card
            cardOkButton?.onClick.AddListener(HideCardPanel);
            
            // Jail
            payBailButton?.onClick.AddListener(HandlePayBail);
            useJailCardButton?.onClick.AddListener(HandleUseJailCard);
            rollForDoublesButton?.onClick.AddListener(HandleRollDice);
            
            // Chat
            sendChatButton?.onClick.AddListener(HandleSendChat);
            chatInput?.onSubmit.AddListener((_) => HandleSendChat());
            
            // Game Over
            playAgainButton?.onClick.AddListener(HandlePlayAgain);
            mainMenuButton?.onClick.AddListener(ShowMainMenu);
        }
        
        #region Screen Management
        
        public void ShowMainMenu()
        {
            HideAllPanels();
            mainMenuPanel?.SetActive(true);
        }
        
        public void ShowLobby(string inviteCode)
        {
            HideAllPanels();
            lobbyPanel?.SetActive(true);
            currentInviteCode = inviteCode;
            
            if (inviteCodeText != null)
            {
                inviteCodeText.text = inviteCode;
            }
        }
        
        public void ShowGame()
        {
            HideAllPanels();
            gamePanel?.SetActive(true);
        }
        
        public void ShowGameOver(string winnerId, List<Game.PlayerState> finalStandings)
        {
            HideAllPanels();
            gameOverPanel?.SetActive(true);
            
            var winner = finalStandings.Find(p => p.Id == winnerId);
            if (winnerText != null && winner != null)
            {
                winnerText.text = $"{winner.Name} Wins!";
            }
            
            // Display final standings
            // TODO: Populate finalStandingsContainer
        }
        
        private void HideAllPanels()
        {
            mainMenuPanel?.SetActive(false);
            lobbyPanel?.SetActive(false);
            gamePanel?.SetActive(false);
            gameOverPanel?.SetActive(false);
            propertyCardPanel?.SetActive(false);
            auctionPanel?.SetActive(false);
            tradePanel?.SetActive(false);
            cardPanel?.SetActive(false);
            jailPanel?.SetActive(false);
            buildPanel?.SetActive(false);
        }
        
        #endregion
        
        #region Lobby UI
        
        public void UpdateLobbyPlayerList(List<PlayerData> players)
        {
            // Clear existing items
            foreach (Transform child in playerListContainer)
            {
                Destroy(child.gameObject);
            }
            
            // Create new items
            foreach (var player in players)
            {
                if (playerListItemPrefab != null)
                {
                    var item = Instantiate(playerListItemPrefab, playerListContainer);
                    var nameText = item.GetComponentInChildren<TextMeshProUGUI>();
                    if (nameText != null)
                    {
                        string status = player.isReady ? "Ready" : "Not Ready";
                        string host = player.isHost ? " (Host)" : "";
                        nameText.text = $"{player.name}{host} - {status}";
                    }
                    
                    // Set token color indicator
                    var colorIndicator = item.transform.Find("ColorIndicator")?.GetComponent<Image>();
                    if (colorIndicator != null && player.tokenId < BoardData.PlayerTokens.Length)
                    {
                        colorIndicator.color = BoardData.PlayerTokens[player.tokenId].Color;
                    }
                }
            }
            
            // Update start button visibility
            if (startGameButton != null)
            {
                bool canStart = players.Count >= 2 && players.TrueForAll(p => p.isReady || p.isHost);
                startGameButton.interactable = canStart;
            }
        }
        
        private void CopyInviteCode()
        {
            if (!string.IsNullOrEmpty(currentInviteCode))
            {
                GUIUtility.systemCopyBuffer = currentInviteCode;
                ShowNotification("Invite code copied!");
            }
        }
        
        #endregion
        
        #region Game HUD
        
        public void UpdatePlayerPanels(List<Game.PlayerState> players, string currentPlayerId)
        {
            // Clear existing panels
            foreach (var panel in playerPanels.Values)
            {
                Destroy(panel);
            }
            playerPanels.Clear();
            
            // Create panels for each player
            foreach (var player in players)
            {
                if (playerPanelPrefab != null)
                {
                    var panel = Instantiate(playerPanelPrefab, playerPanelsContainer);
                    UpdatePlayerPanel(panel, player, player.Id == currentPlayerId);
                    playerPanels[player.Id] = panel;
                }
            }
        }
        
        public void UpdatePlayerPanel(GameObject panel, Game.PlayerState player, bool isCurrentTurn)
        {
            var nameText = panel.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var moneyText = panel.transform.Find("MoneyText")?.GetComponent<TextMeshProUGUI>();
            var tokenImage = panel.transform.Find("TokenImage")?.GetComponent<Image>();
            var turnIndicator = panel.transform.Find("TurnIndicator")?.gameObject;
            var disconnectedOverlay = panel.transform.Find("DisconnectedOverlay")?.gameObject;
            
            if (nameText != null) nameText.text = player.Name;
            if (moneyText != null) moneyText.text = $"${player.Money}";
            if (tokenImage != null) tokenImage.color = player.GetTokenColor();
            if (turnIndicator != null) turnIndicator.SetActive(isCurrentTurn);
            if (disconnectedOverlay != null) disconnectedOverlay.SetActive(!player.Connected);
            
            // Show bankrupt state
            if (player.IsBankrupt)
            {
                panel.GetComponent<CanvasGroup>()?.SetAlpha(0.5f);
            }
        }
        
        public void UpdateTurnDisplay(string playerName, bool isMyTurn)
        {
            if (currentTurnText != null)
            {
                currentTurnText.text = isMyTurn ? "Your Turn!" : $"{playerName}'s Turn";
            }
            
            if (rollDiceButton != null) rollDiceButton.interactable = isMyTurn;
            if (endTurnButton != null) endTurnButton.interactable = isMyTurn;
        }
        
        public void UpdateTurnTimer(int secondsRemaining)
        {
            if (turnTimerText != null)
            {
                turnTimerText.text = $"{secondsRemaining}s";
                turnTimerText.color = secondsRemaining <= 10 ? Color.red : Color.white;
            }
        }
        
        #endregion
        
        #region Property Card
        
        public void ShowPropertyCard(Game.PropertyState property, bool canBuy)
        {
            propertyCardPanel?.SetActive(true);
            
            if (propertyColorBar != null)
            {
                propertyColorBar.color = property.GetGroupColor();
            }
            
            if (propertyNameText != null) propertyNameText.text = property.Name;
            if (propertyPriceText != null) propertyPriceText.text = $"${property.Price}";
            if (propertyRentText != null && property.Rent != null)
            {
                propertyRentText.text = $"Rent: ${property.Rent[0]}";
            }
            
            if (buyPropertyButton != null) buyPropertyButton.interactable = canBuy;
        }
        
        public void HidePropertyCard()
        {
            propertyCardPanel?.SetActive(false);
        }
        
        #endregion
        
        #region Auction UI
        
        public void ShowAuctionPanel(Game.AuctionState auction, Game.PropertyState property)
        {
            auctionPanel?.SetActive(true);
            
            if (auctionPropertyText != null) auctionPropertyText.text = property.Name;
            UpdateAuctionDisplay(auction);
        }
        
        public void UpdateAuctionDisplay(Game.AuctionState auction)
        {
            if (currentBidText != null)
            {
                currentBidText.text = $"Current Bid: ${auction.CurrentBid}";
            }
            
            if (highestBidderText != null)
            {
                var bidder = Game.GameManager.Instance?.GetPlayer(auction.CurrentBidderId);
                highestBidderText.text = bidder != null ? $"By: {bidder.Name}" : "No bids yet";
            }
        }
        
        public void HideAuctionPanel()
        {
            auctionPanel?.SetActive(false);
        }
        
        #endregion
        
        #region Card Display
        
        public void ShowCard(CardData card, bool isChance)
        {
            cardPanel?.SetActive(true);
            
            if (cardBackground != null)
            {
                cardBackground.color = isChance ? new Color(1f, 0.6f, 0.2f) : new Color(0.2f, 0.6f, 1f);
            }
            
            if (cardTitleText != null)
            {
                cardTitleText.text = isChance ? "CHANCE" : "COMMUNITY CHEST";
            }
            
            if (cardDescriptionText != null)
            {
                cardDescriptionText.text = card.text;
            }
        }
        
        public void HideCardPanel()
        {
            cardPanel?.SetActive(false);
        }
        
        #endregion
        
        #region Jail UI
        
        public void ShowJailOptions(bool canPayBail, bool hasJailCard)
        {
            jailPanel?.SetActive(true);
            
            if (payBailButton != null) payBailButton.interactable = canPayBail;
            if (useJailCardButton != null)
            {
                useJailCardButton.interactable = hasJailCard;
                useJailCardButton.gameObject.SetActive(hasJailCard);
            }
        }
        
        public void HideJailPanel()
        {
            jailPanel?.SetActive(false);
        }
        
        #endregion
        
        #region Chat
        
        public void AddChatMessage(string playerName, string message, bool isSystem = false)
        {
            if (chatMessagePrefab == null || chatMessagesContainer == null) return;
            
            var msgObj = Instantiate(chatMessagePrefab, chatMessagesContainer);
            var text = msgObj.GetComponentInChildren<TextMeshProUGUI>();
            
            if (text != null)
            {
                if (isSystem)
                {
                    text.text = $"<color=#888888>{message}</color>";
                }
                else
                {
                    text.text = $"<b>{playerName}:</b> {message}";
                }
            }
            
            // Auto-scroll to bottom
            if (chatScrollRect != null)
            {
                StartCoroutine(ScrollToBottom());
            }
        }
        
        private IEnumerator ScrollToBottom()
        {
            yield return new WaitForEndOfFrame();
            chatScrollRect.verticalNormalizedPosition = 0f;
        }
        
        #endregion
        
        #region Notifications
        
        public void ShowNotification(string message)
        {
            if (notificationCoroutine != null)
            {
                StopCoroutine(notificationCoroutine);
            }
            
            notificationCoroutine = StartCoroutine(ShowNotificationCoroutine(message));
        }
        
        private IEnumerator ShowNotificationCoroutine(string message)
        {
            notificationPanel?.SetActive(true);
            if (notificationText != null) notificationText.text = message;
            
            yield return new WaitForSeconds(notificationDuration);
            
            notificationPanel?.SetActive(false);
        }
        
        #endregion
        
        #region Button Handlers
        
        private void HandleCreateGame()
        {
            string playerName = playerNameInput?.text ?? "Player";
            if (string.IsNullOrWhiteSpace(playerName))
            {
                ShowNotification("Please enter your name");
                return;
            }
            
            OnCreateGame?.Invoke(playerName);
        }
        
        private void HandleJoinGame()
        {
            string playerName = playerNameInput?.text ?? "Player";
            string inviteCode = inviteCodeInput?.text ?? "";
            
            if (string.IsNullOrWhiteSpace(playerName))
            {
                ShowNotification("Please enter your name");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(inviteCode))
            {
                ShowNotification("Please enter an invite code");
                return;
            }
            
            OnJoinGame?.Invoke(playerName, inviteCode.ToUpper());
        }
        
        private void HandleRollDice()
        {
            Game.GameManager.Instance?.RollDice();
        }
        
        private void HandleEndTurn()
        {
            Game.GameManager.Instance?.EndTurn();
        }
        
        private void HandleBuyProperty()
        {
            // Get current space property ID
            var player = Game.GameManager.Instance?.GetLocalPlayer();
            if (player != null)
            {
                Game.GameManager.Instance?.BuyProperty(player.Position);
            }
            HidePropertyCard();
        }
        
        private void HandleAuctionProperty()
        {
            var player = Game.GameManager.Instance?.GetLocalPlayer();
            if (player != null)
            {
                Game.GameManager.Instance?.DeclineProperty(player.Position);
            }
            HidePropertyCard();
        }
        
        private void HandlePlaceBid()
        {
            if (int.TryParse(bidAmountInput?.text, out int amount))
            {
                Game.GameManager.Instance?.PlaceBid(amount);
            }
        }
        
        private void HandlePassAuction()
        {
            Game.GameManager.Instance?.PassAuction();
        }
        
        private void HandleAcceptTrade()
        {
            // TODO: Get current trade ID
        }
        
        private void HandleRejectTrade()
        {
            // TODO: Get current trade ID
        }
        
        private void HandlePayBail()
        {
            Game.GameManager.Instance?.PayBail();
            HideJailPanel();
        }
        
        private void HandleUseJailCard()
        {
            Game.GameManager.Instance?.UseJailFreeCard();
            HideJailPanel();
        }
        
        private void HandleSendChat()
        {
            string message = chatInput?.text;
            if (!string.IsNullOrWhiteSpace(message))
            {
                WebSocketClient.Instance?.SendChatMessage(message);
                chatInput.text = "";
            }
        }
        
        private void HandlePlayAgain()
        {
            // Return to lobby
            ShowLobby(currentInviteCode);
        }
        
        #endregion
    }
    
    // Extension for CanvasGroup
    public static class CanvasGroupExtensions
    {
        public static void SetAlpha(this CanvasGroup group, float alpha)
        {
            if (group != null)
            {
                group.alpha = alpha;
            }
        }
    }
}
