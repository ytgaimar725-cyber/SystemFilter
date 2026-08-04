using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace SystemFilter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            
            // Runs silently as a background system tray application
            Application.Run(new SystemFilterDaemonContext());
        }
    }

    public class SystemFilterDaemonContext : ApplicationContext
    {
        private NotifyIcon trayIcon;
        private Thread backgroundWorkerThread;
        private bool isRunning = true;

        public SystemFilterDaemonContext()
        {
            // Initialize System Tray Icon
            trayIcon = new NotifyIcon()
            {
                Icon = SystemIcons.Shield, 
                ContextMenuStrip = new ContextMenuStrip(),
                Visible = true,
                Text = "SystemFilter: Active"
            };

            // Build Tray Context Menu
            trayIcon.ContextMenuStrip.Items.Add("SystemFilter - Protecting", null, (s, e) => { }).Enabled = false;
            trayIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());
            trayIcon.ContextMenuStrip.Items.Add("Exit", null, Exit);

            // Start the background monitoring worker thread
            backgroundWorkerThread = new Thread(RunBackgroundFilteringLoop)
            {
                IsBackground = true
            };
            backgroundWorkerThread.Start();
        }

        private void RunBackgroundFilteringLoop()
        {
            // This loop runs continuously in the background.
            // You can implement local proxy hooks, screen/image scraping coordination, 
            // or API communication here.
            while (isRunning)
            {
                // Background scan cycle placeholder
                Thread.Sleep(5000); 
            }
        }

        private void Exit(object sender, EventArgs e)
        {
            isRunning = false;
            trayIcon.Visible = false;
            Application.Exit();
        }
    }
}
