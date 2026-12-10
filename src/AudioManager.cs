using System;
using System.IO;
using System.Media;

namespace Leia
{
    internal sealed class AudioManager : IDisposable
    {
        private readonly SoundPlayer purr, meow;
        private SoundPlayer current;
        public AudioManager(string folder)
        {
            purr = new SoundPlayer(Path.Combine(folder,"purr.wav"));
            meow = new SoundPlayer(Path.Combine(folder,"meow.wav"));
        }

        public void Play(Action action, bool enabled)
        {
            if (!enabled) return;
            SoundPlayer player = action == Action.Affection ? purr :
                action == Action.Meow || action == Action.Party ? meow : null;
            if (player == null) return;
            try
            {
                player.Play();
                current = player;
            }
            catch (InvalidOperationException) { }
            catch (TimeoutException) { }
        }

        public void Stop()
        {
            if (current == null) return;
            current.Stop();
            current = null;
        }

        public void Dispose()
        {
            Stop();
            purr.Dispose();
            meow.Dispose();
        }
    }
}
