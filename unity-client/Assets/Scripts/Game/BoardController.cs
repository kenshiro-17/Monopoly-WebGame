// Monopoly Game - Board Controller
// Manages the visual game board and token movement

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Monopoly.Shared;

namespace Monopoly.Game
{
    public class BoardController : MonoBehaviour
    {
        public static BoardController Instance { get; private set; }
        
        [Header("Board Configuration")]
        [SerializeField] private float boardSize = 10f;
        [SerializeField] private float spaceWidth = 1f;
        [SerializeField] private float cornerSize = 1.5f;
        
        [Header("Token Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float hopHeight = 0.3f;
        [SerializeField] private AnimationCurve moveCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        
        [Header("Prefabs")]
        [SerializeField] private GameObject tokenPrefab;
        [SerializeField] private GameObject housePrefab;
        [SerializeField] private GameObject hotelPrefab;
        [SerializeField] private GameObject spacePrefab;
        
        [Header("References")]
        [SerializeField] private Transform boardTransform;
        [SerializeField] private Transform tokensContainer;
        [SerializeField] private Transform buildingsContainer;
        
        // Space positions (calculated or set in editor)
        private Vector3[] spacePositions = new Vector3[40];
        private Vector3[] spaceDirections = new Vector3[40]; // Direction tokens should face
        
        // Active tokens
        private Dictionary<string, TokenController> playerTokens = new Dictionary<string, TokenController>();
        
        // Active buildings
        private Dictionary<int, List<GameObject>> propertyBuildings = new Dictionary<int, List<GameObject>>();
        
        // Events
        public event Action<int> OnSpaceClicked;
        public event Action OnTokenMoveComplete;
        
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
            CalculateSpacePositions();
            SubscribeToEvents();
        }
        
        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }
        
        #region Initialization
        
        private void CalculateSpacePositions()
        {
            // Calculate positions for all 40 board spaces
            // Board layout: 11 spaces per side (including corners)
            // Corners at positions 0, 10, 20, 30
            
            float halfBoard = boardSize / 2f;
            float sideLength = boardSize - (2 * cornerSize);
            float normalSpaceWidth = sideLength / 9f; // 9 normal spaces per side
            
            int index = 0;
            
            // Bottom row (GO to Jail) - positions 0-10
            // Right to left when looking at the board
            for (int i = 0; i <= 10; i++)
            {
                float x, z;
                if (i == 0) // GO corner
                {
                    x = halfBoard - cornerSize / 2;
                    z = -halfBoard + cornerSize / 2;
                }
                else if (i == 10) // Jail corner
                {
                    x = -halfBoard + cornerSize / 2;
                    z = -halfBoard + cornerSize / 2;
                }
                else
                {
                    x = halfBoard - cornerSize - (i - 0.5f) * normalSpaceWidth;
                    z = -halfBoard + spaceWidth / 2;
                }
                
                spacePositions[index] = new Vector3(x, 0, z);
                spaceDirections[index] = Vector3.forward;
                index++;
            }
            
            // Left side (St. Charles to NY Ave) - positions 11-19
            // Bottom to top
            for (int i = 1; i <= 9; i++)
            {
                float x = -halfBoard + spaceWidth / 2;
                float z = -halfBoard + cornerSize + (i - 0.5f) * normalSpaceWidth;
                
                spacePositions[index] = new Vector3(x, 0, z);
                spaceDirections[index] = Vector3.right;
                index++;
            }
            
            // Top row (Free Parking to Go To Jail) - positions 20-30
            // Left to right
            for (int i = 0; i <= 10; i++)
            {
                float x, z;
                if (i == 0) // Free Parking corner
                {
                    x = -halfBoard + cornerSize / 2;
                    z = halfBoard - cornerSize / 2;
                }
                else if (i == 10) // Go To Jail corner
                {
                    x = halfBoard - cornerSize / 2;
                    z = halfBoard - cornerSize / 2;
                }
                else
                {
                    x = -halfBoard + cornerSize + (i - 0.5f) * normalSpaceWidth;
                    z = halfBoard - spaceWidth / 2;
                }
                
                spacePositions[index] = new Vector3(x, 0, z);
                spaceDirections[index] = Vector3.back;
                index++;
            }
            
            // Right side (Pacific to Boardwalk) - positions 31-39
            // Top to bottom
            for (int i = 1; i <= 9; i++)
            {
                float x = halfBoard - spaceWidth / 2;
                float z = halfBoard - cornerSize - (i - 0.5f) * normalSpaceWidth;
                
                spacePositions[index] = new Vector3(x, 0, z);
                spaceDirections[index] = Vector3.left;
                index++;
            }
        }
        
