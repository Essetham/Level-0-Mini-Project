using System.Collections.Generic;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// build-trigger-1
namespace L0Demo
{
    public class L0DemoContext
    {
        public static L0DemoContext Current;

        public L0DemoConfig Config;
        public L0ArtMap Art;
        public L0VectorMap VectorMap;
        public L0DemoState State;
        public L0ScreenRouter Router;
        public L0AudioService Audio;
        public L0StorySceneHost StoryHost;
        public L0Toast Toast;
        public TMP_FontAsset Font;

        public Sprite Sprite(string key) => Art != null ? Art.Resolve(key) : null;
        public Sprite Vector(string key) => VectorMap != null ? VectorMap.Resolve(key) : null;
        public void Save() => L0SaveService.Save(State);
        public void Say(string message) => Toast?.Show(message);
        public void Refresh() => Router?.RefreshCurrent();
        public bool IsEnglish => State != null && State.IsEnglish;
        public string Text(string en, string zh) => IsEnglish ? en : zh;

        public bool SetLanguage(string lang)
        {
            string next = lang == "en" ? "en" : "zh";
            if (State == null) return false;
            bool changed = State.NormalizedLanguage() != next;
            State.language = next;
            if (!changed) return false;
            Save();
            Refresh();
            return true;
        }
    }

    public class L0AudioService
    {
        private readonly AudioSource _bgm;
        private readonly AudioSource _voice;
        private readonly AudioSource _sfx;
        private readonly L0DemoConfig _config;
        private readonly L0DemoState _state;
        private readonly HashSet<object> _musicSuppressionOwners = new HashSet<object>();
        private readonly HashSet<string> _missingCues = new HashSet<string>();
        private object _musicOwner;
        private bool _paused;
        private bool _fallbackMuted;
        private bool _fallbackMusicEnabled;

        public L0AudioService(GameObject host, L0DemoConfig config, L0DemoState state)
        {
            _config = config;
            _state = state;
            _bgm = host.AddComponent<AudioSource>();
            _voice = host.AddComponent<AudioSource>();
            _sfx = host.AddComponent<AudioSource>();
            _bgm.loop = true;
            _voice.loop = false;
            _sfx.loop = false;
            _bgm.spatialBlend = 0f;
            _voice.spatialBlend = 0f;
            _sfx.spatialBlend = 0f;
            _bgm.playOnAwake = false;
            _voice.playOnAwake = false;
            _sfx.playOnAwake = false;
            _bgm.volume = config != null ? config.musicVolume : .35f;
            _voice.volume = config != null ? config.voiceVolume : 1f;
            _sfx.volume = config != null ? config.effectsVolume : .72f;
            _bgm.outputAudioMixerGroup = config != null ? config.musicGroup : null;
            _voice.outputAudioMixerGroup = config != null ? config.voiceGroup : null;
            _sfx.outputAudioMixerGroup = config != null ? config.effectsGroup : null;
            Apply();
            if (_state != null && _state.musicEnabled && config != null && config.bgm != null)
            {
                _bgm.clip = config.bgm;
                _bgm.Play();
            }
        }

        public void Apply()
        {
            bool muted = _state != null ? _state.soundMuted : _fallbackMuted;
            bool musicEnabled = _state != null ? _state.musicEnabled : _fallbackMusicEnabled;
            _voice.mute = muted;
            _sfx.mute = muted;
            _bgm.mute = muted || (_musicOwner == null &&
                (!musicEnabled || _musicSuppressionOwners.Count > 0));
        }

        public void SetMusicSuppressed(object owner, bool suppressed)
        {
            if (owner == null) throw new System.ArgumentNullException(nameof(owner));
            if (suppressed) _musicSuppressionOwners.Add(owner);
            else _musicSuppressionOwners.Remove(owner);
            Apply();
        }

        public void SetMuted(bool muted)
        {
            if (_state != null) _state.soundMuted = muted;
            else _fallbackMuted = muted;
            Apply();
        }

        public void PauseVoice() => _voice.Pause();
        public void ResumeVoice() => _voice.UnPause();
        public void StopVoice() => _voice.Stop();

