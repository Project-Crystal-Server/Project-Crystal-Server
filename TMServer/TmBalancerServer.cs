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

using System;
using System.Linq;
using System.Runtime.InteropServices;
using Crystal.TetraMaster.Packets;
using Crystal.Common.MiniGame;
using Crystal.Common.MiniGame.Packets;
using Crystal.Common.PolClient;
using Crystal.Common.PolFileSystem;
using Crystal.TetraMaster.Models;
using static Crystal.TetraMaster.TmConstants;

namespace Crystal.TetraMaster
{
    internal class TmBalancerServer
    { 
        private readonly PolIrcClient PolGameChannel;
        private readonly PolIrcClient PolProfileChannel;

        public TmBalancerServer()
        {
            PolGameChannel = new("Tm-Balancer", TmConstants.BALANCER_POLID, OnReceiveMessage);
            PolProfileChannel = new("Tm-Profile", TmConstants.PROFILE_POLID, OnReceiveMessageProfile);
        }

        public void StartServer()
        {
            Program.Log.Info("!!!Tetra Master Load Balancer is starting!!!");
            Program.Log.Info("Connecting notify interface client...");
            PolGameChannel.ConnectAndAuthenticate("127.0.0.1", MgConstants.MG_IRC_PORT);
            PolProfileChannel.ConnectAndAuthenticate("127.0.0.1", MgConstants.MG_IRC_PORT);
        }

        private void OnReceiveMessage(string from, string data)
        {
            MgPacket mgPacket = MgPacket.Parse(data);
            if (mgPacket == null)
                return;

            Program.Log.Debug($"Received Msg [{from}]: {data}");

            if (mgPacket.Type == PacketType.Game)
            {
                TmPacket packet = new(mgPacket.GetGamePacketData());
                // TM is requesting POL DB configuration
                if (packet.HasCommand("TeachDV"))
                {
                    // Set the POL sharding info for Tetra Master's various servers
                    string teachDVAns = new TmPacketBuilder(0xE2, 0x00, 0x00)
                        .Command(new TmGameCommandBuilder("TeachDVAns")
                            .Param("D", BALANCER_DOMAIN)
                            .Param("V", BALANCER_VOLUME)
                            .Param("AC", AUCTION_DOMAIN, AUCTION_VOLUME)
                            .Param("RK", RANK_DOMAIN, RANK_VOLUME)
                            .Param("Shm", SHOPMENU_POLID, SHOPMENU_DOMAIN, SHOPMENU_VOLUME)
                            .End()
                        ).Build();
                    PolGameChannel.Notice(from, teachDVAns);

                    return;
                }
            }
        }

        private void OnReceiveMessageProfile(string from, string data)
        {
            Program.Log.Debug($"Received Msg [{from}]: {data}");

            MgPacket mgPacket = MgPacket.Parse(data);
            if (mgPacket == null)
                return;

            // Character pool register: CS / NS
            if (mgPacket.HasCmd("CR"))
            {
                bool ok = UpdatePolCharacter(from, mgPacket.GetCmd("CR"), mgPacket.GetCmd("AN"), mgPacket.GetCmd("CI"));
                MgPacketBuilder response = new MgPacketBuilder(PacketType.Profile);
                response = ok ? response.AddCommand("CS", 1) : response.AddCommand("NS", -1);
                PolProfileChannel.Notice(from, response.Build());
            }
            // Character profile set: GK / GG+PE
            else if (mgPacket.HasCmd("GR"))
            {
                bool ok = UpdatePolCharacter(from, mgPacket.GetCmd("GR"), mgPacket.GetCmd("AN"), mgPacket.GetCmd("CI"));
                MgPacketBuilder response = new MgPacketBuilder(PacketType.Profile);
                response = ok ? response.AddCommand("GK", 1) : response.AddCommand("GG", 1).AddCommand("PE", -1);
                PolProfileChannel.Notice(from, response.Build());
            }
            // Character profile get: PO / PM
            else if (mgPacket.HasCmd("PG"))
            {
                PolProfileChannel.Notice(from, BuildProfileAnswer(from, mgPacket.GetCmd("PG")));
            }
        }

        // PG: 0x{cid:X16}, subId. PO: 71 params
        private static string BuildProfileAnswer(string polId, MgCommand cmdPG)
        {
            MgPacketBuilder response = new(PacketType.Profile);

            if (!cmdPG.GetParamId(0, out ulong contentId, false)
                || !PolDatabase.GetCharacter((uint)contentId, out uint subId, out string name, out string info))
            {
                Program.Log.Info($"{polId} requested unknown TM profile {cmdPG.GetParamStr(0)}");
                return response.AddCommand("PM", -1).Build();
            }

            // Placeholders: value = param index
            object[] po = new object[71];
            for (int i = 0; i < po.Length; i++)
                po[i] = i;
            for (int i = 10; i <= 11; i++)
                po[i] = $"0x{i:X16}";
            for (int i = 12; i <= 15; i++)
                po[i] = $"{i}.5";

            po[0] = $"0x{contentId:X16}";
            po[1] = subId;
            po[2] = name;
            po[9] = info;

            Program.Log.Info($"{polId} requested TM profile {(uint)contentId} \"{name}\"");
            return response.AddCommand("PO", po).Build();
        }

        // cmdId: 0x{cid:X16}, subId. CI: n, info (info commas sent as 0x06)
        private static bool UpdatePolCharacter(string polId, MgCommand cmdId, MgCommand cmdAN, MgCommand cmdCI)
        {
            if (cmdId == null || cmdAN == null || cmdCI == null)
                return false;

            cmdId.GetParamId(0, out ulong contentId, false);

            string name = cmdAN.GetParamStr(0).Trim();
            string info = cmdCI.ParamCount > 1 ? string.Join(",", Enumerable.Range(1, cmdCI.ParamCount - 1).Select(cmdCI.GetParamStr)) : "";
            if (name.Length == 0 || name.Length > 16 || info.Length > 64)
                return false;

            bool ok = PolDatabase.UpdateCharacter(polId, (uint)contentId, name, info);
            Program.Log.Info($"{polId} set TM content id {(uint)contentId} to \"{name}\" [{info}]: {(ok ? "ok" : "failed")}");
            return ok;
        }
    }
}
