using UnityEngine;

namespace Tideway
{
    public sealed class SalonAudio : MonoBehaviour
    {
        private AudioSource _music, _choice, _echo, _throw;
        private AudioClip _chip, _roll;
        private bool _muted;

        public void Open(PlayerJournal profile)
        {
            _music = Source();
            _music.clip = Resources.Load<AudioClip>("Audio/Salon");
            _music.loop = true;
            _music.volume = .42f;
            _choice = Source();
            _echo = Source();
            _throw = Source();
            _chip = Resources.Load<AudioClip>("Audio/Chip");
            _roll = Resources.Load<AudioClip>("Audio/Roll");
            _echo.clip = _chip;
            _echo.volume = .67f;
            _echo.pitch = 1.15f;
            Configure(profile);
        }

        private AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0;
            return s;
        }

        public void Configure(PlayerJournal profile)
        {
            _muted = profile.muteEffects;
            _choice.mute = _echo.mute = _throw.mute = _muted;
            if (profile.muteMusic) _music.Pause();
            else if (!_music.isPlaying)
            {
                _music.UnPause();
                if (!_music.isPlaying) _music.Play();
            }
        }

        public void Chip(bool payout = false)
        {
            if (_muted) return;
            _choice.pitch = payout ? .9f : 1;
            _choice.PlayOneShot(_chip, .85f);
            if (payout) _echo.PlayDelayed(.12f);
        }

        public void Throw()
        {
            if (!_muted) _throw.PlayOneShot(_roll);
        }

        public bool Ready => _chip && _roll && _music.clip;
    }
}
