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
using Crystal.Common.PolClient;
using Crystal.TetraMaster.Models;
using Crystal.TetraMaster.Packets;
using static Crystal.TetraMaster.Packets.TmPacket;
using System;

namespace Crystal.TetraMaster.Trades
{
    public class Trade
    {
        // Received (0xA2)
        const byte OPCODE_QUIT = 0x19;
        const byte OPCODE_GET = 0x1D;

        // Sent (0xA2)
        const byte OPCODE_INIT = 0x18;
        const byte OPCODE_TRADE_QUIT = 0x19;
        const byte OPCODE_TRADE_CLOSE = 0x1E;
        const byte OPCODE_DEAD = 0x27;

        private class Trader
        {
            public readonly ulong Id;
            public readonly byte Index; // 0 initiator, 1 partner
            public readonly string Target;
            private long LastPongTick;

            public Trader(ulong id, byte index)
            {
                Id = id;
                Index = index;
                Target = SqCrypto.PolIdToPolProData(id);
                PongUpdate();
            }

            public void PongUpdate()
            {
                LastPongTick = Environment.TickCount64;
            }

            public bool DidTimeout(long timeoutMs)
            {
                return Environment.TickCount64 - LastPongTick > timeoutMs;
            }
        }

        // Init /ID, 0xA2 header byte 3
        public readonly byte TradeId;
        private readonly PolIrcClient IrcClient;
        private readonly Trader[] Traders = new Trader[2];

        public bool IsOver => Traders[0] == null && Traders[1] == null;

        public Trade(PolIrcClient ircClient, byte tradeId, ulong initiatorId, ulong partnerId)
        {
            IrcClient = ircClient;
            TradeId = tradeId;
            Traders[0] = new Trader(initiatorId, 0);
            Traders[1] = new Trader(partnerId, 1);
        }

        public bool Has(ulong id) => Find(id) != null;

        public void SendInit(GameDataFile initiatorData, GameDataFile partnerData)
        {
            SendInit(Traders[0], initiatorData);
            SendInit(Traders[1], partnerData);
        }

        // Client reads No<its index>
        private void SendInit(Trader trader, GameDataFile data)
        {
            string msg = new TmPacketBuilder(0xA2, OPCODE_INIT, TradeId)
                .Command(new TmGameCommandBuilder("Init")
                    .Param("ID", TradeId)
                    .End())
                .Command(new TmGameCommandBuilder($"No{trader.Index}")
                    .Param("RA", data.Stats.AverageRank)
                    .Param("M", data.Stats.Money)
                    .Param("CP", data.Stats.CardPower)
                    .Param("S", data.Stats.NumCards)
                    .End())
                .Build();
            IrcClient.Notice(trader.Target, msg);
        }

        public void Pong(ulong id)
        {
            Find(id)?.PongUpdate();
        }

        public void ReceivePacket(ulong fromId, TmPacket packet)
        {
            Trader trader = Find(fromId);
            if (trader == null || packet.PhaseCode != TradeId)
                return;

            switch (packet.OpCode)
            {
                // Cancelled, other side gets TRADEQUIT
                case OPCODE_QUIT:
                {
                    Trader other = Other(trader);
                    if (other != null)
                        Send(other, OPCODE_TRADE_QUIT, new TmGameCommandBuilder("Quit").Param("P", trader.Index).End());
                    End();
                    break;
                }
                // Finished, client waits for TRADECLOSE
                case OPCODE_GET:
                    Send(trader, OPCODE_TRADE_CLOSE, new TmGameCommandBuilder("Quit").Param("P", trader.Index).Param("B", 0).End());
                    Traders[trader.Index] = null;
                    break;
                default:
                    Program.Log.Debug($"[Trade {TradeId}] Unhandled 0xA2/{packet.OpCode:X2} from {trader.Target}");
                    break;
            }
        }

        public void CheckPongTimeouts(int timeoutMs)
        {
            foreach (Trader trader in Traders)
            {
                if (trader == null || !trader.DidTimeout(timeoutMs))
                    continue;

                Program.Log.Info($"[Trade {TradeId}] {trader.Target} timed out");
                Trader other = Other(trader);
                if (other != null)
                    SendDead(other, trader.Index);
                End();
                return;
            }
        }

        // Trader started a new trade
        public void Abandon(ulong idA, ulong idB)
        {
            foreach (Trader trader in Traders)
            {
                if (trader != null && trader.Id != idA && trader.Id != idB)
                    SendDead(trader, (byte)(trader.Index ^ 1));
            }
            End();
        }

        private void SendDead(Trader to, byte deadIndex)
        {
            Send(to, OPCODE_DEAD, new TmGameCommandBuilder("Dead").Param("P", deadIndex).End());
        }

        private void Send(Trader to, byte opCode, TmGameCommand command)
        {
            string msg = new TmPacketBuilder(0xA2, opCode, TradeId).Command(command).Build();
            IrcClient.Notice(to.Target, msg);
        }

        private void End()
        {
            Traders[0] = null;
            Traders[1] = null;
        }

        private Trader Find(ulong id) => Array.Find(Traders, e => e != null && e.Id == id);

        private Trader Other(Trader trader) => Traders[trader.Index ^ 1];
    }
}
