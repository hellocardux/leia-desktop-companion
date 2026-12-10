using System;
using System.Drawing;

namespace Leia
{
    internal enum Action
    {
        Idle, Walk, Run, Sit, Seated, Stand, SleepIn, Sleep, Wake, Yawn, Stretch,
        Groom, Play, Jump, Pounce, Curious, Watch, Affection, Annoyed,
        Tail, Knead, BellyIn, Belly, Butterfly, Zoomies, Meow, Party, Rise, Settle
    }

    internal sealed class BehaviorEngine
    {
        private readonly Random rng;
        private readonly AnimationEngine animation;
        private static readonly Action[] ordinary =
            { Action.Idle, Action.Walk, Action.SleepIn, Action.Sit, Action.Groom, Action.Play, Action.Stretch, Action.Run, Action.Jump };
        private static readonly double[] baseline = { 25, 20, 20, 10, 8, 6, 5, 3, 3 };
        private static readonly Action[] rarities =
            { Action.Zoomies, Action.Meow, Action.Tail, Action.Knead, Action.Butterfly, Action.Party };
        private static readonly string[] labels = {
            "A pagnotta", "In cammino", "Corre", "Si siede", "Osserva", "Si alza", "Si accuccia",
            "Dorme", "Si sveglia", "Sbadiglia", "Si stiracchia", "Si pulisce", "Gioca", "Salta",
            "Fa un agguato", "È incuriosita", "Segue il puntatore", "Fa le fusa", "È infastidita",
            "Insegue la coda", "Fa la pasta", "Si rotola", "Dorme a pancia in su",
            "Insegue una farfalla", "Fa gli zoomies", "Miagola", "Fa festa",
            "Si alza", "Si accomoda"
        };
        private double time, until, velocity, speed, target, rareAfter = 60, cursorAfter, turnAfter, requestAfter;
        private double energy = .70, curiosity = .55, playfulness = .50, sleepiness = .34, attention = .26;
        private int? facingOverride;
        private Action? next;
        private Rectangle rail;
        private float dpi = 1;
        private double maxTravel;
        private double butterflyOffset;
        public event System.Action<Action> Changed;
        public Action State { get; private set; }
        public double X { get; private set; }
        public int Facing { get; private set; }
        public string Description { get { return labels[(int)State]; } }
        public bool Asleep { get { return State == Action.Sleep || State == Action.Belly; } }
        public bool InMotion { get { return IsTravel(State) || Math.Abs(velocity) > .3 || State == Action.Butterfly; } }
        public bool InputLocked { get { return State == Action.Jump || State == Action.Pounce || State == Action.Party; } }
        public bool HasButterfly { get { return State == Action.Butterfly; } }
        public PointF Butterfly { get { return new PointF((float)ClampX(X + butterflyOffset + Math.Sin(time*4)*16*dpi), (float)(rail.Top-(64+Math.Sin(time*7)*12)*dpi)); } }
        public string Mood { get {
            if (State == Action.Annoyed) return "Infastidita";
            if (Asleep || sleepiness > .76) return "Sonnacchiosa";
            if (State == Action.Affection) return "Affettuosa";
            if (playfulness > .65 || State == Action.Play || State == Action.Zoomies) return "Giocherellona";
            if (State == Action.Curious || State == Action.Watch || curiosity > .72) return "Curiosa";
            return "Tranquilla";
        } }

        public BehaviorEngine(AnimationEngine animation, Random random)
        {
            this.animation = animation;
            rng = random;
            Facing = 1;
            Begin(Action.Idle);
        }

        public void Place(Rectangle surface, float dpiScale, bool newMonitor)
        {
            double ratio = rail.Width <= 1 ? .33 : Clip01((X - rail.Left) / (rail.Width - 1));
            rail = surface;
            dpi = dpiScale;
            if (newMonitor) velocity = 0;
            X = ClampX(newMonitor ? rail.Left + rail.Width * ratio : X);
            target = ClampX(target);
        }

