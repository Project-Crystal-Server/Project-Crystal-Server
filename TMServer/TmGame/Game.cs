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
using Crystal.TetraMaster.Packets;
using Crystal.TetraMaster.Tables;
using System;
using System.Collections.Generic;
using System.Threading;
using static Crystal.TetraMaster.Packets.TmPacket;

namespace Crystal.TetraMaster.TmGame
{
    public class Game
    {
        enum State
        {
            Unknown,
            InitWaitPlayers,
            ComSelect,
            CardSelect,
            StartGame,
            PlayNewRound,
            PlayCardSelect,
            PlayBattleSelect,
            PlayBattle,
            PlayEnd,
            WaitEndDecision
        }

        enum BoardSize
        {
            Size4x4,
            Size5x5
        }

        private readonly Thread GameThread;
        private volatile bool Running = true;

        // Game Info
        Table ParentTable;
        bool ComGame = false;
        uint NumPlayers;

        GamePlayer[] PlayerList = new GamePlayer[3];
        Dictionary<string, GamePlayer> PolId2Player = new();
        uint CurrentNumPlayers = 0;

        private Random Random = new Random();
        TablePlayer[] ObserverList;
        BoardSize CurrentBoardSize;
        TableRules GameRules;
        State GameState = State.InitWaitPlayers;

        // Gameplay
        byte CurrentTurn;
        byte CurrentPlayerIndx;
        
        public Game(Table parent, bool isComGame, uint numPlayers, TableRules rules)
        {
            ParentTable = parent;
            ComGame = isComGame;
            NumPlayers = numPlayers;
            GameRules = rules;


            if (isComGame)
                GameThread = new(new ThreadStart(ComGameLoop));
            else
                GameThread = new(new ThreadStart(GameLoop));
            GameThread.IsBackground = true;
            GameThread.Start();
        }

        private void GameLoop()
        {
            while (Running) {
                switch (GameState)
                {
                    case State.InitWaitPlayers:
                        if (CurrentNumPlayers == NumPlayers)
                        {
                            SendInitDone();
                            if (ComGame)
                                GameState = State.ComSelect;
                            else
                                GameState = State.CardSelect;
                        }
                        break;
                    case State.ComSelect:
                        break;
                    case State.CardSelect:
                        bool ready = true;
                        for (int i = 0; i < CurrentNumPlayers; i++)
                        {
                            if (!PlayerList[i].Quit && !PlayerList[i].CardSelectDone)
                            {
                                ready = false;
                                break;
                            }
                        }
                        if (ready)
                            GameState = State.StartGame;
                        break;
                    case State.StartGame:
                        StartGame();
                        GameState = State.PlayNewRound;
                        break;
                }
                Thread.Sleep(1000);
            }
        }

        private void ComGameLoop()
        {
            while (Running)
            {
                switch (GameState)
                {
                    case State.InitWaitPlayers:
                        if (CurrentNumPlayers == 1)
                            SendInitDone();
                        break;
                    case State.ComSelect:
                        break;
                    case State.CardSelect:
                        bool ready = true;
                        for (int i = 0; i < CurrentNumPlayers; i++)
                        {
                            if (!PlayerList[i].CardSelectDone)
                            {
                                ready = false;
                                break;
                            }
                        }
                        if (ready)
                            GameState = State.StartGame;
                        break;
                    case State.StartGame:
                        StartGame();
                        break;
                }
                Thread.Sleep(1000);
            }
        }

        private void SendInitDone()
        {
            if (ComGame)
            {
                string target = SqCrypto.PolIdToPolProData(PlayerList[0].Id);
                string vsComGameInit = new TmPacketBuilder(0x43, 0x02, 0x00)
                            .Command(new TmGameCommandBuilder("ComGameInit")
                            .Param("RA", 10)
                            .Param("M", 10000)
                            .Param("CP", 500)
                            .Param("S", 1)
                            .Param("R", 1, 1, 1, 1, 1, 1, 0)
                            .End()
                            ).Build();
                ParentTable.TableLobbyChannel.Notice(target, vsComGameInit);
                
            }
            else
            {
                // Seat order
                object[] gameIds = new object[CurrentNumPlayers];
                string[] names = new string[CurrentNumPlayers];
                for (int i = 0; i < CurrentNumPlayers; i++)
                {
                    gameIds[i] = (int)PlayerList[i].GameId;
                    names[i] = PlayerList[i].CharaName ?? "";
                }

                // Wager, special tile, chance block, rotating block, timer, double up, quit mode
                string vsGameInit = new TmPacketBuilder(0x43, 0x01, 0x00)
                            .Command(new TmGameCommandBuilder("VsGameInit")
                            .Param("N", CurrentNumPlayers)
                            .Param("ID", gameIds)
                            .ParamHexStr("CN", names)
                            .Param("R",
                                (int)GameRules.Wager,
                                GameRules.SpecialTile ? 1 : 0,
                                GameRules.ChanceBlock ? 1 : 0,
                                GameRules.RotatingBlock ? 1 : 0,
                                (int)GameRules.TimerId,
                                GameRules.DoubleUp ? 1 : 0,
                                (int)GameRules.QuitMode)
                            .End()
                            ).Build();

                for (int i = 0; i < CurrentNumPlayers; i++)
                {
                    string target = SqCrypto.PolIdToPolProData(PlayerList[i].Id);
                    ParentTable.TableLobbyChannel.Notice(target, vsGameInit);
                }
            }

        }

