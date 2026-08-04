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
        private NotifyIcon trayIcon;
        private ProxyServer proxyServer;
        private ExplicitProxyEndPoint explicitEndPoint;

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

            trayIcon.ContextMenuStrip.Items.Add("SystemFilter - Active Proxy", null, (s, e) => { }).Enabled = false;
            trayIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());
            trayIcon.ContextMenuStrip.Items.Add("Exit", null, Exit);

            // Start the local proxy server asynchronously
            Task.Run(() => StartProxyServer());
        }

        private void StartProxyServer()
        {
            proxyServer = new ProxyServer();

            // Enable HTTPS decryption and trust root certificate locally so it can inspect secure traffic
            proxyServer.CertificateManager.TrustRootCertificate(true);

            explicitEndPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, 8000, true);
            
            // Register event handler to analyze web traffic before it loads
            explicitEndPoint.BeforeRequest += OnBeforeRequest;

            proxyServer.AddEndPoint(explicitEndPoint);
            proxyServer.SetAsSystemHttpProxy(explicitEndPoint);
            proxyServer.SetAsSystemHttpsProxy(explicitEndPoint);

            proxyServer.Start();
        }

        private async Task OnBeforeRequest(object sender, SessionEventArgs e)
        {
            string url = e.HttpClient.Request.RequestUri.AbsoluteUri.ToLower();

            // Example Filter Rule: Block explicit search keywords or domains
            if (url.Contains("bikini") || url.Contains("adult") || url.Contains("nsfw"))
            {
                // Respond with a custom text block page instead of loading the content
                string blockHtml = "<html><body style='background:black;color:white;text-align:center;padding-top:20vh;font-family:sans-serif;'>" +
                                   "<h1>INAPPROPRIATE</h1><p>This content has been blocked by SystemFilter.</p></body></html>";
                
                await e.OkResponse(blockHtml);
            }
        }

        private void Exit(object sender, EventArgs e)
        {
            if (proxyServer != null)
            {
                proxyServer.Stop();
            }
            trayIcon.Visible = false;
            Application.Exit();
        }
    }
}
