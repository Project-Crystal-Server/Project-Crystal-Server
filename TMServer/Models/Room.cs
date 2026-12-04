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
using Crystal.TetraMaster.Packets;
using Crystal.TetraMaster.Tables;
using Crystal.TetraMaster.Trades;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Crystal.Common.MiniGame;
using Crystal.Common.MiniGame.Packets;
using Crystal.Common.MiniGame.PolFileSystem.FileEntries;
using Crystal.Common.PolClient;
using Crystal.Common.PolFileSystem;
using static Crystal.TetraMaster.TmConstants;

namespace Crystal.TetraMaster.Models
{
    public class Room
    {
        const int PONG_TIMEOUT_MS = 60000 * 2; // Client pongs every 60s for rooms
        const int PONG_CHECK_MS = 10000;

        // Room Properties
        public readonly ulong Id;
        public readonly byte Domain;
        public readonly ushort Volume;

        public readonly ushort FileIndex;
        public readonly string IrcChannel;
        public readonly string Name;
        public readonly int MaxTables;
        public readonly int MaxPlayers;
        private readonly bool VsOnly;
        private readonly TableRules DefaultRules;
        private readonly bool CanModifyRules;
        private readonly bool ChatSuppressed;
        private byte[] StaticAsciiData = new byte[0x50];

        // Table State
        private PolFile RoomListFile;
        private PolFile PlayerFile;
        private PolFile TableFile;
        private PolIrcClient IrcClient;
        private Timer PongTimer;
        private readonly List<MgPlayer> Users;
        public readonly Table[] Tables;

        // Update Tracker
        private const int UpdMaxQueue = 0x20;
        private int UpdCounter = 0;
        private int UpdQueueStart = 0;
        private Queue<string> UpdQueue = new(UpdMaxQueue);
        private object PtlLock = new object();

        private readonly Zone ParentZone;

        public int NumPlayers { get { return Users.Count; } }
        public int NumTables { get { return Tables.Length; } }
        public int NumClosedTables
        {
            get
            {
                int closedCount = 0;
                for (int i = 0; i < Tables.Length; i++)
                {
                    if (Tables[i].State != 0)
                        closedCount++;
                }
                return closedCount;
            }
        }

        public Room(Zone parentZone, byte domain, ushort volume, ulong roomId, string roomName, int maxTables, int maxPlayers, TableRules rules, bool canModifyRules = true, bool vsOnly = false, bool chatSuppressed = false)
        {
            // Setup Room
            Id = SqCrypto.PolProDataToPolId($"TM{roomId:D4}00", 0, 0);
            Domain = domain;
            Volume = volume;

            Name = roomName;
            IrcChannel = $"#ROOM{roomId:D4}00";
            IrcClient = new PolIrcClient($"Room:{Name}", Id, OnReceiveMsg);
            Users = new(maxPlayers);
            MaxTables = maxTables;
            MaxPlayers = maxPlayers;
            VsOnly = vsOnly;
            ChatSuppressed = chatSuppressed;
            DefaultRules = rules;
            CanModifyRules = canModifyRules;
            FileIndex = parentZone.FileIndex;
            ParentZone = parentZone;

            // Setup Tables
            Tables = new Table[maxTables];
            for (uint i = 0; i < maxTables; i++)
                Tables[i] = new Table(Id, i, rules, canModifyRules);

            // Setup Static ASCII
            Utils.ClrASCII(StaticAsciiData);
            Utils.SetASCIINum(StaticAsciiData, CanModifyRules ? 1UL : 0UL, 0x0, 1);
            Utils.SetASCIINum(StaticAsciiData, VsOnly ? 1UL : 0UL, 0x1, 1);
            Utils.SetASCIIStr(StaticAsciiData, Name, 0x2, 0x1F);
            Utils.SetASCIINum(StaticAsciiData, DefaultRules.Wager, 0x21, 4);
            Utils.SetASCIINum(StaticAsciiData, rules.GetBitfield(), 0x25, 2); // Settings
            Utils.SetASCIINum(StaticAsciiData, rules.QuitMode, 0x27, 1); // Quitting Value
            Utils.SetASCIINum(StaticAsciiData, (ulong)MaxTables, 0x42, 3);
            Utils.SetASCIINum(StaticAsciiData, (ulong)MaxPlayers, 0x45, 3);
            Utils.SetASCIINum(StaticAsciiData, ChatSuppressed ? 1UL : 0UL, 0x48, 1);
            Utils.SetASCIINum(StaticAsciiData, Domain, 0x49, 2); // Event Domain
            Utils.SetASCIINum(StaticAsciiData, Volume, 0x4B, 4); // Event Volume
        }