        public void SetMusic(bool enabled)
        {
            if (_state != null) _state.musicEnabled = enabled;
            else _fallbackMusicEnabled = enabled;
            if (enabled && _musicOwner == null)
            {
                if (_bgm.clip == null && _config != null && _config.bgm != null)
                {
                    _bgm.clip = _config.bgm;
                    _bgm.volume = _config.musicVolume;
                    _bgm.Play();
                    if (_paused) _bgm.Pause();
                }
                else if (!_paused && !_bgm.isPlaying && _bgm.clip != null)
                {
                    _bgm.volume = _config != null ? _config.musicVolume : .35f;
                    _bgm.Play();
                }
            }
            Apply();
        }

        public void PlayMusic(string id, object owner, bool continueTime = false)
        {
            if (owner == null) throw new System.ArgumentNullException(nameof(owner));
            var cue = FindCue(_config != null ? _config.musicCues : null, id);
            if (cue == null || cue.clip == null) { WarnMissing(id); return; }
            _bgm.volume = _config.musicVolume * cue.volume;
            if (ReferenceEquals(_musicOwner, owner) && _bgm.clip == cue.clip) { Apply(); return; }
            var previous = _bgm.clip;
            bool carry = continueTime && previous != null && previous != cue.clip && cue.clip.samples > 0 &&
                previous.samples > 0 && (_bgm.isPlaying || _paused);
            long position = carry ? (long)_bgm.timeSamples * cue.clip.samples / previous.samples : 0;
            _bgm.Stop();
            _musicOwner = owner;
            _bgm.clip = cue.clip;
            _bgm.loop = true;
            _bgm.Play();
            if (carry) _bgm.timeSamples = (int)Mathf.Clamp(position, 0, cue.clip.samples - 1);
            if (_paused) _bgm.Pause();
            Apply();
        }

        public void StopMusic(object owner)
        {
            if (owner == null || !ReferenceEquals(_musicOwner, owner)) return;
            _bgm.Stop();
        }

        public void ReleaseMusic(object owner)
        {
            if (owner == null || !ReferenceEquals(_musicOwner, owner)) return;
            _musicOwner = null;
            _bgm.Stop();
            _bgm.clip = null;
            if ((_state != null ? _state.musicEnabled : _fallbackMusicEnabled) &&
                _config != null && _config.bgm != null)
            {
                _bgm.clip = _config.bgm;
                _bgm.volume = _config.musicVolume;
                _bgm.Play();
                if (_paused) _bgm.Pause();
            }
            Apply();
        }

        public void SetPaused(bool paused)
        {
            if (_paused == paused) return;
            _paused = paused;
            if (paused) { _bgm.Pause(); _voice.Pause(); _sfx.Pause(); }
            else { _bgm.UnPause(); _voice.UnPause(); _sfx.UnPause(); }
        }

        public void StopEffects() => _sfx.Stop();

        public float PlayVoice(string clipName)
        {
            var cue = FindCue(_config != null ? _config.voiceCues : null, clipName);
            var clip = cue != null ? cue.clip : Find(_config != null ? _config.narration : null, clipName);
            if (cue == null && clip == null) clip = Find(_config != null ? _config.words : null, clipName);
            if (clip == null) { WarnMissing(clipName); return 0f; }
            _voice.Stop();
            _voice.clip = clip;
            _voice.volume = (_config != null ? _config.voiceVolume : 1f) * (cue != null ? cue.volume : 1f);
            _voice.Play();
            if (_paused) _voice.Pause();
            return clip.length;
        }

        public void PlaySfx(string clipName, float volumeScale = 1f)
        {
            var cue = FindCue(_config != null ? _config.effectCues : null, clipName);
            var clip = cue != null ? cue.clip : Find(_config != null ? _config.sfx : null, clipName);
            if (clip == null) { WarnMissing(clipName); return; }
            _sfx.volume = _config != null ? _config.effectsVolume : .72f;
            _sfx.PlayOneShot(clip, (cue != null ? cue.volume : 1f) * Mathf.Clamp01(volumeScale));
            if (_paused) _sfx.Pause();
        }

        private void WarnMissing(string id)
        {
            if (_missingCues.Add(id)) Debug.LogWarning("[L0] Audio cue unavailable: " + (id ?? "<null>"));
        }

        private static L0AudioCue FindCue(L0AudioCue[] cues, string id)
        {
            if (cues == null || string.IsNullOrEmpty(id)) return null;
            foreach (var cue in cues)
                if (cue != null && cue.id == id) return cue;
            return null;
        }

        private static AudioClip Find(AudioClip[] clips, string name)
        {
            if (clips == null || string.IsNullOrEmpty(name)) return null;
            foreach (var c in clips)
                if (c != null && c.name == name) return c;
            return null;
        }
    }

}