        public void Drag(double x)
        {
            if (State != Action.Idle) Begin(Action.Idle);
            velocity = 0;
            X = ClampX(x);
            until = time + 2.4;
        }

        public void Contact(bool doubleClick, bool annoyed, int intensity)
        {
            if (intensity == 0 || (InputLocked && !annoyed)) return;
            if (annoyed)
            {
                attention = .08;
                Begin(Action.Annoyed);
                return;
            }
            if (time < requestAfter || (!doubleClick && rng.NextDouble() < (intensity == 1 ? .21 : .08))) return;
            requestAfter = time + .35;
            attention = Math.Max(.05, attention - .22);
            Action response = doubleClick ? (rng.NextDouble() < .48 ? Action.Jump : Action.Play) : Action.Affection;
            if (Asleep || State == Action.SleepIn) { Begin(Action.Wake); next = response; }
            else if (State == Action.Seated) { Begin(Action.Stand); next = response; }
            else Begin(response);
        }

        public void Cursor(Point cursor, double pointerSpeed, int intensity, string profile)
        {
            if (intensity == 0) return;
            if ((State == Action.Watch || State == Action.Curious) && time >= turnAfter &&
                Math.Abs(cursor.X-X) > 24*dpi && Math.Abs(cursor.X-X) < 160*dpi)
            {
                Facing = cursor.X > X ? 1 : -1;
                turnAfter = time+.35;
            }
            if (time < cursorAfter || InputLocked || Asleep || State == Action.SleepIn ||
                State == Action.Annoyed || State == Action.Affection || State == Action.Wake ||
                State == Action.Watch || State == Action.Curious || IsTravel(State)) return;
            if (Math.Abs(X-cursor.X) > 160*dpi || cursor.Y < rail.Top-150*dpi || cursor.Y > rail.Top+35*dpi) return;
            cursorAfter = time + (profile == "Playful" || profile == "Chaos" ? Range(6,13) : Range(11,23));
            if (rng.NextDouble() > .15*intensity + .20*curiosity) return;
            facingOverride = cursor.X >= X ? 1 : -1;
            if (pointerSpeed / dpi > 420 && intensity >= 2 && rng.NextDouble() < .18+.24*playfulness)
                Begin(rng.NextDouble() < .42 ? Action.Pounce : Action.Play);
            else Begin(pointerSpeed < 70*dpi ? Action.Curious : Action.Watch);
        }

        public void Tick(double dt, Settings settings)
        {
            time += dt;
            energy = Clip01(energy + dt * (Asleep ? .010 : InMotion ? -.011 : .0016));
            sleepiness = Clip01(sleepiness + dt * (Asleep ? -.01 : InMotion ? .0053 : .0016));
            attention = Clip01(attention + dt * (Asleep ? .0003 : .0015));
            curiosity = Clip01(curiosity + dt * (State == Action.Watch ? -.018 : .0018));
            playfulness = Clip01(playfulness + dt * (State == Action.Play || State == Action.Butterfly ? -.020 : .0021));
            double rate = settings.AnimationRate / 100.0;
            if (IsTravel(State) || State == Action.Butterfly)
                rate = Math.Min(1.05,Math.Max(.84,rate*speed));
            animation.Advance(dt*1000 * rate);
            Move(dt, settings);

            if (animation.Finished || time >= until)
                Finish(settings.Profile);
        }