        private void OnReceiveMsg(string from, string data)
        {
            MgPacket mgPacket = MgPacket.Parse(data);
            if (mgPacket == null)
                return;

            lock (Users)
            {
                if (mgPacket.Type == PacketType.Game)
                {
                    TmPacket gamePacket = new(mgPacket.GetGamePacketData());

                    // Ping/Pong
                    if (gamePacket.HasCommand("Pong"))
                    {
                        ulong pongId = SqCrypto.PolProDataToPolId(from, 0, 0);
                        MgPlayer pongPlayer = Users.Find(e => e.Id == pongId);
                        if (pongPlayer != null)
                            pongPlayer.LastPongTick = Environment.TickCount64;
                    }
                    else
                        Program.Log.Debug($"[{Name}] Got msg: {data}");
                }
                else if (mgPacket.Type == PacketType.Lobby)
                {
                    Program.Log.Debug($"[{Name}] Got msg: {data}");

                    // Lobby Enter
                    if (mgPacket.HasCmd("DE"))
                    {
                        MgPlayer player = mgPacket.GetCmd("DE").GetPlayer();
                        MgPlayer existing = Users.Where((e) => e.Id == player.Id).FirstOrDefault();
                        if (existing != null)
                            existing.Update(player);
                        PlayerUpdate(player, existing == null);

                        string dsResponse = new MgPacketBuilder(PacketType.Lobby).AddCommand("DS", Id).Build();
                        IrcClient.Notice(from, dsResponse);
                    }
                    // PTL Update Data Request
                    else if (mgPacket.HasCmd("DR"))
                    {
                        lock (UpdQueue)
                        {
                            mgPacket.GetCmd("DR").GetParamNumber(0, out int clientUpdCounter);
                            int numUpdates = UpdCounter - clientUpdCounter;

                            // Client ahead (server restarted), reload the PTL file
                            if (numUpdates < 0)
                            {
                                IrcClient.Notice(from, new MgPacketBuilder(PacketType.Lobby).AddCommand("DO").Build());
                                return;
                            }
                            // If client up to date, ignore
                            if (numUpdates == 0)
                                return;
                            // If client is too far behind, reload the PTL file
                            else if (numUpdates > 20)
                            {
                                string doResponse = new MgPacketBuilder(PacketType.Lobby).AddCommand("DO").Build();
                                IrcClient.Notice(from, doResponse);
                            }
                            // Send all updates since sent client counter
                            else
                            {
                                int i = UpdQueueStart;
                                var builder = new MgPacketBuilder(PacketType.Lobby).AddCommand("DD").AddCommand("DN", numUpdates);
                                foreach (string update in UpdQueue)
                                {
                                    if (i >= clientUpdCounter)
                                        builder.AddCommand("DC", i + 1).AddRaw(update);
                                    i++;
                                }
                                string ddResponse = builder.Build();
                                IrcClient.Notice(from, ddResponse);
                                Program.Log.Debug($"UPD Request ({clientUpdCounter})({numUpdates}): {ddResponse}.");
                            }

                        }
                    }
                    // PTL Update, Player Clear
                    else if (mgPacket.HasCmd("PC"))
                    {
                        // Find our removed player
                        mgPacket.GetCmd("PC").GetParamId(0, out ulong playerId);
                        if (playerId != SqCrypto.PolProDataToPolId(from, 0, 0))
                        {
                            Program.Log.Warn($"[{Name}] {from} tried to clear player {playerId:X16}");
                            return;
                        }
                        MgPlayer player = Users.Where((e) => e.Id == playerId).FirstOrDefault();

                        // Delete em
                        if (player != null)
                        {
                            Users.Remove(player);
                            PlayerDelete(player);
                        }
                    }
                    // PTL Update, Player Update
                    else if (mgPacket.HasCmd("PD"))
                    {
                        // Find our removed player
                        MgPlayer fromPacket = mgPacket.GetCmd("PD").GetPlayer();
                        MgPlayer playerToUpdate = Users.Where((e) => e.Id == fromPacket.Id).FirstOrDefault();
                        if (playerToUpdate != null)
                            playerToUpdate.Update(fromPacket);
                        PlayerUpdate(fromPacket, playerToUpdate == null);
                    }
                    // PTL Update, Table Update - (THIS IS SEND BY THE TABLE SERVER)
                    else if (mgPacket.HasCmd("TD"))
                    {
                        // Server sent us a table to update; relay to the room
                        MgTable updatedTable = mgPacket.GetCmd("TD").GetTable();
                        if (!IsOwnTable(from) || updatedTable.Id != SqCrypto.PolProDataToPolId(from, 0, 0))
                        {
                            Program.Log.Warn($"[{Name}] {from} sent an update for table {updatedTable.Id:X16}");
                            return;
                        }
                        TableUpdate(updatedTable);
                    }
                }
            }
        }

