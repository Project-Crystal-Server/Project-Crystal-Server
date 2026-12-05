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
using Crystal.Common.MiniGame.Packets;
using Crystal.Common.PolClient;
using Crystal.TetraMaster.Models;
using Crystal.TetraMaster.Packets;
using static Crystal.TetraMaster.Packets.TmPacket;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Crystal.TetraMaster.Trades
{
    public class TradeServer
    {
        const int PONG_TIMEOUT_MS = 15000 * 2; // Client pongs every 15s for trades
        const int PONG_CHECK_MS = 5000;

        public readonly ulong Id;
        private readonly PolIrcClient IrcClient;
        private Timer PongTimer;
        private readonly List<Trade> Trades = new();
        private byte TradeCounter = 0;

        public TradeServer(ulong id)
        {
            Id = id;
            IrcClient = new PolIrcClient("Tm-Trade", Id, OnReceiveMsg);
        }

        public static string CreateIrcChannel(ulong id)
        {
            return $"#TRADE{SqCrypto.PolIdToPolProData(id)[2..]}";
        }

        // Rooms write this into their PTL
        public static MgTable CreateListing(ulong id)
        {
            byte[] gameData = new byte[0x40];
            Utils.ClrASCII(gameData);
            Utils.SetASCIINum(gameData, 3UL, 0, 1); // 'D'
            return new MgTable(id, 0, 0, 0, 0, CreateIrcChannel(id), gameData);
        }

        public void StartServer()
        {
            Program.Log.Info("!!!Tetra Master Trade Server is starting!!!");
            IrcClient.ConnectAndAuthenticate("127.0.0.1", MgConstants.MG_IRC_PORT);
            PongTimer = new Timer(_ => CheckPongTimeouts(), null, PONG_CHECK_MS, PONG_CHECK_MS);
        }

        public void StopServer()
        {
            PongTimer?.Dispose();
            IrcClient.Disconnect();
        }

        private void OnReceiveMsg(string from, string data)
        {
            MgPacket mgPacket = MgPacket.Parse(data);
            if (mgPacket == null || mgPacket.Type != PacketType.Game)
                return;

            TmPacket packet = new(mgPacket.GetGamePacketData());
            ulong fromId = SqCrypto.PolProDataToPolId(from, 0, 0);

            lock (Trades)
            {
                if (!packet.HasCommand("Pong"))
                    Program.Log.Debug($"[Trade] Got msg: {data}");

                if (packet.HasCommand("TrEnt"))
                    StartTrade(from, fromId, packet.GetCommand("TrEnt"));
                else if (packet.HasCommand("Pong"))
                    FindTrade(fromId)?.Pong(fromId);
                else if (packet.CatCode == 0xA2)
                    FindTrade(fromId)?.ReceivePacket(fromId, packet);

                Trades.RemoveAll(e => e.IsOver);
            }
        }

        // TrEnt: NN, HID, Dm, Vol for initiator and partner
        private void StartTrade(string from, ulong fromId, TmGameCommand trEnt)
        {
            trEnt.GetParamId("NN", 0, out ulong initiatorId);
            trEnt.GetParamId("NN", 1, out ulong partnerId);

            GameDataFile? initiatorData = null;
            GameDataFile? partnerData = null;
            bool ok = initiatorId == fromId && partnerId != 0 && partnerId != initiatorId;
            if (ok)
            {
                foreach (Trade stale in Trades.Where(e => e.Has(initiatorId) || e.Has(partnerId)))
                    stale.Abandon(initiatorId, partnerId);

                initiatorData = Database.LoadPlayerGameData(initiatorId);
                partnerData = Database.LoadPlayerGameData(partnerId);
                ok = initiatorData != null && partnerData != null;
            }

            // Both sides wait for this
            string response = new TmPacketBuilder(0xA1, 0x00, 0x00)
                .Command(new TmGameCommandBuilder("TrEntAns")
                    .Param("Ans", ok ? 1 : 0)
                    .End())
                .Build();
            IrcClient.Notice(from, response);
            if (partnerId != 0)
                IrcClient.Notice(SqCrypto.PolIdToPolProData(partnerId), response);

            if (!ok)
            {
                Program.Log.Warn($"[Trade] {from} could not start a trade with {partnerId:X16}");
                return;
            }

            Trade trade = new(IrcClient, TradeCounter++, initiatorId, partnerId);
            Trades.Add(trade);
            trade.SendInit(initiatorData.Value, partnerData.Value);
            Program.Log.Info($"[Trade {trade.TradeId}] Started {from} <-> {SqCrypto.PolIdToPolProData(partnerId)}");
        }

        private Trade FindTrade(ulong playerId)
        {
            return Trades.Find(e => e.Has(playerId));
        }

        private void CheckPongTimeouts()
        {
            try
            {
                lock (Trades)
                {
                    long now = Environment.TickCount64;
                    foreach (Trade trade in Trades)
                        trade.CheckPongTimeouts(now, PONG_TIMEOUT_MS);
                    Trades.RemoveAll(e => e.IsOver);
                }
            }
            catch (Exception e)
            {
                Program.Log.Error(e);
            }
        }
    }
}
