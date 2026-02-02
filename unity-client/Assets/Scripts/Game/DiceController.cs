// Monopoly Game - Dice Controller
// Handles dice rolling visuals and animations

using System;
using System.Collections;
using UnityEngine;
using Monopoly.Network;

namespace Monopoly.Game
{
    public class DiceController : MonoBehaviour
    {
        public static DiceController Instance { get; private set; }
        
        [Header("Dice Objects")]
        [SerializeField] private GameObject die1;
        [SerializeField] private GameObject die2;
        [SerializeField] private Transform diceSpawnPoint;
        [SerializeField] private Transform diceRestPoint;
        
        [Header("Animation Settings")]
        [SerializeField] private float rollDuration = 1.5f;
        [SerializeField] private float spinSpeed = 720f;
        [SerializeField] private float bounceHeight = 2f;
        [SerializeField] private int bounceCount = 3;
        [SerializeField] private AnimationCurve bounceCurve;
        
        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip rollSound;
        [SerializeField] private AudioClip bounceSound;
        
        // Dice face rotations (Unity's default cube)
        private readonly Quaternion[] diceFaceRotations = new Quaternion[]
        {
            Quaternion.Euler(0, 0, 0),      // 1 facing up
            Quaternion.Euler(0, 0, 90),     // 2 facing up
            Quaternion.Euler(-90, 0, 0),    // 3 facing up
            Quaternion.Euler(90, 0, 0),     // 4 facing up
            Quaternion.Euler(0, 0, -90),    // 5 facing up
            Quaternion.Euler(180, 0, 0)     // 6 facing up
        };
        
        private bool isRolling = false;
        private Coroutine rollCoroutine;
        
        // Events
        public event Action OnRollStarted;
        public event Action<int, int> OnRollComplete;
        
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
            // Subscribe to network dice results
            if (WebSocketClient.Instance != null)
            {
                WebSocketClient.Instance.OnDiceResult += HandleDiceResult;
            }
            
            // Initialize dice position
            if (die1 != null) die1.SetActive(false);
            if (die2 != null) die2.SetActive(false);
        }
        
        private void OnDestroy()
        {
            if (WebSocketClient.Instance != null)
            {
                WebSocketClient.Instance.OnDiceResult -= HandleDiceResult;
            }
        }
        
        #region Public Methods
        
        public void RollDice()
        {
            if (isRolling) return;
            
            // Request roll from server
            WebSocketClient.Instance?.SendRollDice();
        }
        
        public void ShowDice(int value1, int value2, bool animate = true)
        {
            if (die1 != null) die1.SetActive(true);
            if (die2 != null) die2.SetActive(true);
            
            if (animate)
            {
                if (rollCoroutine != null)
                {
                    StopCoroutine(rollCoroutine);
                }
                rollCoroutine = StartCoroutine(AnimateRoll(value1, value2));
            }
            else
            {
                SetDiceValues(value1, value2);
            }
        }
        
        public void HideDice()
        {
            if (die1 != null) die1.SetActive(false);
            if (die2 != null) die2.SetActive(false);
        }
        
        #endregion
        
        #region Private Methods
        
        private void HandleDiceResult(DiceResult result)
        {
            ShowDice(result.die1, result.die2, true);
        }
        
        private IEnumerator AnimateRoll(int finalValue1, int finalValue2)
        {
            isRolling = true;
            OnRollStarted?.Invoke();
            
            // Play roll sound
            if (audioSource != null && rollSound != null)
            {
                audioSource.PlayOneShot(rollSound);
            }
            
            // Reset positions
            Vector3 startPos1 = diceSpawnPoint != null ? diceSpawnPoint.position : Vector3.up * 3;
            Vector3 startPos2 = startPos1 + Vector3.right * 0.5f;
            Vector3 endPos1 = diceRestPoint != null ? diceRestPoint.position : Vector3.zero;
            Vector3 endPos2 = endPos1 + Vector3.right * 0.8f;
            
            if (die1 != null) die1.transform.position = startPos1;
            if (die2 != null) die2.transform.position = startPos2;
            
            float elapsed = 0f;
            
            // Spin and bounce animation
            while (elapsed < rollDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / rollDuration;
                
                // Calculate bounce
                float bounceProgress = bounceCurve != null ? bounceCurve.Evaluate(t) : CalculateBounce(t);
                float currentHeight = bounceProgress * bounceHeight * (1 - t);
                
                // Interpolate position
                if (die1 != null)
                {
                    Vector3 pos1 = Vector3.Lerp(startPos1, endPos1, t);
                    pos1.y += currentHeight;
                    die1.transform.position = pos1;
                    
                    // Spin
                    die1.transform.Rotate(spinSpeed * Time.deltaTime * (1 - t), 
                                          spinSpeed * 0.7f * Time.deltaTime * (1 - t), 
                                          spinSpeed * 0.5f * Time.deltaTime * (1 - t));
                }
                
                if (die2 != null)
                {
                    Vector3 pos2 = Vector3.Lerp(startPos2, endPos2, t);
                    pos2.y += currentHeight;
                    die2.transform.position = pos2;
                    
                    // Spin (slightly different)
                    die2.transform.Rotate(spinSpeed * 0.8f * Time.deltaTime * (1 - t), 
                                          spinSpeed * Time.deltaTime * (1 - t), 
                                          spinSpeed * 0.6f * Time.deltaTime * (1 - t));
                }
                
                yield return null;
            }
            
            // Set final values
            SetDiceValues(finalValue1, finalValue2);
            
            // Settle animation
            yield return StartCoroutine(SettleDice(endPos1, endPos2));
            
            isRolling = false;
            OnRollComplete?.Invoke(finalValue1, finalValue2);
        }
        
        private float CalculateBounce(float t)
        {
            // Simple bounce formula
            float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * bounceCount));
            return bounce * (1 - t);
        }
        
        private IEnumerator SettleDice(Vector3 pos1, Vector3 pos2)
        {
            float settleDuration = 0.3f;
            float elapsed = 0f;
            
            Quaternion startRot1 = die1 != null ? die1.transform.rotation : Quaternion.identity;
            Quaternion startRot2 = die2 != null ? die2.transform.rotation : Quaternion.identity;
            
            while (elapsed < settleDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / settleDuration;
                float smooth = Mathf.SmoothStep(0, 1, t);
                
                if (die1 != null)
                {
                    die1.transform.position = Vector3.Lerp(die1.transform.position, pos1, smooth);
                }
                
                if (die2 != null)
                {
                    die2.transform.position = Vector3.Lerp(die2.transform.position, pos2, smooth);
                }
                
                yield return null;
            }
            
            // Play settle sound
            if (audioSource != null && bounceSound != null)
            {
                audioSource.PlayOneShot(bounceSound, 0.5f);
            }
        }
        
        private void SetDiceValues(int value1, int value2)
        {
            if (die1 != null && value1 >= 1 && value1 <= 6)
            {
                die1.transform.rotation = diceFaceRotations[value1 - 1];
            }
            
            if (die2 != null && value2 >= 1 && value2 <= 6)
            {
                die2.transform.rotation = diceFaceRotations[value2 - 1];
            }
        }
        
        #endregion
        
        #region Properties
        
        public bool IsRolling => isRolling;
        
        #endregion
    }
}
