using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Leia
{
    internal sealed class PetApplication : ApplicationContext
    {
        private readonly string assets;
        private readonly SettingsManager store;
        private readonly AnimationEngine animation;
        private readonly BehaviorEngine behavior;
        private readonly SpriteRenderer renderer;
        private readonly InteractionManager input;
        private readonly AudioManager audio;
        private readonly SystemTrayManager tray;
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Timer timer = new Timer();
        private readonly bool diagnostic;
        private readonly Benchmark benchmark;
        private Settings settings;
        private SettingsWindow settingsWindow;
        private DesktopSurface surface;
        private double previous, refreshAt, saveAt = 30, aboutAt;
        private double pauseUntil;
        private bool visibleLast, enabledLast, exit;
        private string current = "A pagnotta";

        public PetApplication(string basePath, string report, int testSeconds)
        {
            diagnostic = report != null;
            assets = Path.Combine(basePath,"Assets");
            store = new SettingsManager(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LeiaDesktopCompanion"));
            settings = diagnostic ? new Settings { PauseFullScreen = false, Intensity = 0 } : store.Read(true);
            animation = new AnimationEngine(assets);
            behavior = new BehaviorEngine(animation, new Random());
            renderer = new SpriteRenderer(assets,animation);
            audio = new AudioManager(assets);
            tray = new SystemTrayManager(Path.Combine(assets,"leia.ico"),OpenSettings,Pause,
                ToggleWork,ToggleHidden,ExitThread);
            input = new InteractionManager(renderer.Pet,behavior,tray.OpenContext);
            behavior.Changed += delegate(Action state) { audio.Play(state,settings.Sounds); };
            renderer.Pet.DisplayChanged += delegate { refreshAt = 0; };
            benchmark = diagnostic ? new Benchmark(report,testSeconds,behavior,renderer,animation) : null;
            timer.Interval = 40;
            timer.Tick += Tick;
            timer.Start();
        }

        private void Tick(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            double dt = Math.Min(.28,now-previous);
            previous = now;
            if (now >= refreshAt)
            {
                UpdateSurface();
                refreshAt = now + .55;
            }
            if (benchmark != null && benchmark.Tick(now, surface, settings))
            {
                ExitThread();
                return;
            }
            bool fullScreen = settings.PauseFullScreen && surface.FullScreen;
            bool isVisible = !settings.Hidden && !fullScreen && !settings.WorkPause;
            bool paused = now < pauseUntil;
            bool canInteract = isVisible && !paused && !tray.MenuOpen;
            if (!canInteract && enabledLast) input.Cancel();
            bool dragging = input.Tick(dt,settings,surface.Dpi,canInteract);
            enabledLast = canInteract;

            if (isVisible)
            {
                if (!paused && !tray.MenuOpen)
                {
                    if (!dragging && benchmark == null) behavior.Tick(dt,settings);
                    if (benchmark != null) benchmark.Animate(dt,settings);
                    settings.DesktopSeconds += dt;
                }
                bool partyHat = behavior.State == Action.Party;
                renderer.Present(behavior.X,surface.Rail.Top,behavior.Facing,settings.Height(),surface.Dpi,partyHat,
                    behavior.HasButterfly ? (PointF?)behavior.Butterfly : null);
            }
            else if (visibleLast) renderer.Hide();
            if (!isVisible || paused) audio.Stop();
            visibleLast = isVisible;
            current = settings.Hidden ? "Nascosta" : settings.WorkPause ? "In pausa lavoro" :
                fullScreen ? "Sospesa a schermo intero" : paused ? "In pausa" : behavior.Description;
            if (now >= aboutAt)
            {
                tray.Status(paused,settings.WorkPause,settings.Hidden);
                if (settingsWindow != null)
                    settingsWindow.Status(current,behavior.Mood,settings.DesktopSeconds);
                aboutAt = now+1;
            }
            if (!diagnostic && now >= saveAt)
            {
                Persist(false);
                saveAt = now+30;
            }
            timer.Interval = !isVisible ? 220 : paused ? 170 : dragging || behavior.InMotion ? 20 :
                behavior.Asleep && settings.Intensity == 0 ? 240 : behavior.Asleep ? 85 : 46;
        }

        private void UpdateSurface()
        {
            DesktopSurface updated = TaskbarDetector.Read(settings.Monitor,settings.Height(),
                animation.Data.cellWidth/(2.0*animation.Data.nominalHeight));
            if (surface == null || surface.Rail != updated.Rail || surface.Dpi != updated.Dpi || surface.Device != updated.Device)
                behavior.Place(updated.Rail,updated.Dpi,surface == null || surface.Device != updated.Device);
            surface = updated;
        }

        private void OpenSettings(bool about)
        {
            if (settingsWindow == null)
            {
                settingsWindow = new SettingsWindow(settings,assets,tray.AppIcon,ApplySettings,
                    delegate { Pause(clock.Elapsed.TotalSeconds < pauseUntil ? 0 : 15); },ToggleHidden,ExitThread);
                settingsWindow.FormClosed += delegate { settingsWindow = null; };
            }
            settingsWindow.Status(current,behavior.Mood,settings.DesktopSeconds);
            if (about) settingsWindow.ShowAbout();
            settingsWindow.Show();
            if (settingsWindow.WindowState == FormWindowState.Minimized) settingsWindow.WindowState = FormWindowState.Normal;
            settingsWindow.Activate();
        }

        private bool ApplySettings(Settings draft)
        {
            draft.Normalize();
            draft.Hidden = settings.Hidden;
            draft.DesktopSeconds = settings.DesktopSeconds;
            bool autorunChanged = false;
            try
            {
                if (!diagnostic && settings.Autostart != draft.Autostart)
                {
                    SettingsManager.SetAutostart(draft.Autostart);
                    autorunChanged = true;
                }
                if (!diagnostic) store.Save(draft);
            }
            catch (Exception ex)
            {
                if (autorunChanged)
                {
                    try { SettingsManager.SetAutostart(settings.Autostart); }
                    catch (Exception rollback) { ShowSaveError(new AggregateException(ex,rollback)); return false; }
                }
                ShowSaveError(ex);
                return false;
            }
            settings = draft;
            refreshAt = aboutAt = 0;
            if (!settings.Sounds) audio.Stop();
            return true;
        }

        private void Pause(int minutes)
        {
            pauseUntil = minutes == 0 ? 0 : clock.Elapsed.TotalSeconds + minutes*60;
            aboutAt = 0;
        }

        private void ToggleWork() { settings.WorkPause = !settings.WorkPause; aboutAt = 0; Persist(true); }
        private void ToggleHidden() { settings.Hidden = !settings.Hidden; aboutAt = 0; Persist(true); }

        private void Persist(bool showError)
        {
            if (diagnostic) return;
            try { store.Save(settings); }
            catch (IOException ex) { if (showError) ShowSaveError(ex); }
            catch (UnauthorizedAccessException ex) { if (showError) ShowSaveError(ex); }
        }

        private static void ShowSaveError(Exception ex)
        {
            MessageBox.Show("Impossibile salvare le impostazioni.\n"+ex.Message,
                "Leia – Desktop Companion",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }

        protected override void ExitThreadCore()
        {
            if (exit) return;
            exit = true;
            timer.Stop();
            Persist(false);
            if (settingsWindow != null) settingsWindow.Close();
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                input.Cancel();
                renderer.Dispose();
                tray.Dispose();
                audio.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