        // TMrrrrNN, NN = 1..MaxTables
        private bool IsOwnTable(string polProData)
        {
            string roomData = SqCrypto.PolIdToPolProData(Id);
            if (polProData == null || polProData.Length != 8 || polProData[..6] != roomData[..6])
                return false;
            return int.TryParse(polProData[6..], NumberStyles.HexNumber, null, out int tableNum) && tableNum >= 1 && tableNum <= MaxTables;
        }

        public bool Init()
        {
            // Init this room's entry into the roomlist file
            RoomListFile = PolFileSys.OpenFile(BALANCER_POLID, BALANCER_VOLUME, BALANCER_DOMAIN, $"b/g/RL{FileIndex:D3}", MgConstants.MAX_ROOMS, MgConstants.ROOM_SIZE, MgConstants.ROOM_DATA_OFFSET, MgConstants.ROOM_COUNT_OFFSET);
            RoomFileEntry roomEntry = new()
            {
                Id = Mg.CryptPolId(Id),
                NumPlayers = 0,
                NumPlayers2 = 0,
                NumClosedTables = 0,
                Domain = Domain,
                Volume = Volume,
                GameData = StaticAsciiData,
                IrcChannel = IrcChannel
            };
            ReadOnlySpan<byte> data = MemoryMarshal.Cast<RoomFileEntry, byte>(new ReadOnlySpan<RoomFileEntry>(roomEntry));
            RoomListFile.InsertNewEntry(data);

            // Init the PTL file that stores Player + Table data. File is access is split across these two
            // file pointers.
            PlayerFile = PolFileSys.OpenFile(Id, Volume, Domain, "b/g/PTL", MgConstants.MAX_PLAYERS, MgConstants.PLAYER_SIZE, MgConstants.PLAYER_DATA_OFFSET, MgConstants.PLAYER_COUNT_OFFSET);
            TableFile = PolFileSys.OpenFile(Id, Volume, Domain, "b/g/PTL", MgConstants.MAX_TABLES, MgConstants.TABLE_SIZE, MgConstants.TABLE_DATA_OFFSET, MgConstants.TABLE_COUNT_OFFSET);
            PlayerFile.InitFile(0xC050);

            // Write all the tables into the PTL file
            for (int i = 0; i < Tables.Length; i++)
            {
                Table table = Tables[i];
                var tableEntry = TableFileEntry.Create(table.GetMgTable());
                var tableData = MemoryMarshal.Cast<TableFileEntry, byte>(new ReadOnlySpan<TableFileEntry>(tableEntry));
                TableFile.InsertNewEntry(tableData);
            }

            // Trade server entry
            var tradeEntry = TableFileEntry.Create(TradeServer.CreateListing(TRADE_POLID));
            var tradeData = MemoryMarshal.Cast<TableFileEntry, byte>(new ReadOnlySpan<TableFileEntry>(tradeEntry));
            TableFile.InsertNewEntry(tradeData);

            // Write the updBuff start val
            PolFile file = PolFileSys.OpenFileDirect(Id, Volume, Domain, "b/g/PTL", out object fileLock);
            lock (fileLock)
            {
                var fileStream = file.GetDirectFileStream();
                fileStream.Seek(0x40, System.IO.SeekOrigin.Begin);
                fileStream.Write(BitConverter.GetBytes(0));
                fileStream.Close();
            }
            PolFileSys.CloseFile(file);

            // Start IRC Client
            IrcClient.ConnectAndAuthenticate("127.0.0.1", MgConstants.MG_IRC_PORT);
            //IrcClient.JoinChannel(IrcChannel, channelName => Program.Log.Info($"[{Name}] joined {channelName}"));
            PongTimer = new Timer(_ => CheckPongTimeouts(), null, PONG_CHECK_MS, PONG_CHECK_MS);

            for (int i = 0; i < Tables.Length; i++)
                Tables[i].Init();

            return true;
        }

