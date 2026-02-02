// Monopoly Game - Audio Manager
// Manages all game audio and sound effects

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Monopoly.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        
        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource ambientSource;
        
        [Header("Music Tracks")]
        [SerializeField] private AudioClip mainMenuMusic;
        [SerializeField] private AudioClip lobbyMusic;
        [SerializeField] private AudioClip gameMusic;
        [SerializeField] private AudioClip victoryMusic;
        
        [Header("Sound Effects")]
        [SerializeField] private AudioClip diceRoll;
        [SerializeField] private AudioClip diceHit;
        [SerializeField] private AudioClip tokenMove;
        [SerializeField] private AudioClip tokenLand;
        [SerializeField] private AudioClip buyProperty;
        [SerializeField] private AudioClip payRent;
        [SerializeField] private AudioClip collectMoney;
        [SerializeField] private AudioClip buildHouse;
        [SerializeField] private AudioClip buildHotel;
        [SerializeField] private AudioClip mortgage;
        [SerializeField] private AudioClip auctionBid;
        [SerializeField] private AudioClip auctionWin;
        [SerializeField] private AudioClip drawCard;
        [SerializeField] private AudioClip goToJail;
        [SerializeField] private AudioClip getOutOfJail;
        [SerializeField] private AudioClip bankruptcy;
        [SerializeField] private AudioClip turnStart;
        [SerializeField] private AudioClip turnEnd;
        [SerializeField] private AudioClip buttonClick;
        [SerializeField] private AudioClip notification;
        [SerializeField] private AudioClip error;
        [SerializeField] private AudioClip chat;
        [SerializeField] private AudioClip passGo;
        [SerializeField] private AudioClip doubles;
        [SerializeField] private AudioClip tradeOffer;
        [SerializeField] private AudioClip tradeAccept;
        [SerializeField] private AudioClip tradeReject;
        
        [Header("Settings")]
        [SerializeField] private float musicVolume = 0.5f;
        [SerializeField] private float sfxVolume = 1f;
        [SerializeField] private float ambientVolume = 0.3f;
        [SerializeField] private float crossfadeDuration = 1f;
        
        private Coroutine musicCoroutine;
        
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
            LoadVolumeSettings();
        }
        
        #region Music
        
        public void PlayMainMenuMusic()
        {
            PlayMusic(mainMenuMusic);
        }
        
        public void PlayLobbyMusic()
        {
            PlayMusic(lobbyMusic);
        }
        
        public void PlayGameMusic()
        {
            PlayMusic(gameMusic);
        }
        
        public void PlayVictoryMusic()
        {
            PlayMusic(victoryMusic);
        }
        
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource == null) return;
            
            if (musicCoroutine != null)
            {
                StopCoroutine(musicCoroutine);
            }
            
            musicCoroutine = StartCoroutine(CrossfadeMusic(clip, loop));
        }
        
        private IEnumerator CrossfadeMusic(AudioClip newClip, bool loop)
        {
            float elapsed = 0f;
            float startVolume = musicSource.volume;
            
            // Fade out current music
            while (elapsed < crossfadeDuration / 2)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(startVolume, 0, elapsed / (crossfadeDuration / 2));
                yield return null;
            }
            
            // Switch clip
            musicSource.clip = newClip;
            musicSource.loop = loop;
            musicSource.Play();
            
            // Fade in new music
            elapsed = 0f;
            while (elapsed < crossfadeDuration / 2)
            {
                elapsed += Time.deltaTime;
                musicSource.volume = Mathf.Lerp(0, musicVolume, elapsed / (crossfadeDuration / 2));
                yield return null;
            }
            
            musicSource.volume = musicVolume;
        }
        
        public void StopMusic()
        {
            if (musicSource != null)
            {
                musicSource.Stop();
            }
        }
        
        public void PauseMusic()
        {
            if (musicSource != null)
            {
                musicSource.Pause();
            }
        }
        
        public void ResumeMusic()
        {
            if (musicSource != null)
            {
                musicSource.UnPause();
            }
        }
        
        #endregion
        
        #region Sound Effects
        
        public void PlayDiceRoll()
        {
            PlaySFX(diceRoll);
        }
        
        public void PlayDiceHit()
        {
            PlaySFX(diceHit);
        }
        
        public void PlayTokenMove()
        {
            PlaySFX(tokenMove, 0.7f);
        }
        
        public void PlayTokenLand()
        {
            PlaySFX(tokenLand);
        }
        
        public void PlayBuyProperty()
        {
            PlaySFX(buyProperty);
        }
        
        public void PlayPayRent()
        {
            PlaySFX(payRent);
        }
        
        public void PlayCollectMoney()
        {
            PlaySFX(collectMoney);
        }
        
        public void PlayBuildHouse()
        {
            PlaySFX(buildHouse);
        }
        
        public void PlayBuildHotel()
        {
            PlaySFX(buildHotel);
        }
        
        public void PlayMortgage()
        {
            PlaySFX(mortgage);
        }
        
        public void PlayAuctionBid()
        {
            PlaySFX(auctionBid);
        }
        
        public void PlayAuctionWin()
        {
            PlaySFX(auctionWin);
        }
        
        public void PlayDrawCard()
        {
            PlaySFX(drawCard);
        }
        
        public void PlayGoToJail()
        {
            PlaySFX(goToJail);
        }
        
        public void PlayGetOutOfJail()
        {
            PlaySFX(getOutOfJail);
        }
        
        public void PlayBankruptcy()
        {
            PlaySFX(bankruptcy);
        }
        
        public void PlayTurnStart()
        {
            PlaySFX(turnStart);
        }
        
        public void PlayTurnEnd()
        {
            PlaySFX(turnEnd);
        }
        
        public void PlayButtonClick()
        {
            PlaySFX(buttonClick, 0.5f);
        }
        
        public void PlayNotification()
        {
            PlaySFX(notification);
        }
        
        public void PlayError()
        {
            PlaySFX(error);
        }
        
        public void PlayChat()
        {
            PlaySFX(chat, 0.5f);
        }
        
        public void PlayPassGo()
        {
            PlaySFX(passGo);
        }
        
        public void PlayDoubles()
        {
            PlaySFX(doubles);
        }
        
        public void PlayTradeOffer()
        {
            PlaySFX(tradeOffer);
        }
        
        public void PlayTradeAccept()
        {
            PlaySFX(tradeAccept);
        }
        
        public void PlayTradeReject()
        {
            PlaySFX(tradeReject);
        }
        
        public void PlaySFX(AudioClip clip, float volumeMultiplier = 1f)
        {
            if (clip == null || sfxSource == null) return;
            
            sfxSource.PlayOneShot(clip, sfxVolume * volumeMultiplier);
        }
        
        public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volumeMultiplier = 1f)
        {
            if (clip == null) return;
            
            AudioSource.PlayClipAtPoint(clip, position, sfxVolume * volumeMultiplier);
        }
        
        #endregion
        
        #region Volume Settings
        
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicSource != null)
            {
                musicSource.volume = musicVolume;
            }
            SaveVolumeSettings();
        }
        
        public void SetSFXVolume(float volume)
        {
            sfxVolume = Mathf.Clamp01(volume);
            SaveVolumeSettings();
        }
        
        public void SetAmbientVolume(float volume)
        {
            ambientVolume = Mathf.Clamp01(volume);
            if (ambientSource != null)
            {
                ambientSource.volume = ambientVolume;
            }
            SaveVolumeSettings();
        }
        
        public void SetMasterMute(bool muted)
        {
            AudioListener.volume = muted ? 0 : 1;
            PlayerPrefs.SetInt("MasterMute", muted ? 1 : 0);
        }
        
        private void SaveVolumeSettings()
        {
            PlayerPrefs.SetFloat("MusicVolume", musicVolume);
            PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
            PlayerPrefs.SetFloat("AmbientVolume", ambientVolume);
            PlayerPrefs.Save();
        }
        
        private void LoadVolumeSettings()
        {
            musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.5f);
            sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 1f);
            ambientVolume = PlayerPrefs.GetFloat("AmbientVolume", 0.3f);
            bool muted = PlayerPrefs.GetInt("MasterMute", 0) == 1;
            
            if (musicSource != null) musicSource.volume = musicVolume;
            if (ambientSource != null) ambientSource.volume = ambientVolume;
            AudioListener.volume = muted ? 0 : 1;
        }
        
        #endregion
        
        #region Properties
        
        public float MusicVolume => musicVolume;
        public float SFXVolume => sfxVolume;
        public float AmbientVolume => ambientVolume;
        
        #endregion
    }
}
