using System;
using App;
using ILib.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace Denpa
{
    public sealed partial class Entry
    {
        private readonly LipSyncController mouth = new LipSyncController();
        private IPlayingSoundContext voice;
        private IDisposable glitch, noise;
        private float signalUntil;
        private void Effect(SoundID.Game id)
        {
            if (!GameConfig.I.InGameConfig.EffectSEOff) sound.Play(id);
        }

        private void StopVoice()
        {
            mouth.Reset();
            if (voice != null && (voice.IsValid || voice.IsLoading)) voice.FadeOut(.08f);
            voice = null;
        }

        private void Speak(string id)
        {
            StopVoice();
            var config = GameConfig.I.InGameConfig;
            if (!config.VoiceOff) voice = sound.PlayVoiceWithVolume(id, config.VoiceVolume / 100f);
        }

        private void SpeakYunYun(string id)
        {
            Speak(id);
            if (voice == null) return;
            React("FUWAFUWA", 2.4f);
            mouth.Set("YUNYUN_Cam_Char_Fuwafuwa_LipSync", voice);
            actor.Play(mouth.DefaultPath);
        }

        private void CameraReaction(bool success, bool speak)
        {
            if (!webcam) return;
            webcam.SetHand(success ? "Qchan_Cam_Hand_Typing" : "Qchan_Cam_Hand_Stick");
            webcam.SetBody(success ? QChanWebCameraBodyType.Qchan_Cam_Char_Happy : QChanWebCameraBodyType.Qchan_Cam_Char_Stunned);
            if (!speak) return;
            Speak(success ? "SYSTEM_Q-0330" : "SYSTEM_Q-0420");
            if (voice != null)
                webcam.DoLipSync(success ? QChanWebCameraLipSyncType.Qchan_Cam_Char_LipSync_positive :
                    QChanWebCameraLipSyncType.Qchan_Cam_Char_LipSync_negative, voice);
        }

        private void Signal(float strength)
        {
            ResetSignal();
            var effects = host.PostEffect;
            if (effects == null || effects.Disable) return;
            glitch = effects.PushGlitch(strength);
            noise = effects.PushNoiceFactor(.16f);
            signalUntil = Time.unscaledTime + .16f;
        }

        private void ResetSignal()
        {
            glitch?.Dispose();
            noise?.Dispose();
            glitch = noise = null;
        }

        private void StopPresentation()
        {
            StopVoice();
            ResetSignal();
            reactionUntil = 0;
            storyPrinter = null;
            beat = 0;
        }

        private void UpdatePresentation()
        {
            if (glitch != null && Time.unscaledTime >= signalUntil) ResetSignal();
            if (storyPrinter) storyPrinter.OnUpdate(storyClock);
        }
    }
}