        private void CheckPongTimeouts()
        {
            try
            {
                lock (Users)
                {
                    long now = Environment.TickCount64;
                    List<MgPlayer> timedOut = Users.Where(e => now - e.LastPongTick > PONG_TIMEOUT_MS).ToList();
                    foreach (MgPlayer player in timedOut)
                    {
                        Program.Log.Info($"[{Name}] {player.Name} timed out");
                        PlayerDelete(player);
                    }
                }
            }
            catch (Exception e)
            {
                Program.Log.Error(e);
            }
        }

        public void PlayerUpdate(MgPlayer player, bool isNew)
        {
            // Add player to the list
            if (isNew)
            {
                player.LastPongTick = Environment.TickCount64;
                Users.Add(player);
            }

            var playerEntry = PlayerFileEntry.Create(player);
            var data = MemoryMarshal.Cast<PlayerFileEntry, byte>(new ReadOnlySpan<PlayerFileEntry>(playerEntry));
            if (isNew)
                PlayerFile.InsertNewEntry(data);
            else
                PlayerFile.UpdateEntryWithId(player.Id, data);

            // Add to the update list
            var pdUpdCommand = player.ToUpdCmd();
            AddUpd(pdUpdCommand);

            UpdateFiles();
        }

        public void PlayerDelete(MgPlayer player)
        {
            // Remove player from list
            Users.Remove(player);
            PlayerFile.DeleteEntryWithId(player.Id);

            // Add to the update list
            var pcUpdCommand = new MgPacketBuilder()
                .AddCommand("PC", player.Id)
                .Build();
            AddUpd(pcUpdCommand);

            UpdateFiles();
        }

        public void TableUpdate(MgTable table)
        {
            // Update file entry
            var tableEntry = TableFileEntry.Create(table);
            var data = MemoryMarshal.Cast<TableFileEntry, byte>(new ReadOnlySpan<TableFileEntry>(tableEntry));
            TableFile.UpdateEntryWithId(table.Id, data);

            // Add to the update list
            var tdUpdCommand = table.ToUpdCmd();
            AddUpd(tdUpdCommand);

            UpdateFiles();
        }

        public void AddUpd(string msg)
        {
            lock (UpdQueue)
            {
                if (UpdQueue.Count >= UpdMaxQueue)
                    UpdQueue.Dequeue();
                UpdQueue.Enqueue(msg);
                UpdCounter++;
                UpdQueueStart = UpdCounter - UpdQueue.Count;

                lock (PtlLock)
                { 
                    PolFile file = PolFileSys.OpenFileDirect(Id, Volume, Domain, "b/g/PTL", out object fileLock);

                    lock (fileLock)
                    {
                        var fileStream = file.GetDirectFileStream();
                        fileStream.Seek(0x40, System.IO.SeekOrigin.Begin);
                        fileStream.Write(BitConverter.GetBytes(UpdCounter));
                        fileStream.Close();
                    }

                    PolFileSys.CloseFile(file);
                }

                Program.Log.Debug($"UPD Msg Added ({UpdQueueStart})({UpdCounter}): {msg}.");
            }
        }

        public void UpdateFiles()
        {
            // Update this room's file entry
            RoomFileEntry roomEntry = new()
            {
                Id = Mg.CryptPolId(Id),
                NumPlayers = (uint)NumPlayers,
                NumPlayers2 = 0,
                NumClosedTables = (uint)NumClosedTables,
                Domain = Domain,
                Volume = Volume,
                GameData = StaticAsciiData,
                IrcChannel = IrcChannel
            };
            ReadOnlySpan<byte> data = MemoryMarshal.Cast<RoomFileEntry, byte>(new ReadOnlySpan<RoomFileEntry>(roomEntry));
            RoomListFile.UpdateEntryWithId(Id, data);

            // Tell the zone to do the same
            ParentZone.UpdatePlayerCount();
        }
    }
}
