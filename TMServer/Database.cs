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

using Crystal.Common.MiniGame;
using Crystal.TetraMaster.Models;
using Crystal.TetraMaster.Tables;
using MySqlConnector;
using Org.BouncyCastle.Bcpg;
using System;
using System.Collections.Generic;
using System.Data;
using static Crystal.TetraMaster.Packets.TmPacket;
using static System.Net.Mime.MediaTypeNames;

namespace Crystal.TetraMaster
{
    class Database
    {
        public static string HOST = "127.0.0.1";
        public static string PORT = "3306";
        public static string DB_NAME = "tetra_master";
        public static string USERNAME = "root";
        public static string PASSWORD = "";
        
        public static GameDataFile? LoadPlayerGameData(ulong polId)
        {
            MySqlCommand cmd;
            GameDataFile? result = null;
            int step = 0;

            using (MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD)))
            {
                try
                    {
                        conn.Open();
                        string query = @"
                            SELECT * FROM characters
                        LEFT JOIN characters_data ON characters.polId = characters_data.polId
                        LEFT JOIN characters_data_cards ON characters.polId = characters_data_cards.polId
                        LEFT JOIN characters_options ON characters.polId = characters_options.polId
                        LEFT JOIN characters_options_rule_settings ON characters.polId = characters_options_rule_settings.polId
                        LEFT JOIN characters_options_table_settings ON characters.polId = characters_options_table_settings.polId
                        WHERE characters.polId = @polId";
                    cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@polId", polId);
                    using MySqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        step++;
                        GameDataHeader header = new()
                        {
                            FileVersion = GameDataFile.FileVersion,
                            GameId = reader.GetUInt32("gameId"),
                            PolId = Mg.CryptPolId(polId),
                            CharaName = reader.GetString("characterName"),
                            HandleId = reader.GetUInt64("linkedHandleId")
                        };

                        step++;
                        GameDataStatsSection charaData = new()
                        {
                            AverageRank = reader.GetUInt32("avgRank"),
                            Money = reader.GetUInt32("money"),
                            CardPower = 1,
                            Guild = reader.GetByte("guild"),
                            NumCards = 5,
                            NumCards2 = 0,
                            PlayersBeaten = reader.GetUInt32("playersBeaten"),
                            BiggestPrize = reader.GetUInt32("biggestPrize"),
                            AveragePrize = reader.GetUInt32("averagePrize"),
                            GrandTotal = reader.GetUInt32("grandTotal"),
                            ConsecutiveWins = reader.GetUInt16("consecutiveWins"),
                            WinningStreak = reader.GetUInt32("winningStreak"),
                            UnkStat1 = reader.GetByte("unk"),
                            NameOfMemorableWin = reader.GetString("nameOfMemorableWin"),
                        };

                        step++;
                        GameDataOptionsSection options = new()
                        {
                            OptCardPlacement = reader.GetByte("cardPlacement"),
                            OptCursor = reader.GetByte("cu"),
                            OptHideRankingName = reader.GetByte("hideRankingName"),
                            OptVibration = reader.GetByte("vibrationEnabled"),
                            OptSeVolume = reader.GetByte("seVolume"),
                            OptBgmVolume = reader.GetByte("bgmVolume"),
                            OptTradeAccRequire = reader.GetByte("acceptTradeRequests"),
                            OptAutoMemberDisplay = reader.GetByte("autoDisplayMembers"),
                            OptAutoChatDisplay = reader.GetByte("autoDisplayChat"),
                            OptChatWindowSize = reader.GetByte("chatWindowSize"),
                            OptChatWindowTransparency = reader.GetByte("chatWindowTransparency"),
                            OptLinkHandles = reader.GetByte("linkHandles"),

                            TetRuleWager = reader.GetUInt32("wager"),
                            TetRuleDoubleUp = reader.GetByte("doubleUp"),
                            TetRuleSpecialTile = reader.GetByte("specialTile"),
                            TetRuleChanceBlock = reader.GetByte("chanceBlock"),
                            TetRuleRotatingBlock = reader.GetByte("rotatingBlock"),
                            TetRuleQuitMode = reader.GetByte("quitMode"),
                            TetRuleTimeLimit = reader.GetByte("timeLimit"),

                            TabObserveType = reader.GetByte("observeType"),
                            TabCardLevelUpper = reader.GetUInt32("cardLevelUpper"),
                            TabCardLevelLower = reader.GetUInt32("cardLevelLower"),
                            TabAUpper = reader.GetUInt32("aUpper"),
                            TabALower = reader.GetByte("aLower"),
                            TabComment = reader.GetUInt32("commentId"),
                            TabHasPassword = reader.GetByte("hasPassword"),
                            TabPassword = reader.GetString("tablePassword"),

                            DeckName1 = reader.GetString("deckName1"),
                            DeckName2 = reader.GetString("deckName2"),

                            BadgeIcon = reader.GetByte("badgeIcon"),
                            VsGames = reader.GetUInt16("vsGames"),
                            VsRating = reader.GetUInt32("vsRating"),
                            PrizePointsAquired = reader.GetUInt32("prizePoints")
                        };

                        // Read in the card data binary, if null we use the empty list
                        byte[] cardDataBuffer = new byte[0x2EE0];
                        if (!reader.IsDBNull("cardListBinary"))
                        {
                            long cardDataReadBytes = reader.GetBytes("cardListBinary", 0, cardDataBuffer, 0, cardDataBuffer.Length);
                            if (cardDataReadBytes != 0x2EE0)
                                throw new Exception("Did not load full card data binary.");
                        }

                        // Fake the cards
                        charaData.NumCards = 10;
                        for (int i = 0; i < charaData.NumCards; i++)
                        {
                            cardDataBuffer[(0xC * i)] = (byte)i; // Portrait
                            cardDataBuffer[(0xC * i) + 2] = 1; // Offense
                            cardDataBuffer[(0xC * i) + 3] = 1; // Type
                            cardDataBuffer[(0xC * i) + 4] = 3; // P Defense
                            cardDataBuffer[(0xC * i) + 5] = 3; // M Defense  
                            cardDataBuffer[(0xC * i) + 6] = 1; // ????
                            cardDataBuffer[(0xC * i) + 7] = 1; // Directions
                            cardDataBuffer[(0xC * i) + 8] = 0xFF; // Deck Index
                        }

                        step++;
                        result = new()
                        {
                            Header = header,
                            Stats = charaData,
                            Options = options,
                            CardData = cardDataBuffer
                        };

                        return result;
                    }
                }
                catch (Exception e)
                {
                    Program.Log.Error($"Failed to read character at step: {step}. E is:\n{e}");
                }
                finally
                {
                    conn.Dispose();
                }
            }

            return result;
        }

        // TODO: newest lastUpdated across player tables, in UTC
        public static DateTime GetPlayerLastUpdated(ulong polId)
        {
            return DateTime.UtcNow;
        }

        // Inserts if missing; keeps the stored guild when GLD is 0
        public static void UpdateInitData(ulong polId, uint gameId, string characterName, int language, int guild)
        {
            using MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD));
            try
            {
                conn.Open();
                MySqlCommand cmd = new(@"
                    INSERT INTO characters (polId, gameId, characterName, language, guild)
                    VALUES (@polId, @gameId, @name, @lang, @guild)
                    ON DUPLICATE KEY UPDATE gameId = VALUES(gameId), characterName = VALUES(characterName), language = VALUES(language), guild = IF(VALUES(guild) != 0, VALUES(guild), guild)", conn);
                cmd.Parameters.AddWithValue("@polId", polId);
                cmd.Parameters.AddWithValue("@gameId", gameId);
                cmd.Parameters.AddWithValue("@name", characterName ?? "");
                cmd.Parameters.AddWithValue("@lang", (byte)Math.Clamp(language, 0, 255));
                cmd.Parameters.AddWithValue("@guild", (byte)Math.Clamp(guild, 0, 255));
                cmd.ExecuteNonQuery();
            }
            catch (MySqlException e)
            {
                Program.Log.Error(e.ToString());
            }
            finally
            {
                conn.Dispose();
            }
        }

        public static void SetDeckName(ulong polid, uint index, string name)
        {
        }


        public static List<Zone> LoadZones()
        {
            MySqlCommand cmd;
            List<Zone> zoneList = new();
            ushort index = 0;

            //Get From DB
            using (MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD)))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT * FROM server_zones";
                    cmd = new MySqlCommand(query, conn);
                    using MySqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        ushort id = reader.GetUInt16("id");
                        string name = reader.GetString("name");
                        string langCode = reader.GetString("langCode");
                        bool isEvent = reader.GetBoolean("isEvent");
                        byte release = reader.GetByte("releaseCode");
                        byte platform = reader.GetByte("platformCode");

                        zoneList.Add(new(index++, id, name, langCode, platform, isEvent));
                    }
                }
                catch (MySqlException e)
                {
                    Program.Log.Error(e.ToString());
                }
                finally
                {
                    conn.Dispose();
                }
            }

            return zoneList;
        }

        public static List<Room> LoadRooms(Zone zone)
        {
            MySqlCommand cmd;
            List<Room> roomList = new();

            //Get From DB
            using (MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD)))
            {
                try
                {
                    conn.Open();
                    string query = "SELECT * FROM server_rooms WHERE zoneId = @zoneId";
                    cmd = new MySqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@zoneId", zone.Id);
                    using MySqlDataReader reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        ulong id = reader.GetUInt64("id");
                        string name = reader.GetString("name");
                        int maxTables = (int)reader.GetUInt32("maxTables");
                        int maxPlayers = (int)reader.GetUInt32("maxPlayers");

                        // Rule info
                        uint wager = reader.GetUInt32("wager");
                        bool doubleUp = reader.GetBoolean("doubleUp");
                        bool specialTiles = reader.GetBoolean("specialTiles");
                        bool chanceBlocks = reader.GetBoolean("chanceBlocks");
                        bool rotatingBlocks = reader.GetBoolean("rotatingBlocks");
                        byte quitMode = reader.GetByte("quitMode");
                        byte timerNum = reader.GetByte("timerNum");
                        TableRules rules = new(wager, doubleUp, specialTiles, chanceBlocks, rotatingBlocks, quitMode, timerNum);

                        bool canModifyRules = reader.GetBoolean("canSetRules");
                        bool vsOnly = reader.GetBoolean("vsOnly");
                        bool chatSuppressed = reader.GetBoolean("supressChat");

                        roomList.Add(new(zone, 2, 0, id, name, maxTables, maxPlayers, rules, canModifyRules, vsOnly, chatSuppressed));
                    }
                }
                catch (MySqlException e)
                {
                    Program.Log.Error(e.ToString());
                }
                finally
                {
                    conn.Dispose();
                }
            }

            return roomList;
        }

        public static bool SaveOptions(ulong playerPolId, int cardPlacement, int cursor, int vibration, int seVolume, int bgmVolume, int acceptTradeRequests, int rankingNameHidden, int autoMemberDisplay, int autoChatDisplay, int numChatLines, int chatTransparency, int linkHandleId)
        {
            string query;
            MySqlCommand cmd;

            using MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD));
            try
            {
                conn.Open();
                query = @"
                    UPDATE characters_options SET 
                        cardPlacement = @Ar,
                        cu = @Cu,
                        vibrationEnabled = @Vi,
                        seVolume = @Se,
                        bgmVolume = @Bgm,
                        acceptTradeRequests = @Per,
                        hideRankingName = @Ran,
                        autoDisplayMembers = @CMD,
                        autoDisplayChat = @CAD,
                        chatWindowSize = @CL,
                        chatWindowTransparency = @CT,
                        linkHandles = @HNSS
                    WHERE 
                        polId = @polId";
                cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@polId", playerPolId);
                cmd.Parameters.AddWithValue("@Ar", cardPlacement);
                cmd.Parameters.AddWithValue("@Cu", cursor);
                cmd.Parameters.AddWithValue("@Vi", vibration);
                cmd.Parameters.AddWithValue("@Se", seVolume);
                cmd.Parameters.AddWithValue("@Bgm", bgmVolume);
                cmd.Parameters.AddWithValue("@Per", acceptTradeRequests);
                cmd.Parameters.AddWithValue("@Ran", rankingNameHidden);
                cmd.Parameters.AddWithValue("@CMD", autoMemberDisplay);
                cmd.Parameters.AddWithValue("@CAD", autoChatDisplay);
                cmd.Parameters.AddWithValue("@CL", numChatLines);
                cmd.Parameters.AddWithValue("@CT", chatTransparency);
                cmd.Parameters.AddWithValue("@HNSS", linkHandleId);
                cmd.ExecuteNonQuery();

                return true;
            }
            catch (MySqlException e)
            {
                Program.Log.Error(e.ToString());
            }
            finally
            {
                conn.Dispose();
            }
            return false;
        }

        public static bool SaveRuleSettings(ulong playerPolId, uint wager, bool doubleUp, bool specialTile, bool chanceBlock, bool rotatingBlock, byte quitType, byte timerId)
        {
            string query;
            MySqlCommand cmd;

            using MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD));
            try
            {
                conn.Open();
                query = @"
                    INSERT INTO characters_options_rule_settings
                        (polId, wager, doubleUp, specialTile, chanceBlock, rotatingBlock, quitMode, timeLimit)
                    VALUES
                        (@polId, @bm, @du, @st, @cb, @ca, @gs, @tl)
                    ON DUPLICATE KEY UPDATE
                        wager = @bm,
                        doubleUp = @du,
                        specialTile = @st,
                        chanceBlock = @cb,
                        rotatingBlock = @ca,
                        quitMode = @gs,
                        timeLimit = @tl";
                cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@polId", playerPolId);
                cmd.Parameters.AddWithValue("@bm", wager);
                cmd.Parameters.AddWithValue("@du", doubleUp);
                cmd.Parameters.AddWithValue("@st", specialTile);
                cmd.Parameters.AddWithValue("@cb", chanceBlock);
                cmd.Parameters.AddWithValue("@ca", rotatingBlock);
                cmd.Parameters.AddWithValue("@gs", quitType);
                cmd.Parameters.AddWithValue("@tl", timerId);
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (MySqlException e)
            {
                Program.Log.Error(e.ToString());
            }
            finally
            {
                conn.Dispose();
            }
            return false;
        }

        public static bool SaveTableSettings(ulong playerPolId, byte observeMode, uint cardLevelLower, uint cardLevelUpper, uint unkLower, uint unkUpper, byte commentId, byte pwdEnable, string password)
        {
            string query;
            MySqlCommand cmd;

            using MySqlConnection conn = new(String.Format("Server={0}; Port={1}; Database={2}; UID={3}; Password={4}", HOST, PORT, DB_NAME, USERNAME, PASSWORD));
            try
            {
                conn.Open();
                query = @"
                    INSERT INTO characters_options_table_settings
                        (polId, observeType, cardLevelLower, cardLevelUpper, aLower, aUpper, commentId, hasPassword, tablePassword)
                    VALUES
                        (@polId, @in, @ll, @lu, @al, @au, @co, @pa, @pw)
                    ON DUPLICATE KEY UPDATE
                        observeType = @in,
                        cardLevelLower = @ll,
                        cardLevelUpper = @lu,
                        aLower = @al,
                        aUpper = @au,
                        commentId = @co,
                        hasPassword = @pa,
                        tablePassword = @pw";
                cmd = new MySqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@polId", playerPolId);
                cmd.Parameters.AddWithValue("@in", observeMode);
                cmd.Parameters.AddWithValue("@ll", cardLevelLower);
                cmd.Parameters.AddWithValue("@lu", cardLevelUpper);
                cmd.Parameters.AddWithValue("@al", unkLower);
                cmd.Parameters.AddWithValue("@au", unkUpper);
                cmd.Parameters.AddWithValue("@co", commentId);
                cmd.Parameters.AddWithValue("@pa", pwdEnable);
                cmd.Parameters.AddWithValue("@pw", password ?? "");
                cmd.ExecuteNonQuery();
                return true;
            }
            catch (MySqlException e)
            {
                Program.Log.Error(e.ToString());
            }
            finally
            {
                conn.Dispose();
            }
            return false;
        }
    }
}
