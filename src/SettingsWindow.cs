using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Leia
{
    internal sealed class SettingsWindow : Form
    {
        private readonly ComboBox profile, size, intensity, monitor, theme;
        private readonly NumericUpDown speed, rate;
        private readonly CheckBox sound, autorun, workPause, fullscreen;
        private readonly string[] monitors;
        private readonly Bitmap portrait;
        private readonly Label state, mood, uptime;
        private readonly Settings draft;
        private readonly Func<Settings,bool> apply;
        private readonly TabControl tabs;
        private readonly bool preview;
        private readonly Label title;
        private Font bodyFont, headingFont;
        private Color themeBack, themeAccent, themeForeground;

        public SettingsWindow(Settings settings, string assets, Icon icon, Func<Settings,bool> save,
            System.Action pause, System.Action toggleHidden, System.Action quit, bool testPreview = false)
        {
            preview = testPreview;
            draft = settings.Copy();
            apply = save;
            Text = "Leia · Desktop Companion";
            Icon = icon;
            bodyFont = new Font("Segoe UI",13f,FontStyle.Regular,GraphicsUnit.Pixel);
            Font = bodyFont;
            StartPosition = preview ? FormStartPosition.Manual : FormStartPosition.CenterScreen;
            if (preview)
            {
                Location = new Point(Screen.PrimaryScreen.Bounds.Left+40,Screen.PrimaryScreen.Bounds.Top+40);
                TopMost = true;
            }
            ClientSize = new Size(452,459);
            MinimumSize = new Size(458,488);
            MaximizeBox = false;
            ShowInTaskbar = !preview;
            tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14,6) };
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.DrawItem += DrawTab;
            var config = new TabPage("Impostazioni");
            var about = new TabPage("About Leia");
            tabs.TabPages.Add(config);
            tabs.TabPages.Add(about);
            Controls.Add(tabs);

            var list = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(18,12,18,8), ColumnCount = 2 };
            list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,51));
            list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,49));
            config.Controls.Add(list);
            profile = Combo(new[] { "Zen","Balanced","Playful","Chaos" },settings.Profile);
            size = Combo(new[] { "Piccola","Media","Grande" },settings.Size);
            speed = Number(45,160,settings.Speed);
            rate = Number(85,105,settings.AnimationRate);
            intensity = Combo(new[] { "Spente","Bassa","Media","Alta" },null);
            intensity.SelectedIndex = settings.Intensity;
            theme = Combo(new[] { "Sistema","Chiaro","Scuro" },settings.Theme);
            theme.SelectedIndexChanged += delegate { SetTheme(tabs,theme.Text); };
            var screens = Screen.AllScreens;
            var names = new string[screens.Length+1];
            monitors = new string[screens.Length+1];
            monitors[0] = "";
            names[0] = "Principale";
            for (int i = 0; i < screens.Length; i++)
            {
                var screen = screens[i];
                monitors[i+1] = screen.DeviceName;
                names[i+1] = string.Format("{0} · {1}×{2}",screen.DeviceName.Replace(@"\\.\DISPLAY","Monitor "),
                    screen.Bounds.Width,screen.Bounds.Height);
            }
            monitor = Combo(names,null);
            monitor.SelectedIndex = Math.Max(0,Array.IndexOf(monitors,settings.Monitor));
            Row(list,"Profilo",profile);
            Row(list,"Dimensione",size);
            Row(list,"Velocità (%)",speed);
            Row(list,"Frequenza animazioni (%)",rate);
            Row(list,"Interazioni",intensity);
            Row(list,"Monitor",monitor);
            Row(list,"Tema",theme);
            sound = Check(list,"Riproduci fusa e miagolii",settings.Sounds);
            autorun = Check(list,"Avvia con Windows",settings.Autostart);
            workPause = Check(list,"Sospendi durante il lavoro",settings.WorkPause);
            fullscreen = Check(list,"Sospendi a schermo intero",settings.PauseFullScreen);
            var commands = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0,8,0,0) };
            Button pauseButton = Button("Pausa / riprendi",pause);
            Button hideButton = Button("Mostra / nascondi",toggleHidden);
            Button exitButton = Button("Esci",quit);
            commands.Controls.AddRange(new Control[] { pauseButton,hideButton,exitButton });
            WholeRow(list,commands);
            Button saveButton = Button("Applica",Save);
            saveButton.Anchor = AnchorStyles.Right;
            var footer = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(12,6,16,8) };
            footer.Controls.Add(saveButton,0,0);
            config.Controls.Add(footer);
            AcceptButton = saveButton;

            portrait = new Bitmap(Path.Combine(assets,"ritratto.png"));
            var profileView = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(28,20,28,12), ColumnCount = 2, AutoScroll = true };
            profileView.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,47));
            profileView.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,53));
            about.Controls.Add(profileView);
            var graphic = new Portrait( portrait ) { Width = 172, Height = 147, Anchor = AnchorStyles.None };
            WholeRow(profileView,graphic);
            title = new Label { Text = "Leia", AutoSize = true, Anchor = AnchorStyles.None, Margin = new Padding(0,0,0,12) };
            WholeRow(profileView,title);
            state = new Label { AutoSize = true }; Row(profileView,"Stato",state);
            mood = new Label { AutoSize = true }; Row(profileView,"Umore",mood);
            uptime = new Label { AutoSize = true }; Row(profileView,"Tempo sul desktop",uptime);
            profileView.RowCount++;
            profileView.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            SetTheme(tabs,settings.Theme);
            AutoScaleDimensions = new SizeF(96,96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Load += delegate { SetFonts(); };
            DpiChanged += delegate { BeginInvoke((System.Action)SetFonts); };
        }

        private void SetFonts()
        {
            if (IsDisposed) return;
            float scale = DeviceDpi/96f;
            var oldBody = bodyFont;
            var oldHeading = headingFont;
            bodyFont = new Font("Segoe UI",13f*scale,FontStyle.Regular,GraphicsUnit.Pixel);
            headingFont = new Font(bodyFont.FontFamily,25f*scale,FontStyle.Bold,GraphicsUnit.Pixel);
            Font = bodyFont;
            title.Font = headingFont;
            tabs.Invalidate();
            if (oldBody != null) oldBody.Dispose();
            if (oldHeading != null) oldHeading.Dispose();
        }

        private sealed class Portrait : Control
        {
            private readonly Bitmap bitmap;
            public Portrait(Bitmap bitmap) { this.bitmap = bitmap; DoubleBuffered = true; AccessibleName = "Ritratto pixel art di Leia"; }
            protected override void OnPaint(PaintEventArgs e)
            {
                var bounds = ClientRectangle;
                int inset = 12;
                float scale = Math.Min((bounds.Width-inset*2)/(float)bitmap.Width,(bounds.Height-inset*2)/(float)bitmap.Height);
                if (scale <= 0) return;
                int w = (int)(bitmap.Width*scale), h = (int)(bitmap.Height*scale);
                e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
                e.Graphics.DrawImage(bitmap,new Rectangle((bounds.Width-w)/2,(bounds.Height-h)/2,w,h),
                    new Rectangle(Point.Empty,bitmap.Size),GraphicsUnit.Pixel);
            }
        }

        private static ComboBox Combo(string[] choices, string selected)
        {
            var control = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            control.Items.AddRange(choices);
            control.SelectedIndex = Math.Max(0,Array.IndexOf(choices,selected));
            return control;
        }

        private static NumericUpDown Number(int min, int max, int value)
        {
            var control = new NumericUpDown { Minimum = min, Maximum = max, Value = value, Increment = 5 };
            control.AccessibleDescription = "Percentuale";
            return control;
        }

        private static Button Button(string text, System.Action callback)
        {
            var b = new Button { Text = text, AutoSize = true, Padding = new Padding(5,1,5,1), FlatStyle = FlatStyle.Flat };
            b.Click += delegate { callback(); };
            return b;
        }

        private static void Row(TableLayoutPanel p, string label, Control field)
        {
            int row = p.RowCount++;
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0,4,0,4) },0,row);
            field.Anchor = field is Label ? AnchorStyles.Left : AnchorStyles.Left | AnchorStyles.Right;
            field.AccessibleName = label;
            p.Controls.Add(field,1,row);
        }

        private static void WholeRow(TableLayoutPanel p, Control field)
        {
            int row = p.RowCount++;
            p.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            p.Controls.Add(field,0,row);
            p.SetColumnSpan(field,2);
        }

        private static CheckBox Check(TableLayoutPanel p, string text, bool initial)
        {
            var check = new CheckBox { Text = text, AutoSize = true, Checked = initial, Margin = new Padding(0,3,0,1) };
            WholeRow(p,check);
            return check;
        }

        private void Save()
        {
            ValidateChildren();
            draft.Profile = profile.Text;
            draft.Size = size.Text;
            draft.Speed = (int)speed.Value;
            draft.AnimationRate = (int)rate.Value;
            draft.Intensity = intensity.SelectedIndex;
            draft.Monitor = monitors[monitor.SelectedIndex];
            draft.Theme = theme.Text;
            draft.Sounds = sound.Checked;
            draft.Autostart = autorun.Checked;
            draft.WorkPause = workPause.Checked;
            draft.PauseFullScreen = fullscreen.Checked;
            if (apply(draft.Copy())) Close();
        }

        private void SetTheme(Control root, string value)
        {
            bool dark = value == "Scuro" || (value == "Sistema" &&
                object.Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme",1),0));
            if (SystemInformation.HighContrast)
            {
                themeBack = SystemColors.Window;
                themeForeground = SystemColors.WindowText;
                themeAccent = SystemColors.Control;
            }
            else
            {
                themeBack = dark ? Color.FromArgb(36,31,29) : Color.FromArgb(249,245,236);
                themeForeground = dark ? Color.FromArgb(246,236,219) : Color.FromArgb(59,42,30);
                themeAccent = dark ? Color.FromArgb(62,67,48) : Color.FromArgb(226,232,207);
            }
            ApplyColors(root,themeBack,themeForeground,themeAccent);
            root.Invalidate();
        }

        private void DrawTab(object sender, DrawItemEventArgs e)
        {
            using (var brush = new SolidBrush(tabs.SelectedIndex == e.Index ? themeAccent : themeBack))
                e.Graphics.FillRectangle(brush,e.Bounds);
            TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,Font,e.Bounds,themeForeground,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        private static void ApplyColors(Control c, Color background, Color foreground, Color accent)
        {
            c.BackColor = c is Button || c is ComboBox || c is NumericUpDown || c is Portrait ? accent : background;
            c.ForeColor = foreground;
            foreach (Control child in c.Controls) ApplyColors(child,background,foreground,accent);
        }

        public void Status(string current, string currentMood, double seconds)
        {
            state.Text = current;
            mood.Text = currentMood;
            var total = TimeSpan.FromSeconds(seconds);
            uptime.Text = string.Format("{0} h {1:00} min",Math.Floor(total.TotalHours),total.Minutes);
        }

        public void ShowAbout() { tabs.SelectedIndex = 1; }
        protected override bool ShowWithoutActivation { get { return preview; } }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                portrait.Dispose();
                if (bodyFont != null) bodyFont.Dispose();
                if (headingFont != null) headingFont.Dispose();
            }
        }
    }
}
