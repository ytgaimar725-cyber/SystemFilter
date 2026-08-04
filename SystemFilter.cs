using System;
using System.Drawing;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using Titanium.Web.Proxy;
using Titanium.Web.Proxy.EventArguments;
using Titanium.Web.Proxy.Models;

namespace SystemFilter
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SystemFilterDaemonContext());
        }
    }

    public class SystemFilterDaemonContext : ApplicationContext
    {
        private readonly NotifyIcon trayIcon;
        private ProxyServer? proxyServer;

        public SystemFilterDaemonContext()
        {
            // Initialize System Tray Icon
            trayIcon = new NotifyIcon()
            {
                Icon = SystemIcons.Shield,
                ContextMenuStrip = new ContextMenuStrip(),
                Visible = true,
                Text = "SystemFilter: Protecting"
            };

            trayIcon.ContextMenuStrip.Items.Add("SystemFilter - Active Proxy", null, (s, ev) => { }).Enabled = false;
            trayIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());
            trayIcon.ContextMenuStrip.Items.Add("Exit", null, Exit);

            // Start the local proxy server asynchronously
            Task.Run(() => StartProxyServer());
        }

        private void StartProxyServer()
        {
            proxyServer = new ProxyServer();

            // Enable HTTPS decryption and trust root certificate locally
            proxyServer.CertificateManager.TrustRootCertificate(true);

            var explicitEndPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, 8000, true);
            
            // Register event handler directly on the proxy server
            proxyServer.BeforeRequest += OnRequest;

            proxyServer.AddEndPoint(explicitEndPoint);
            proxyServer.SetAsSystemHttpProxy(explicitEndPoint);
            proxyServer.SetAsSystemHttpsProxy(explicitEndPoint);

            proxyServer.Start();
        }

        private Task OnRequest(object sender, SessionEventArgs e)
        {
            string url = e.HttpClient.Request.RequestUri.AbsoluteUri.ToLower();

            // Filter Rule: Block explicit search keywords or domains
            if (url.Contains("bikini") || url.Contains("adult") || url.Contains("nsfw"))
            {
                string blockHtml = "<html><body style='background:black;color:white;text-align:center;padding-top:20vh;font-family:sans-serif;'>" +
                                   "<h1>INAPPROPRIATE</h1><p>This content has been blocked by SystemFilter.</p></body></html>";
                
                // e.Ok() returns void in this library version, so do not use 'await'
                e.Ok(blockHtml);
            }

            return Task.CompletedTask;
        }

        private void Exit(object? sender, EventArgs e)
        {
            proxyServer?.Stop();
            trayIcon.Visible = false;
            Application.Exit();
        }
    }
}
