using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;

namespace Leia
{
    internal sealed class SpriteMetadata
    {
        public int cellWidth { get; set; }
        public int cellHeight { get; set; }
        public int nominalHeight { get; set; }
        public Dictionary<string, int[]> cels { get; set; }
        public Dictionary<string, Clip> animations { get; set; }
    }

    internal sealed class Clip
    {
        public string direction { get; set; }
        public bool loop { get; set; }
        public string[] transitions { get; set; }
        public Cel[] frames { get; set; }
    }

    internal sealed class Cel
    {
        public string cel { get; set; }
        public int[] anchor { get; set; }
        public int durationMs { get; set; }
    }

    internal sealed class AnimationEngine
    {
        private Clip clip;
        private int index;
        private double elapsed;
        public readonly SpriteMetadata Data;
        public string Name { get; private set; }
        public bool Finished { get; private set; }
        public bool FacingRight { get { return clip.direction == "Right"; } }
        public Cel Frame { get { return clip.frames[index]; } }
        public double Progress { get; private set; }
        private int totalMs;
        private int playedMs;

        public AnimationEngine(string folder)
        {
            Data = new JavaScriptSerializer().Deserialize<SpriteMetadata>(
                File.ReadAllText(Path.Combine(folder, "animations.json")));
            Validate();
            Play("idle");
        }

        private void Validate()
        {
            if (Data.cellWidth < 1 || Data.cellHeight < 1 || Data.nominalHeight < 1)
                throw new InvalidDataException("Dimensioni degli sprite non valide.");
            foreach (var item in Data.animations)
            {
                var sequence = item.Value;
                if (sequence.frames.Length == 0 || (sequence.direction != "Left" && sequence.direction != "Right"))
                    throw new InvalidDataException("Animazione non valida: " + item.Key);
                foreach (var cel in sequence.frames)
                    if (!Data.cels.ContainsKey(cel.cel) || cel.durationMs < 1 || cel.anchor.Length != 2 ||
                        cel.anchor[0] < 0 || cel.anchor[0] > Data.cellWidth ||
                        cel.anchor[1] < 0 || cel.anchor[1] > Data.cellHeight)
                        throw new InvalidDataException("Fotogramma non valido: " + cel.cel);
                foreach (var transition in sequence.transitions)
                    if (!Data.animations.ContainsKey(transition))
                        throw new InvalidDataException("Transizione sconosciuta: " + transition);
            }
        }

        public bool Allows(string name)
        {
            return Name == name || Array.IndexOf(clip.transitions, name) >= 0;
        }

        public void Play(string name)
        {
            clip = Data.animations[name];
            Name = name;
            index = 0;
            elapsed = 0;
            playedMs = 0;
            Progress = 0;
            totalMs = 0;
            foreach (var frame in clip.frames) totalMs += frame.durationMs;
            Finished = false;
        }

        public void Advance(double ms)
        {
            if (Finished) return;
            elapsed += ms;
            while (elapsed >= Frame.durationMs)
            {
                elapsed -= Frame.durationMs;
                playedMs += Frame.durationMs;
                if (index + 1 < clip.frames.Length) index++;
                else if (clip.loop) { index = 0; playedMs = 0; }
                else { Finished = true; break; }
            }
            Progress = Finished ? 1 : (playedMs + elapsed) / totalMs;
        }

        public Rectangle Source(Cel frame)
        {
            int[] p = Data.cels[frame.cel];
            return new Rectangle(p[0], p[1], Data.cellWidth, Data.cellHeight);
        }
    }
}