        private void Move(double dt, Settings settings)
        {
            double desired = 0;
            double motionScale = settings.Speed / 100.0 * dpi;
            if (State == Action.Butterfly)
            {
                target = ClampX(X + butterflyOffset);
                double gap = target - X;
                if (Math.Abs(gap) > 8*dpi && time >= turnAfter)
                    Facing = gap > 0 ? 1 : -1;
                if (Math.Abs(gap) < 15*dpi && time >= turnAfter)
                {
                    butterflyOffset = -butterflyOffset;
                    turnAfter = time + .55;
                }
                if (Math.Sign(gap) == Facing) desired = Facing * 97 * motionScale * speed;
            }
            else if (State == Action.Jump || State == Action.Pounce)
            {
                double part = animation.Progress;
                if (part > .27 && part < .82) desired = Facing * 124 * motionScale * speed;
            }
            else if (IsTravel(State))
            {
                double remaining = Math.Abs(target-X);
                if (Math.Sign(target-X) == Facing)
                {
                    double pace = State == Action.Walk ? 69 : State == Action.Run ? 169 : 252;
                    desired = Facing * Math.Min(pace * motionScale * speed, remaining * 6);
                }
                if (remaining <= 4*dpi && (State == Action.Zoomies || State == Action.Run) &&
                    time >= turnAfter && time + .7 < until)
                {
                    Facing = -Facing;
                    target = Facing > 0 ? rail.Right-1 : rail.Left;
                    turnAfter = time + .65;
                }
                else if (remaining <= 2*dpi && State == Action.Walk) until = time;
            }
            double step = 610 * dpi * dt;
            velocity += Math.Max(-step, Math.Min(step, desired-velocity));
            double candidate = X + velocity*dt;
            X = ClampX(candidate);
            if (Math.Abs(candidate-X) > .01) velocity = 0;
        }

        private void Finish(string profile)
        {
            switch (State)
            {
                case Action.Sit: Begin(Action.Seated); return;
                case Action.Seated: Begin(Action.Stand); return;
                case Action.SleepIn: Begin(Action.Sleep); return;
                case Action.BellyIn: Begin(Action.Belly); return;
                case Action.Sleep:
                    Begin(rng.NextDouble() < .06 ? Action.BellyIn : Action.Wake);
                    return;
                case Action.Belly: Begin(Action.Wake); return;
                case Action.Wake:
                    if (next.HasValue) { var queued = next.Value; next = null; Begin(queued); }
                    else Begin(Action.Yawn);
                    return;
                case Action.Stand:
                case Action.Rise:
                    if (next.HasValue) { var queued = next.Value; next = null; Begin(queued); }
                    else Begin(Action.Idle);
                    return;
                case Action.Yawn: Begin(Action.Stretch); return;
                case Action.Annoyed: Begin(Action.Walk); return;
                case Action.Play:
                    if (rng.NextDouble() < .15 + .15*sleepiness) { Begin(Action.SleepIn); return; }
                    break;
                case Action.Walk: case Action.Run: case Action.Zoomies: case Action.Jump: case Action.Pounce: case Action.Stretch:
                    Begin(Action.Settle);
                    return;
                case Action.Idle: Select(profile); return;
            }
            Begin(Action.Idle);
        }

        private void Select(string profile)
        {
            if (time > rareAfter && rng.NextDouble() < .055)
            {
                rareAfter = time + Range(80,180);
                Begin(rarities[rng.Next(rarities.Length)]);
                return;
            }
            double[] weights = (double[])baseline.Clone();
            weights[0] *= .8 + .5*attention;
            weights[2] *= .60 + .85*sleepiness + .42*(1-energy);
            weights[5] *= .6 + .8*playfulness + .30*attention;
            weights[7] *= .55 + .67*energy;
            weights[8] *= .55 + .60*energy + .24*curiosity;
            switch (profile)
            {
                case "Zen": weights[0] *= 1.45; weights[2] *= 1.8; weights[5] *= .40; weights[7] *= .26; weights[8] *= .34; break;
                case "Playful": weights[2] *= .63; weights[5] *= 2.45; weights[8] *= 1.85; break;
                case "Chaos": weights[0] *= .73; weights[2] *= .60; weights[5] *= 1.9; weights[7] *= 4.1; weights[8] *= 3.8; break;
            }
            double total = 0;
            foreach (double weight in weights) total += weight;
            double draw = rng.NextDouble()*total;
            for (int i = 0; i < weights.Length; i++)
            {
                draw -= weights[i];
                if (draw > 0 && i < weights.Length-1) continue;
                Action state = ordinary[i] == Action.Jump && rng.NextDouble() < .46 ? Action.Pounce : ordinary[i];
                if (IsTravel(state) || state == Action.Stretch || state == Action.Sit || state == Action.Jump || state == Action.Pounce)
                {
                    if (Math.Abs(ClampX(X+Facing*42*dpi)-X) < 22*dpi) Facing = -Facing;
                    Begin(Action.Rise);
                    next = state;
                }
                else Begin(state);
                return;
            }
        }