        private void SubscribeToEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTokenMoved += HandleTokenMoved;
                GameManager.Instance.OnPropertyUpdated += HandlePropertyUpdated;
            }
        }
        
        private void UnsubscribeFromEvents()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnTokenMoved -= HandleTokenMoved;
                GameManager.Instance.OnPropertyUpdated -= HandlePropertyUpdated;
            }
        }
        
        #endregion
        
        #region Token Management
        
        public void CreateToken(string playerId, int tokenId, int startPosition = 0)
        {
            if (playerTokens.ContainsKey(playerId)) return;
            if (tokenPrefab == null) return;
            
            var tokenObj = Instantiate(tokenPrefab, tokensContainer);
            var tokenController = tokenObj.GetComponent<TokenController>();
            
            if (tokenController == null)
            {
                tokenController = tokenObj.AddComponent<TokenController>();
            }
            
            tokenController.Initialize(playerId, tokenId);
            tokenController.transform.position = GetSpacePosition(startPosition);
            
            // Set token color
            var tokenData = BoardData.PlayerTokens[tokenId];
            var renderer = tokenObj.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = tokenData.Color;
            }
            
            playerTokens[playerId] = tokenController;
        }
        
        public void RemoveToken(string playerId)
        {
            if (playerTokens.TryGetValue(playerId, out var token))
            {
                Destroy(token.gameObject);
                playerTokens.Remove(playerId);
            }
        }
        
        public void MoveToken(string playerId, int fromPosition, int toPosition, bool animate = true)
        {
            if (!playerTokens.TryGetValue(playerId, out var token)) return;
            
            if (animate)
            {
                StartCoroutine(AnimateTokenMove(token, fromPosition, toPosition));
            }
            else
            {
                token.transform.position = GetSpacePosition(toPosition);
            }
        }
        
        private IEnumerator AnimateTokenMove(TokenController token, int fromPosition, int toPosition)
        {
            int currentPos = fromPosition;
            
            // Calculate path (always move forward around the board)
            while (currentPos != toPosition)
            {
                int nextPos = (currentPos + 1) % 40;
                yield return StartCoroutine(AnimateTokenHop(token, currentPos, nextPos));
                currentPos = nextPos;
            }
            
            OnTokenMoveComplete?.Invoke();
        }
        
        private IEnumerator AnimateTokenHop(TokenController token, int fromPos, int toPos)
        {
            Vector3 startPos = GetSpacePosition(fromPos);
            Vector3 endPos = GetSpacePosition(toPos);
            
            float duration = 1f / moveSpeed;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = moveCurve.Evaluate(elapsed / duration);
                
                // Interpolate position
                Vector3 pos = Vector3.Lerp(startPos, endPos, t);
                
                // Add hop
                float hopProgress = Mathf.Sin(t * Mathf.PI);
                pos.y += hopProgress * hopHeight;
                
                token.transform.position = pos;
                
                yield return null;
            }
            
            token.transform.position = endPos;
        }
        
        private void HandleTokenMoved(int fromPosition, int toPosition)
        {
            // This event is just for notifications
            // Actual movement is triggered by MoveToken
        }
        
        #endregion
        
        #region Building Management
        
        public void UpdateBuildings(int propertyId, int houses, bool hasHotel)
        {
            // Remove existing buildings
            if (propertyBuildings.TryGetValue(propertyId, out var existingBuildings))
            {
                foreach (var building in existingBuildings)
                {
                    Destroy(building);
                }
                existingBuildings.Clear();
            }
            else
            {
                propertyBuildings[propertyId] = new List<GameObject>();
            }
            
            // Get building position
            Vector3 spacePos = GetSpacePosition(propertyId);
            Vector3 direction = spaceDirections[propertyId];
            
            if (hasHotel && hotelPrefab != null)
            {
                // Place hotel
                var hotel = Instantiate(hotelPrefab, buildingsContainer);
                hotel.transform.position = spacePos + direction * 0.3f + Vector3.up * 0.1f;
                propertyBuildings[propertyId].Add(hotel);
            }
            else if (houses > 0 && housePrefab != null)
            {
                // Place houses
                float spacing = 0.15f;
                float startOffset = -(houses - 1) * spacing / 2f;
                Vector3 perpendicular = Vector3.Cross(direction, Vector3.up);
                
                for (int i = 0; i < houses; i++)
                {
                    var house = Instantiate(housePrefab, buildingsContainer);
                    Vector3 offset = direction * 0.3f + perpendicular * (startOffset + i * spacing);
                    house.transform.position = spacePos + offset + Vector3.up * 0.05f;
                    propertyBuildings[propertyId].Add(house);
                }
            }
        }
        
        private void HandlePropertyUpdated(PropertyState property)
        {
            UpdateBuildings(property.Id, property.Houses, property.Hotel);
        }
        
        #endregion
        
        #region Utility Methods
        
        public Vector3 GetSpacePosition(int spaceIndex)
        {
            if (spaceIndex >= 0 && spaceIndex < spacePositions.Length)
            {
                return boardTransform != null 
                    ? boardTransform.TransformPoint(spacePositions[spaceIndex])
                    : spacePositions[spaceIndex];
            }
            return Vector3.zero;
        }
        
        public Vector3 GetSpaceDirection(int spaceIndex)
        {
            if (spaceIndex >= 0 && spaceIndex < spaceDirections.Length)
            {
                return spaceDirections[spaceIndex];
            }
            return Vector3.forward;
        }
        
        public int GetSpaceAtPosition(Vector3 worldPosition)
        {
            float minDist = float.MaxValue;
            int closestSpace = 0;
            
            for (int i = 0; i < 40; i++)
            {
                float dist = Vector3.Distance(worldPosition, GetSpacePosition(i));
                if (dist < minDist)
                {
                    minDist = dist;
                    closestSpace = i;
                }
            }
            
            return closestSpace;
        }
        
        public void HighlightSpace(int spaceIndex, Color color)
        {
            // Implementation depends on your visual style
            // Could use a highlight object, shader effect, etc.
        }
        
        public void ClearHighlights()
        {
            // Clear all space highlights
        }
        
        #endregion
    }
    
    public class TokenController : MonoBehaviour
    {
        public string PlayerId { get; private set; }
        public int TokenId { get; private set; }
        
        private Animator animator;
        
        public void Initialize(string playerId, int tokenId)
        {
            PlayerId = playerId;
            TokenId = tokenId;
            animator = GetComponent<Animator>();
        }
        
        public void PlayAnimation(string animationName)
        {
            if (animator != null)
            {
                animator.Play(animationName);
            }
        }
        
        public void SetHighlight(bool highlighted)
        {
            // Toggle highlight effect (glow, outline, etc.)
        }
    }
}
