using Flurl.Http;
using Flurl.Http.Newtonsoft;
using InfluxDB.Collector;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace CGNV4_Monitor
{
    class Program
    {
        // Docker passes an unset variable through as an empty string
        static string Setting(string name, string fallback) =>
            Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : fallback;

        static void Main(string[] args)
        {
            Console.WriteLine("Starting...");
            Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.File("consoleapp.log")
            .WriteTo.Console()
            .CreateLogger();

            string baseUrl = "http://192.168.100.1";

            // "admin" is the modem's factory login
            string username = Setting("CGNV4_USERNAME", "admin");
            string password = Setting("CGNV4_PASSWORD", "admin");

            var cli = new FlurlClient(baseUrl);
            // Keeps accepting numbers where the model has strings, as it did before Flurl 4
            cli.Settings.JsonSerializer = new NewtonsoftJsonSerializer();
            cli.BeforeCall(call => Log.Logger.Debug($"Calling CGNV4 Url {call.Request.Url}"));
            cli.AfterCall(call =>
                Log.Logger.Debug($"called CGNV4 with {call.Response?.StatusCode} in {call.Duration}"));

            //urls i found:

            //http://192.168.100.1/data/getSysInfo.asp?_=1555060334993
            //http://192.168.100.1/data/dsinfo.asp?_=1555059523324
            //http://192.168.100.1/data/getCmDocsisWan.asp?_=1555059523327
            //http://192.168.100.1/data/usinfo.asp?_=1555059523329
            //http://192.168.100.1/data/getTuneFreq.asp?_=1555059523332
            //http://192.168.100.1/data/status_log.asp?_=1555059607669
            //http://192.168.100.1/data/wireless_basic.asp?_=1555059624496
            //http://192.168.100.1/data/wireless_ssid.asp?_=1555059624497
            //http://192.168.100.1/data/wireless_wifi4all.asp?_=1555059624501
            //http://192.168.100.1/data/mta_status.asp?_=1555059659383



            Log.Logger.Debug("Calling out to telegraf");
            Metrics.Collector = new CollectorConfiguration()
                .Tag.With("host", Environment.GetEnvironmentVariable("COMPUTERNAME"))
                .Batch.AtInterval(TimeSpan.FromSeconds(30))
                .WriteTo.InfluxDB("http://192.168.1.119:8086", "telegraf")
                .CreateCollector();

            while (true)
            {
                try
                {
                    var indexPage = cli.Request("/").WithCookies(out var cookies).GetStringAsync().GetAwaiter().GetResult();

                    string preSessionKey = cookies.First(c => c.Name == "preSession").Value;

                    var login = cli.Request("goform/login").WithCookies(cookies).PostUrlEncodedAsync(new { usr = username, pwd = password, preSession = preSessionKey, forcelogoff = 1 }).ReceiveString().GetAwaiter().GetResult();

                    //var user = cli.Request("data/getUser.asp").GetStringAsync().GetAwaiter().GetResult();

                    //var sysInfo = cli.Request("data/getSysInfo.asp").GetJsonAsync<SystemInfo[]>().GetAwaiter().GetResult();

                    //var cmInfo = cli.Request("data/getCMInit.asp").GetJsonAsync<CMInfo[]>().GetAwaiter().GetResult();

                    var upstreamInfo = cli.Request("data/usinfo.asp").WithCookies(cookies).GetJsonAsync<StreamInfo[]>().GetAwaiter().GetResult();

                    var downstreamInfo = cli.Request("data/dsinfo.asp").WithCookies(cookies).GetJsonAsync<StreamInfo[]>().GetAwaiter().GetResult();

                    //var cmDocsisWan = cli.Request("data/getCmDocsisWan.asp").GetJsonAsync<DocsisWanInfo[]>().GetAwaiter().GetResult();

                    Dictionary<string, object> channelStuff = new Dictionary<string, object>();

                    foreach (var u in upstreamInfo)
                    {
                        channelStuff.Add($"us{u.channelId}", decimal.Parse(u.signalStrength));
                    }
                    foreach (var d in downstreamInfo)
                    {
                        channelStuff.Add($"ds{d.channelId}", decimal.Parse(d.signalStrength));
                    }

                    Metrics.Write("docsis_channel", channelStuff);
                }
                catch(Exception ex)
                {
                    Log.Logger.Error(ex, "Error somewhere");
                }

                Thread.Sleep(30000);
            }
        }
    }
}