        private double Range(double low, double high) { return low + rng.NextDouble()*(high-low); }
        private double ClampX(double x) { return Math.Min(Math.Max(x, rail.Left), Math.Max(rail.Left, rail.Right-1)); }
        private static double Clip01(double x) { return Math.Max(0, Math.Min(1, x)); }
        private static bool IsTravel(Action action) { return action == Action.Walk || action == Action.Run || action == Action.Zoomies; }

        internal void Begin(Action state)
        {
            Action previous = State;
            string clip = ClipName(state);
            if (!animation.Allows(clip) && previous != Action.Wake && previous != Action.SleepIn)
            {
                state = Action.Idle;
                clip = "idle";
            }
            if (state != Action.Wake && state != Action.Stand && state != Action.Rise)
                next = null;
            State = state;
            speed = Range(.88,1.10);
            until = double.PositiveInfinity;
            if (facingOverride.HasValue) { Facing = facingOverride.Value; facingOverride = null; }
            switch (state)
            {
                case Action.Idle: until = time + Range(2.7,9.5); break;
                case Action.Seated: until = time + Range(5,27); break;
                case Action.Sleep: until = time + Range(48,165) * (.8+.6*sleepiness); break;
                case Action.Belly: until = time + Range(16,54); break;
                case Action.Curious: case Action.Watch: until = time + Range(1.7,4.0); break;
                case Action.Butterfly:
                    butterflyOffset = (X < rail.Left+rail.Width/2 ? 1 : -1)*95*dpi;
                    Facing = Math.Sign(butterflyOffset);
                    turnAfter = time + .35;
                    until = time + Range(5.5,8.0);
                    break;
                case Action.Walk: case Action.Run: case Action.Zoomies:
                    if (previous == Action.Annoyed) Facing = -Facing;
                    else if (previous != Action.Rise && rng.NextDouble() < .38) Facing = -Facing;
                    maxTravel = state == Action.Walk ? Range(105,340)*dpi : state == Action.Run ? Range(170,590)*dpi : rail.Width;
                    target = ClampX(X + maxTravel*Facing);
                    if (Math.Abs(target-X) < Math.Min(35*dpi, rail.Width*.3))
                    {
                        Facing = -Facing;
                        target = ClampX(X + maxTravel*Facing);
                    }
                    turnAfter = time + .65;
                    until = time + (state == Action.Zoomies ? Math.Min(16, rail.Width/(170*dpi)+3) : state == Action.Run ? Range(1.1,3.8) : Range(2,7));
                    break;
                case Action.Jump: case Action.Pounce:
                    if (Math.Abs(ClampX(X+Facing*55*dpi)-X) < 24*dpi) Facing = -Facing;
                    break;
            }
            animation.Play(clip);
            if (Changed != null) Changed(state);
        }

        internal static string ClipName(Action state)
        {
            switch (state)
            {
                case Action.Curious: return "watch";
                case Action.Butterfly: return "walk";
                case Action.Zoomies: return "run";
                default:
                    string name = state.ToString();
                    return char.ToLowerInvariant(name[0]) + name.Substring(1);
            }
        }
    }
}
