/*
===========================================================================
Copyright (C) 2019-2026 Project Crystal Dev Team

This file is part of Project Crystal Server.

Project Crystal Server is free software: you can redistribute it and/or modify
it under the terms of the GNU Affero General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

Project Crystal Server is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
GNU Affero General Public License for more details.

You should have received a copy of the GNU Affero General Public License
along with Project Crystal Server. If not, see <https://www.gnu.org/licenses/>.
===========================================================================
*/

using Crystal.Common;
using Crystal.Common.MiniGame;
using Crystal.Common.PolFileSystem;
using Crystal.TetraMaster.Trades;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NLog;
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Crystal.TetraMaster
{
    class Program
    {
        public static readonly Logger Log = LogManager.GetCurrentClassLogger();

        static async Task Main(string[] args)
        {
            // Setup Base DIR
            string baseDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
            Directory.SetCurrentDirectory(baseDir);
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            // Load NLog Config
            using var nlogStream = typeof(Program).Assembly.GetManifestResourceStream("Crystal.TetraMaster.NLog.config");
            using var nlogReader = new StreamReader(nlogStream);
            LogManager.Configuration = new NLog.Config.XmlLoggingConfiguration(nlogReader, null);

            Console.ForegroundColor = ConsoleColor.Cyan;
            Log.Info("=============================");
            Log.Info("Tetra Master Server");
            Log.Info($"Build {BuildInfo.Summary}");
            Log.Info("=============================");
            Console.ForegroundColor = ConsoleColor.Gray;

            Mg.Init("TM0");

            // Config Load
            TetraMasterConfig config = LoadConfig(args);
            if (config == null)
                return;
            PolFileSys.Init(config.ProfileDir);

            Database.HOST = config.DbHost ?? Database.HOST;
            Database.PORT = config.DbPort ?? Database.PORT;
            Database.DB_NAME = config.DbName ?? Database.DB_NAME;
            Database.USERNAME = config.DbUsername ?? Database.USERNAME;
            Database.PASSWORD = config.DbPassword ?? Database.PASSWORD;

            PolDatabase.HOST = config.PolDbHost ?? PolDatabase.HOST;
            PolDatabase.PORT = config.PolDbPort ?? PolDatabase.PORT;
            PolDatabase.DB_NAME = config.PolDbName ?? PolDatabase.DB_NAME;
            PolDatabase.USERNAME = config.PolDbUsername ?? PolDatabase.USERNAME;
            PolDatabase.PASSWORD = config.PolDbPassword ?? PolDatabase.PASSWORD;

            // Args
            ProcessArgs(args, out bool startBalancer, out bool startShopMenuServer, out bool startTradeServer);

            startBalancer = startShopMenuServer = startTradeServer = true;

            // Setup the servers. Requires a POLAuth instance running in minigame mode.
            TmBalancerServer balancerServer = startBalancer ? new TmBalancerServer() : null;
            TmShopMenuServer shopMenuServer = startShopMenuServer ? new TmShopMenuServer(TmConstants.SHOPMENU_POLID, TmConstants.SHOPMENU_DOMAIN, TmConstants.SHOPMENU_VOLUME) : null;
            TradeServer tradeServer = startTradeServer ? new TradeServer(TmConstants.TRADE_POLID) : null;

            // Setup Service
            var builder = Host.CreateApplicationBuilder(args);
            builder.Logging.ClearProviders();
            builder.Services.AddSystemd();
            builder.Services.AddWindowsService();
            builder.Services.AddHostedService(_ => new TmServerWorker(balancerServer, shopMenuServer, tradeServer));
            var host = builder.Build();
            await host.RunAsync();
        }

        static TetraMasterConfig LoadConfig(string[] args)
        {
            // Get path if exists
            string cfgPath = "./tm.cfg";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].ToLower().Equals("--config") && args.Length > i + 1)
                {
                    cfgPath = args[i + 1];
                    break; 
                }
            }

            // Load and perform checks for mandatory fields
            TetraMasterConfig config;
            try
            {
                config = new(cfgPath);
            }
            catch (Exception e)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Log.Error($"Could not load the config: {e.Message}");
                Console.ForegroundColor = ConsoleColor.Gray;
                return null;
            }

            if (config.ProfileDir == null)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Log.Error("Config: Profile directory was not set.");
                Console.ForegroundColor = ConsoleColor.Gray;
                return null;
            }

            return config;
        }

        private static void ProcessArgs(string[] args, out bool startBalancer, out bool startShopMenuServer, out bool startTradeServer)
        {
            // Default
            if (args.Length == 0)
                startBalancer = startShopMenuServer = startTradeServer = true;
            else
                startBalancer = startShopMenuServer = startTradeServer = false;

            // Find args
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--balancer":
                        startBalancer = true;
                        break;
                    case "--shopmenu":
                        startShopMenuServer = true;
                        break;
                    case "--trade":
                        startTradeServer = true;
                        break;
                }
            }
        }
    }

    internal class TmServerWorker(TmBalancerServer balancer, TmShopMenuServer shopMenu, TradeServer trade) : BackgroundService
    {
        private readonly TmBalancerServer BalancerServer = balancer;
        private readonly TmShopMenuServer ShopMenuServer = shopMenu;
        private readonly TradeServer TradeServer = trade;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();
            try
            {
                BalancerServer?.StartServer();
                ShopMenuServer?.StartServer();
                TradeServer?.StartServer();
            }
            catch (ApplicationException e)
            {
                Console.ForegroundColor = ConsoleColor.DarkRed;
                Program.Log.Error($"Failed to start server: {e.Message}");
                Console.ForegroundColor = ConsoleColor.Gray;
                throw;
            }
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            try
            {
                Program.Log.Info("Stopping servers...");
                BalancerServer?.StopServer();
                ShopMenuServer?.StopServer();
                TradeServer?.StopServer();
            }
            catch (Exception ex)
            {
                Program.Log.Debug($"Error stopping server: {ex.Message}");
            }
            await base.StopAsync(cancellationToken);
        }
    }
}
