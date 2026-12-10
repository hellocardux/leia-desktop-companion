using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Leia
{
    internal sealed class Benchmark
    {
        private readonly string file;
        private readonly int seconds, cores = Environment.ProcessorCount;
        private readonly Process process = Process.GetCurrentProcess();
        private readonly BehaviorEngine behavior;
        private readonly AnimationEngine animation;
        private readonly SpriteRenderer renderer;
        private readonly StringBuilder result = new StringBuilder();
        private static readonly string[] phases = { "Riposo animato", "Camminata e corsa", "Sonno", "Nascosta" };
        private int index = -1, oldFrames, peakGdi;
        private double started, cpu, sampleAt;
        private long peakRss, peakPrivate;

        public Benchmark(string file, int total, BehaviorEngine behavior, SpriteRenderer renderer, AnimationEngine animation)
        {
            this.file = file;
            seconds = total;
            this.behavior = behavior;
            this.animation = animation;
            this.renderer = renderer;
            result.AppendLine(Environment.OSVersion.VersionString+" | x64="+Environment.Is64BitProcess+" | Processori logici="+cores);
            result.AppendLine("Fase | secondi | CPU sul totale (%) | CPU equivalente a un core (%) | Picco working set MiB | Picco memoria privata MiB | Picco GDI | Upload frame");
        }

        public bool Tick(double time, DesktopSurface surface, Settings settings)
        {
            if (time < 2) return false;
            int current = Math.Min(4,(int)((time-2)/(seconds/4.0)));
            if (current != index)
            {
                if (index >= 0)
                {
                    Sample();
                    double elapsed = time-started;
                    double used = (process.TotalProcessorTime.TotalSeconds-cpu)*100/elapsed;
                    result.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0} | {1:F1} | {2:F3} | {3:F2} | {4:F1} | {5:F1} | {6} | {7}",
                        phases[index],elapsed,used/cores,used,peakRss/1048576d,peakPrivate/1048576d,peakGdi,renderer.Updates-oldFrames));
                }
                if (current == 4)
                {
                    result.AppendLine("Monitor "+surface.Device+" | "+surface.Screen+" | DPI "+(96*surface.Dpi)+" | Taskbar "+surface.Taskbar);
                    File.WriteAllText(file,result.ToString(),Encoding.UTF8);
                    process.Dispose();
                    return true;
                }
                index = current;
                started = time;
                cpu = process.TotalProcessorTime.TotalSeconds;
                oldFrames = renderer.Updates;
                peakRss = peakPrivate = 0;
                peakGdi = 0;
                settings.Hidden = index == 3;
                behavior.Begin(Action.Idle);
                if (index == 1) behavior.Begin(Action.Walk);
                if (index == 2) { behavior.Begin(Action.SleepIn); behavior.Begin(Action.Sleep); }
            }
            if (time >= sampleAt) { Sample(); sampleAt = time+1; }
            return false;
        }

        public void Animate(double dt, Settings settings)
        {
            if (index == 1)
            {
                if (behavior.State == Action.Idle)
                    behavior.Begin((behavior.X % 3 < 1) ? Action.Run : Action.Walk);
                behavior.Tick(dt,settings);
            }
            else animation.Advance(dt*1000);
        }

        private void Sample()
        {
            process.Refresh();
            peakRss = Math.Max(peakRss,process.WorkingSet64);
            peakPrivate = Math.Max(peakPrivate,process.PrivateMemorySize64);
            peakGdi = Math.Max(peakGdi,(int)Native.GetGuiResources(process.Handle,0));
        }
    }

    internal static class Diagnostics
    {
        private sealed class FullscreenProbe : Form
        {
            public FullscreenProbe(Rectangle bounds)
            {
                FormBorderStyle = FormBorderStyle.None;
                StartPosition = FormStartPosition.Manual;
                Bounds = bounds;
                ShowInTaskbar = false;
                Opacity = 0;
            }
            protected override bool ShowWithoutActivation { get { return true; } }
        }
        private static void Check(bool success, string label, IList<string> results)
        {
            if (!success) throw new InvalidOperationException(label);
            results.Add("OK  "+label);
        }

        public static int Run(string root, string report, bool headless)
        {
            var results = new List<string>();
            try
            {
                var assets = Path.Combine(root,"Assets");
                var anim = new AnimationEngine(assets);
                Check(anim.Data.cels.Count == 73 && anim.Data.animations.Count == 26,"73 cels e 26 animazioni con metadati validi",results);
                anim.Play("jump");
                anim.Advance(2000);
                Check(anim.Finished && anim.Progress == 1,"Completamento sequenza non ciclica",results);
                anim.Play("walk");
                anim.Advance(5000);
                Check(!anim.Finished && anim.Progress < 1,"Ripetizione sequenza ciclica",results);
                var rng = new Random(14);
                var cat = new BehaviorEngine(anim,rng);
                var fakeRail = new Rectangle(-1700,800,1280,1);
                cat.Place(fakeRail,1.25f,true);
                var settings = new Settings();
                var states = new HashSet<Action>();
                bool bounded = true;
                bool both = false;
                bool wentLeft = false, wentRight = false;
                for (int i = 0; i < 180000; i++)
                {
                    double before = cat.X;
                    cat.Tick(.055,settings);
                    states.Add(cat.State);
                    bounded &= cat.X >= fakeRail.Left && cat.X < fakeRail.Right;
                    wentLeft |= cat.X < before-.5;
                    wentRight |= cat.X > before+.5;
                    both |= wentLeft && wentRight;
                }
                Check(states.Contains(Action.Sleep) && states.Contains(Action.Wake) && states.Contains(Action.Stretch) &&
                    states.Contains(Action.Walk) &&
                    states.Contains(Action.Zoomies) && states.Contains(Action.Butterfly) && states.Count >= 20,
                    "FSM simulata per 2 h 45 min, cicli sonno e risveglio, comportamenti rari ("+states.Count+" stati)",results);
                Check(bounded && both,"Movimento bidirezionale e limiti su monitor a coordinate negative",results);
                cat.Drag(-9999);
                Check(cat.X == fakeRail.Left && cat.State == Action.Idle,"Riposizionamento limitato alla taskbar",results);
                cat.Contact(false,true,3);
                Check(cat.State == Action.Annoyed,"Reazione a contatti rapidi",results);
                for (int i = 0; i < 35; i++) cat.Tick(.04,settings);
                Check(cat.State == Action.Walk,"Allontanamento dopo il fastidio",results);
                cat.Begin(Action.Idle);
                cat.Contact(true,false,3);
                Check(cat.State == Action.Play || cat.State == Action.Jump,"Contatto doppio sceglie gioco o salto",results);
                Check(states.Contains(Action.Party), "Festa occasionale tra le azioni rare", results);

                string path = Path.Combine(Path.GetDirectoryName(report),"diagnostic-settings-"+Process.GetCurrentProcess().Id);
                var store = new SettingsManager(path);
                settings.Theme = "Scuro"; settings.Speed = 140; settings.Autostart = true;
                store.Save(settings);
                settings.Size = "Grande";
                store.Save(settings);
                var restored = store.Read(false);
                File.WriteAllText(Path.Combine(path,"settings.json"),"{ corrotto");
                var backup = store.Read(false);
                Check(restored.Theme == "Scuro" && restored.Speed == 140 && restored.Size == "Grande" &&
                    backup.Size == "Media","Configurazione JSON, sostituzione atomica e recupero copia",results);

                if (headless)
                {
                    File.WriteAllLines(report,results,Encoding.UTF8);
                    return 0;
                }

                var desktop = TaskbarDetector.Read("",80,100);
                Check(desktop.Rail.Width > 0 && desktop.Rail.Top <= desktop.Screen.Bottom && desktop.Dpi >= 1,
                    "Rilevamento superficie Windows ("+desktop.Screen+", taskbar "+desktop.Taskbar+", DPI "+96*desktop.Dpi+")",results);
                if (desktop.HasTaskbar && desktop.Edge == 3 && !desktop.AutoHide)
                    Check(desktop.Rail.Top == desktop.Taskbar.Top,"Punto di appoggio sul bordo superiore effettivo",results);
                using (var renderer = new SpriteRenderer(assets,anim))
                {
                    var foreground = Native.GetForegroundWindow();
                    anim.Play("idle");
                    int x = desktop.Rail.Left+desktop.Rail.Width/2;
                    renderer.Present(x,desktop.Rail.Top,1,80,desktop.Dpi,false,null);
                    Application.DoEvents();
                    Thread.Sleep(150);
                    Native.Rect rect;
                    Check(Native.GetWindowRect(renderer.Pet.Handle,out rect) && Native.IsWindowVisible(renderer.Pet.Handle),
                        "Overlay Win32 per-pixel creato e visibile",results);
                    Check(Native.GetForegroundWindow() == foreground,"L'overlay non acquisisce il focus quando appare",results);
                    var opaque = new Native.Pt(x-12,desktop.Rail.Top-18);
                    var transparent = new Native.Pt(rect.Left+2,rect.Top+2);
                    Check(Native.WindowFromPoint(transparent) != renderer.Pet.Handle &&
                        Native.WindowFromPoint(opaque) == renderer.Pet.Handle,"Hit test Windows su sagoma e angolo trasparente",results);
                    int frames = renderer.Updates;
                    renderer.Present(x+10,desktop.Rail.Top,1,80,desktop.Dpi,false,null);
                    Check(renderer.Updates == frames,"Movimento senza ricomporre il bitmap",results);
                    renderer.Present(x,desktop.Rail.Top,1,112,desktop.Dpi,true,
                        new PointF(x+95,desktop.Rail.Top-100));
                    Check(renderer.Updates == frames+1,"Ridimensionamento, cappellino e farfalla",results);
                    renderer.Hide();
                    Check(!Native.IsWindowVisible(renderer.Pet.Handle),"Sospensione dell'overlay",results);
                    using (var process = Process.GetCurrentProcess())
                    {
                        uint objects = Native.GetGuiResources(process.Handle,0);
                        int beforeStress = renderer.Updates;
                        for (int i = 0; i < 500; i++)
                        {
                            float scale = i%2 == 0 ? 1f : 2.25f;
                            renderer.Present(desktop.Screen.Left-1500,desktop.Rail.Top,
                                i%4 < 2 ? 1 : -1,80,scale,false,null);
                            if (i%10 == 0) renderer.Hide();
                        }
                        renderer.Hide();
                        Check(renderer.Updates == beforeStress+500 &&
                            Native.GetGuiResources(process.Handle,0) <= objects+2,
                            "500 ricomposizioni e cambi DPI simulati con conteggio GDI stabile",results);
                    }
                }
                using (var probe = new FullscreenProbe(desktop.Screen))
                {
                    probe.Show();
                    Application.DoEvents();
                    Check(TaskbarDetector.WindowCovers(desktop.Screen,probe.Handle),"Rilevamento popup Win32 a schermo intero",results);
                    probe.Bounds = new Rectangle(desktop.Screen.Location,new Size(420,300));
                    Application.DoEvents();
                    Check(!TaskbarDetector.WindowCovers(desktop.Screen,probe.Handle),"Finestra ordinaria esclusa dal rilevamento a schermo intero",results);
                }

                using (var icon = new Icon(Path.Combine(assets,"leia.ico")))
                using (var window = new SettingsWindow(settings,assets,icon,delegate { return true; },delegate {},delegate {},delegate {},true))
                {
                    window.Status("Si stiracchia","Tranquilla",5810);
                    window.Show();
                    Application.DoEvents();
                    SavePreview(window,Path.Combine(Path.GetDirectoryName(report),"impostazioni-test.png"));
                    window.ShowAbout();
                    Application.DoEvents();
                    SavePreview(window,Path.Combine(Path.GetDirectoryName(report),"about-test.png"));
                    Check(window.Controls.Count == 1,"Costruzione finestra impostazioni, tema scuro e scheda About ("+
                        window.DeviceDpi+" DPI; font "+window.Font.Size+" "+window.Font.Unit+")",results);
                }
                Check(Native.AreDpiAwarenessContextsEqual(Native.GetThreadDpiAwarenessContext(),new IntPtr(-4)),
                    "Processo Per-Monitor DPI Awareness V2",results);
                results.Add("Processo x64: "+Environment.Is64BitProcess+" | Windows: "+Environment.OSVersion.Version+" | Monitor: "+Screen.AllScreens.Length);
                File.WriteAllLines(report,results,Encoding.UTF8);
                return 0;
            }
            catch (Exception ex)
            {
                results.Add("ERRORE  "+ex);
                File.WriteAllLines(report,results,Encoding.UTF8);
                return 1;
            }
        }

        private static void SavePreview(Control window,string path)
        {
            window.PerformLayout();
            window.Refresh();
            Application.DoEvents();
            Thread.Sleep(150);
            Size bounds = window.ClientSize;
            using (var image = new Bitmap(bounds.Width,bounds.Height))
            using (var canvas = Graphics.FromImage(image))
            {
                canvas.CopyFromScreen(window.PointToScreen(Point.Empty),Point.Empty,bounds);
                image.Save(path,ImageFormat.Png);
            }
        }
    }
}
