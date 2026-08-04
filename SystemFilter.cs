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

            Task.Run(() => StartProxyServer());
        }

        private void StartProxyServer()
        {
            proxyServer = new ProxyServer();

            // Automatically trust the generated root certificate on the local machine 
            // so HTTPS traffic can be inspected safely.
            proxyServer.CertificateManager.EnsureRootCertificate(true, true);

            var explicitEndPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, 8000, true);
            
            // Register both Request and Response hooks
            proxyServer.BeforeRequest += OnRequest;
            proxyServer.BeforeResponse += OnResponse;

            proxyServer.AddEndPoint(explicitEndPoint);
            proxyServer.SetAsSystemHttpProxy(explicitEndPoint);
            proxyServer.SetAsSystemHttpsProxy(explicitEndPoint);

            proxyServer.Start();
        }

        private Task OnRequest(object sender, SessionEventArgs e)
        {
            string url = e.HttpClient.Request.RequestUri.AbsoluteUri.ToLower();

            // Block explicit adult domains entirely
            if (url.Contains("adult") || url.Contains("nsfw-explicit"))
            {
                string blockHtml = "<html><body style='background:black;color:white;text-align:center;padding-top:20vh;font-family:sans-serif;'>" +
                                   "<h1>INAPPROPRIATE</h1><p>Blocked by SystemFilter.</p></body></html>";
                e.Ok(blockHtml);
            }

            return Task.CompletedTask;
        }

        private async Task OnResponse(object sender, SessionEventArgs e)
        {
            // Intercept incoming response data (like images or html pages)
            if (e.HttpClient.Response.StatusCode == 200)
            {
                string contentType = e.HttpClient.Response.ContentType ?? "";

                // If it's an image or webpage carrying content, you can inspect or strip it here
                if (contentType.Contains("image/") || contentType.Contains("text/html"))
                {
                    // Advanced hook: You can read e.GetResponseBody() here, 
                    // pass bytes to a local image classifier, and replace the body if flagged.
                }
            }
        }

        private void Exit(object? sender, EventArgs e)
        {
            proxyServer?.Stop();
            trayIcon.Visible = false;
            Application.Exit();
        }
    }
}