        private void StartGame()
        {
            if (CurrentNumPlayers == 2)
            {
            }

            int startingPlayer = Random.Next() % (int)CurrentNumPlayers;
            int numBlocks = 3;
            int numEvents = 3;

            for (int i = 0; i < CurrentNumPlayers; i++)
            {
                string target = SqCrypto.PolIdToPolProData(PlayerList[i].Id);
                string startGame = new TmPacketBuilder(0x43, 0x08, 0x00)
                            .Command(new TmGameCommandBuilder("StartData")
                            .Param("S", startingPlayer)
                            .Param("B", numBlocks)
                            .Param("E", numEvents)
                            .End()
                            ).Build();
                ParentTable.TableLobbyChannel.Notice(target, startGame);
            }
        }

        public int AddPlayer(ulong id, uint gameId, int domain, int volume, int handleId, string charaName, string handleName)
        {
            lock (this) {
                if (NumPlayers > 3)
                    return -1;

                GamePlayer player = new(id, gameId, handleId, charaName, handleName);
                    //TableDb.LoadGamePlayer(id, domain, volume);
                if (player == null)
                    return -2;

                PlayerList[CurrentNumPlayers++] = player;
                PolId2Player[SqCrypto.PolIdToPolProData(id)] = player;
            }

            return 1;
        }

        public void ReceivePacket(string from, TmPacket packet)
        {
            if (packet.HasCommand("Quit"))
            {
                if (PolId2Player.TryGetValue(from, out GamePlayer quitter))
                    PlayerQuit(quitter);
                return;
            }

            switch (GameState)
            {
                case State.InitWaitPlayers:
                    break;
                case State.ComSelect:
                    break;
                case State.CardSelect:
                    if (packet.HasCommand("CardSelect"))
                    {
                        if (PolId2Player.TryGetValue(from, out GamePlayer player))
                            PlayerSelectedCards(player, packet);
                    }    
                    break;
            }
        }

        public void DropPlayer(ulong id)
        {
            if (PolId2Player.TryGetValue(SqCrypto.PolIdToPolProData(id), out GamePlayer player))
                PlayerQuit(player);
        }

        public void Stop()
        {
            EndGame();
        }

        private void PlayerQuit(GamePlayer player)
        {
            int seat;
            int remaining = 0;
            lock (this)
            {
                if (player.Quit)
                    return;
                player.Quit = true;

                seat = Array.IndexOf(PlayerList, player);
                for (int i = 0; i < CurrentNumPlayers; i++)
                {
                    if (!PlayerList[i].Quit)
                        remaining++;
                }
            }

            // Quitter
            string quitAns = new TmPacketBuilder(0x43, 0x05, 0x00)
                        .Command(new TmGameCommandBuilder("Quit")
                        .Param("No", seat)
                        .End()
                        ).Build();
            ParentTable.TableLobbyChannel.Notice(SqCrypto.PolIdToPolProData(player.Id), quitAns);

            // Others
            string getAway = new TmPacketBuilder(0x43, 0x23, 0x00)
                        .Command(new TmGameCommandBuilder("GetAway")
                        .Param("P", seat)
                        .End()
                        ).Build();
            for (int i = 0; i < CurrentNumPlayers; i++)
            {
                if (!PlayerList[i].Quit)
                    ParentTable.TableLobbyChannel.Notice(SqCrypto.PolIdToPolProData(PlayerList[i].Id), getAway);
            }

            if (remaining < 2)
                EndGame();
        }

        private void EndGame()
        {
            Running = false;
            ParentTable.EndGame(this);
        }

        private void PlayerSelectedCards(GamePlayer player, TmPacket packet)
        {
            lock (this)
            {
                if (player.CardSelectDone)
                    return;

                // Load hand
                TmGameCommand cardSelect = packet.GetCommand("CardSelect");
                cardSelect.GetParamNumber("C", 0, out int numCards);
                numCards = Math.Min(numCards, player.CurrentHand.Length);
                for (int i = 0; i < numCards; i++)
                {
                    TmGameCommand card = packet.GetCommand($"N{i}");
                    if (card == null)
                        continue;
                    card.GetParamNumber("D", 0, out int portrait);
                    card.GetParamNumber("D", 1, out int offense);
                    card.GetParamNumber("D", 2, out int type);
                    card.GetParamNumber("D", 3, out int pDefense);
                    card.GetParamNumber("D", 4, out int mDefense);
                    card.GetParamNumber("D", 5, out int directions);
                    player.CurrentHand[i] = new GameCard
                    {
                        Portrait = (ushort)portrait,
                        Offense = (byte)offense,
                        Type = (byte)type,
                        PhysicalDefense = (byte)pDefense,
                        MagicalDefense = (byte)mDefense,
                        Directions = (byte)directions
                    };
                }
                player.CardSelectDone = true;
            }

            // Seat order
            object[] done = new object[CurrentNumPlayers];
            for (int i = 0; i < CurrentNumPlayers; i++)
                done[i] = PlayerList[i].CardSelectDone ? 1 : 0;

            // Inform other players cards were selected
            for (int i = 0; i < CurrentNumPlayers; i++)
            {
                string target = SqCrypto.PolIdToPolProData(PlayerList[i].Id);
                string cardSelectSend = new TmPacketBuilder(0x43, 0x07, 0x00)
                            .Command(new TmGameCommandBuilder("CardSelect")
                            .Param("Ans", done)
                            .Param("Ok", PlayerList[i].Id == player.Id ? 1 : 0)
                            .End()
                            ).Build();
                ParentTable.TableLobbyChannel.Notice(target, cardSelectSend);
            }
        }

        public void UpdateBoard()
        {

        }
    }
}
