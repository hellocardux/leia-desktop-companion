using System;
using System.Drawing;
using System.Windows.Forms;

namespace Leia
{
    internal sealed class SystemTrayManager : IDisposable
    {
        private readonly NotifyIcon icon;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem work, visibility, resume;

        public readonly Icon AppIcon;
        public bool MenuOpen { get { return menu.Visible; } }

        public SystemTrayManager(string iconPath, System.Action<bool> open, System.Action<int> pause,
            System.Action pauseWork, System.Action hide, System.Action exit)
        {
            AppIcon = new Icon(iconPath);
            menu = new ContextMenuStrip { ShowImageMargin = false };
            menu.Items.Add("Impostazioni…", null, delegate { open(false); });
            menu.Items.Add("About Leia", null, delegate { open(true); });
            menu.Items.Add(new ToolStripSeparator());
            var duration = new ToolStripMenuItem("Pausa temporanea");
            duration.DropDownItems.Add("5 minuti",null,delegate { pause(5); });
            duration.DropDownItems.Add("15 minuti",null,delegate { pause(15); });
            duration.DropDownItems.Add("60 minuti",null,delegate { pause(60); });
            menu.Items.Add(duration);
            resume = new ToolStripMenuItem("Riprendi",null,delegate { pause(0); });
            menu.Items.Add(resume);
            work = new ToolStripMenuItem("Sospendi durante il lavoro",null,delegate { pauseWork(); });
            menu.Items.Add(work);
            visibility = new ToolStripMenuItem("Nascondi Leia",null,delegate { hide(); });
            menu.Items.Add(visibility);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Esci",null,delegate { exit(); });
            icon = new NotifyIcon { Icon = AppIcon, Text = "Leia – Desktop Companion", ContextMenuStrip = menu, Visible = true };
            icon.MouseDoubleClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) open(false); };
        }

        public void Status(bool paused, bool workPause, bool hidden)
        {
            resume.Visible = paused;
            work.Checked = workPause;
            visibility.Text = hidden ? "Mostra Leia" : "Nascondi Leia";
        }

        public void OpenContext() { menu.Show(Native.Cursor()); }

        public void Dispose()
        {
            icon.Visible = false;
            icon.Dispose();
            menu.Dispose();
            AppIcon.Dispose();
        }
    }
}
