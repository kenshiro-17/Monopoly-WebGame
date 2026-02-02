// Monopoly Game - Animation Controller
// Manages all game animations

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Animation
{
    public class AnimationManager : MonoBehaviour
    {
        public static AnimationManager Instance { get; private set; }
        
        [Header("Animation Curves")]
        [SerializeField] private AnimationCurve easingCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [SerializeField] private AnimationCurve bounceCurve;
        [SerializeField] private AnimationCurve shakeCurve;
        
        [Header("Default Durations")]
        [SerializeField] private float defaultMoveDuration = 0.5f;
        [SerializeField] private float defaultFadeDuration = 0.3f;
        [SerializeField] private float defaultScaleDuration = 0.2f;
        
        [Header("Particle Systems")]
        [SerializeField] private ParticleSystem moneyParticles;
        [SerializeField] private ParticleSystem celebrationParticles;
        [SerializeField] private ParticleSystem jailParticles;
        
        private Dictionary<string, Coroutine> activeAnimations = new Dictionary<string, Coroutine>();
        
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
        
        #region Transform Animations
        
        public Coroutine MoveTo(Transform target, Vector3 endPosition, float duration = -1, Action onComplete = null)
        {
            if (duration < 0) duration = defaultMoveDuration;
            return StartCoroutine(MoveToCoroutine(target, endPosition, duration, onComplete));
        }
        
        private IEnumerator MoveToCoroutine(Transform target, Vector3 endPosition, float duration, Action onComplete)
        {
            Vector3 startPosition = target.position;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = easingCurve.Evaluate(elapsed / duration);
                target.position = Vector3.Lerp(startPosition, endPosition, t);
                yield return null;
            }
            
            target.position = endPosition;
            onComplete?.Invoke();
        }
        
        public Coroutine MoveAlongPath(Transform target, Vector3[] path, float duration, Action onComplete = null)
        {
            return StartCoroutine(MoveAlongPathCoroutine(target, path, duration, onComplete));
        }
        
        private IEnumerator MoveAlongPathCoroutine(Transform target, Vector3[] path, float totalDuration, Action onComplete)
        {
            if (path.Length < 2)
            {
                onComplete?.Invoke();
                yield break;
            }
            
            float durationPerSegment = totalDuration / (path.Length - 1);
            
            for (int i = 0; i < path.Length - 1; i++)
            {
                yield return MoveToCoroutine(target, path[i + 1], durationPerSegment, null);
            }
            
            onComplete?.Invoke();
        }
        
        public Coroutine ScaleTo(Transform target, Vector3 endScale, float duration = -1, Action onComplete = null)
        {
            if (duration < 0) duration = defaultScaleDuration;
            return StartCoroutine(ScaleToCoroutine(target, endScale, duration, onComplete));
        }
        
        private IEnumerator ScaleToCoroutine(Transform target, Vector3 endScale, float duration, Action onComplete)
        {
            Vector3 startScale = target.localScale;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = easingCurve.Evaluate(elapsed / duration);
                target.localScale = Vector3.Lerp(startScale, endScale, t);
                yield return null;
            }
            
            target.localScale = endScale;
            onComplete?.Invoke();
        }
        
        public Coroutine RotateTo(Transform target, Quaternion endRotation, float duration, Action onComplete = null)
        {
            return StartCoroutine(RotateToCoroutine(target, endRotation, duration, onComplete));
        }
        
        private IEnumerator RotateToCoroutine(Transform target, Quaternion endRotation, float duration, Action onComplete)
        {
            Quaternion startRotation = target.rotation;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = easingCurve.Evaluate(elapsed / duration);
                target.rotation = Quaternion.Slerp(startRotation, endRotation, t);
                yield return null;
            }
            
            target.rotation = endRotation;
            onComplete?.Invoke();
        }
        
        #endregion
        
        #region UI Animations
        
        public Coroutine FadeCanvasGroup(CanvasGroup group, float targetAlpha, float duration = -1, Action onComplete = null)
        {
            if (duration < 0) duration = defaultFadeDuration;
            return StartCoroutine(FadeCanvasGroupCoroutine(group, targetAlpha, duration, onComplete));
        }
        
        private IEnumerator FadeCanvasGroupCoroutine(CanvasGroup group, float targetAlpha, float duration, Action onComplete)
        {
            float startAlpha = group.alpha;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }
            
            group.alpha = targetAlpha;
            onComplete?.Invoke();
        }
        
        public Coroutine PunchScale(Transform target, float punchAmount = 0.2f, float duration = 0.3f)
        {
            return StartCoroutine(PunchScaleCoroutine(target, punchAmount, duration));
        }
        
        private IEnumerator PunchScaleCoroutine(Transform target, float punchAmount, float duration)
        {
            Vector3 originalScale = target.localScale;
            Vector3 punchScale = originalScale * (1 + punchAmount);
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // Punch out then back
                float scale = bounceCurve != null 
                    ? bounceCurve.Evaluate(t) 
                    : Mathf.Sin(t * Mathf.PI) * (1 - t);
                
                target.localScale = Vector3.Lerp(originalScale, punchScale, scale);
                yield return null;
            }
            
            target.localScale = originalScale;
        }
        
        public Coroutine Shake(Transform target, float intensity = 0.1f, float duration = 0.5f)
        {
            return StartCoroutine(ShakeCoroutine(target, intensity, duration));
        }
        
        private IEnumerator ShakeCoroutine(Transform target, float intensity, float duration)
        {
            Vector3 originalPosition = target.position;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float dampening = 1 - (elapsed / duration);
                
                float x = UnityEngine.Random.Range(-1f, 1f) * intensity * dampening;
                float y = UnityEngine.Random.Range(-1f, 1f) * intensity * dampening;
                
                target.position = originalPosition + new Vector3(x, y, 0);
                yield return null;
            }
            
            target.position = originalPosition;
        }
        
        public Coroutine TypewriterText(TMPro.TextMeshProUGUI textComponent, string fullText, float charDelay = 0.05f, Action onComplete = null)
        {
            return StartCoroutine(TypewriterCoroutine(textComponent, fullText, charDelay, onComplete));
        }
        
        private IEnumerator TypewriterCoroutine(TMPro.TextMeshProUGUI textComponent, string fullText, float charDelay, Action onComplete)
        {
            textComponent.text = "";
            
            foreach (char c in fullText)
            {
                textComponent.text += c;
                yield return new WaitForSeconds(charDelay);
            }
            
            onComplete?.Invoke();
        }
        
        #endregion
        
        #region Particle Effects
        
        public void PlayMoneyEffect(Vector3 position)
        {
            if (moneyParticles != null)
            {
                moneyParticles.transform.position = position;
                moneyParticles.Play();
            }
        }
        
        public void PlayCelebration(Vector3 position)
        {
            if (celebrationParticles != null)
            {
                celebrationParticles.transform.position = position;
                celebrationParticles.Play();
            }
        }
        
        public void PlayJailEffect(Vector3 position)
        {
            if (jailParticles != null)
            {
                jailParticles.transform.position = position;
                jailParticles.Play();
            }
        }
        
        #endregion
        
        #region Composite Animations
        
        public Coroutine AnimateMoneyTransfer(Vector3 from, Vector3 to, int amount, Action onComplete = null)
        {
            return StartCoroutine(MoneyTransferCoroutine(from, to, amount, onComplete));
        }
        
        private IEnumerator MoneyTransferCoroutine(Vector3 from, Vector3 to, int amount, Action onComplete)
        {
            // Create floating text
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                var textObj = new GameObject("MoneyText");
                textObj.transform.SetParent(canvas.transform, false);
                
                var text = textObj.AddComponent<TMPro.TextMeshProUGUI>();
                text.text = $"${amount}";
                text.fontSize = 36;
                text.alignment = TMPro.TextAlignmentOptions.Center;
                text.color = Color.green;
                
                // Convert world to screen position
                var cam = Camera.main;
                if (cam != null)
                {
                    text.rectTransform.position = cam.WorldToScreenPoint(from);
                    
                    float duration = 1f;
                    float elapsed = 0f;
                    Vector3 startScreen = text.rectTransform.position;
                    Vector3 endScreen = cam.WorldToScreenPoint(to);
                    
                    while (elapsed < duration)
                    {
                        elapsed += Time.deltaTime;
                        float t = easingCurve.Evaluate(elapsed / duration);
                        
                        text.rectTransform.position = Vector3.Lerp(startScreen, endScreen, t);
                        text.alpha = 1 - t * 0.5f;
                        
                        yield return null;
                    }
                }
                
                Destroy(textObj);
            }
            
            PlayMoneyEffect(to);
            onComplete?.Invoke();
        }
        
        public Coroutine AnimatePropertyPurchase(Transform property, Action onComplete = null)
        {
            return StartCoroutine(PropertyPurchaseCoroutine(property, onComplete));
        }
        
        private IEnumerator PropertyPurchaseCoroutine(Transform property, Action onComplete)
        {
            // Flash and scale effect
            yield return PunchScaleCoroutine(property, 0.3f, 0.3f);
            
            // Glow effect would be handled by shader/material
            
            onComplete?.Invoke();
        }
        
        public Coroutine AnimateHouseBuild(Transform property, GameObject housePrefab, Action onComplete = null)
        {
            return StartCoroutine(HouseBuildCoroutine(property, housePrefab, onComplete));
        }
        
        private IEnumerator HouseBuildCoroutine(Transform property, GameObject housePrefab, Action onComplete)
        {
            if (housePrefab == null)
            {
                onComplete?.Invoke();
                yield break;
            }
            
            // Spawn house above property
            Vector3 spawnPos = property.position + Vector3.up * 2f;
            var house = Instantiate(housePrefab, spawnPos, Quaternion.identity);
            house.transform.localScale = Vector3.zero;
            
            // Scale up while falling
            float duration = 0.5f;
            float elapsed = 0f;
            Vector3 targetPos = property.position + Vector3.up * 0.2f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = easingCurve.Evaluate(elapsed / duration);
                
                house.transform.position = Vector3.Lerp(spawnPos, targetPos, t);
                house.transform.localScale = Vector3.one * t;
                
                yield return null;
            }
            
            house.transform.position = targetPos;
            house.transform.localScale = Vector3.one;
            
            // Bounce on land
            yield return PunchScaleCoroutine(house.transform, 0.2f, 0.2f);
            
            onComplete?.Invoke();
        }
        
        public Coroutine AnimateBankruptcy(Transform player, Action onComplete = null)
        {
            return StartCoroutine(BankruptcyCoroutine(player, onComplete));
        }
        
        private IEnumerator BankruptcyCoroutine(Transform player, Action onComplete)
        {
            // Shake player token
            yield return ShakeCoroutine(player, 0.2f, 0.5f);
            
            // Fade out
            var renderer = player.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                var material = renderer.material;
                float elapsed = 0f;
                float duration = 1f;
                Color startColor = material.color;
                Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0.3f);
                
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / duration;
                    material.color = Color.Lerp(startColor, endColor, t);
                    yield return null;
                }
            }
            
            onComplete?.Invoke();
        }
        
        #endregion
        
        #region Utility
        
        public void StopAnimation(string key)
        {
            if (activeAnimations.TryGetValue(key, out var coroutine))
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
                activeAnimations.Remove(key);
            }
        }
        
        public void StopAllAnimations()
        {
            foreach (var coroutine in activeAnimations.Values)
            {
                if (coroutine != null)
                {
                    StopCoroutine(coroutine);
                }
            }
            activeAnimations.Clear();
        }
        
        #endregion
    }
}
