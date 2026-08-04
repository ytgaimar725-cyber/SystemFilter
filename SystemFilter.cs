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
                Text = "SystemFilter: Active & Protecting"
            };

            trayIcon.ContextMenuStrip.Items.Add("SystemFilter - Running", null, (s, ev) => { }).Enabled = false;
            trayIcon.ContextMenuStrip.Items.Add(new ToolStripSeparator());
            trayIcon.ContextMenuStrip.Items.Add("Exit", null, Exit);

            Task.Run(() => StartProxyServer());
        }

        private void StartProxyServer()
        {
            proxyServer = new ProxyServer();

            // Ensure local root certificate is trusted for HTTPS deep inspection
            proxyServer.CertificateManager.EnsureRootCertificate(true, true);

            var explicitEndPoint = new ExplicitProxyEndPoint(IPAddress.Loopback, 8000, true);
            
            proxyServer.BeforeRequest += OnRequest;

            proxyServer.AddEndPoint(explicitEndPoint);
            proxyServer.SetAsSystemHttpProxy(explicitEndPoint);
            proxyServer.SetAsSystemHttpsProxy(explicitEndPoint);

            proxyServer.Start();
        }

        private Task OnRequest(object sender, SessionEventArgs e)
        {
            string host = e.HttpClient.Request.RequestUri.Host.ToLower();
            string fullUrl = e.HttpClient.Request.RequestUri.AbsoluteUri.ToLower();

            // 1. Enforce Strict SafeSearch headers for Google and Bing to block entire explicit media assortments
            if (host.Contains("google."))
            {
                // Force safe=active parameter on Google searches
                if (!fullUrl.Contains("safe=active"))
                {
                    string newUrl = fullUrl.Contains("?") ? fullUrl + "&safe=active" : fullUrl + "?safe=active";
                    e.HttpClient.Request.RequestUri = new Uri(newUrl);
                }
            }
            else if (host.Contains("bing.com"))
            {
                // Force SafeSearch strict mode via header
                e.HttpClient.Request.HeaderFields.Remove("X-MSEdge-ClientID");
                e.HttpClient.Request.Headers.AddHeader("X-Search-SafeSearch", "Strict");
            }
            else if (host.Contains("youtube.com") || host.Contains("youtu.be"))
            {
                // Enforce YouTube Restricted Mode header
                e.HttpClient.Request.Headers.AddHeader("YouTube-Restriction", "Strict");
            }

            // 2. Block known major adult domains completely
            if (host.Contains("pornhub") || host.Contains("xvideos") || host.Contains("xhamster") || host.Contains("redtube") || host.Contains("onlyfans"))
            {
                string blockHtml = "<html><head><title>Blocked by SystemFilter</title></head>" +
                                   "<body style='background:#111;color:#ff4444;text-align:center;padding-top:25vh;font-family:Arial,sans-serif;'>" +
                                   "<h1 style='font-size:3rem;margin-bottom:10px;'>INAPPROPRIATE</h1>" +
                                   "<p style='color:#ccc;font-size:1.2rem;'>This content has been blocked by your custom SystemFilter.</p>" +
                                   "</body></html>";
                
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
