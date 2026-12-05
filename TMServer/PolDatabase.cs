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

using MySqlConnector;

namespace Crystal.TetraMaster
{
    // POL "playonline" DB
    class PolDatabase
    {
        public static string HOST = "127.0.0.1";
        public static string PORT = "3306";
        public static string DB_NAME = "playonline";
        public static string USERNAME = "root";
        public static string PASSWORD = "";

        public const ushort CONTENT_CLASS_TM = 2;

        // Ret true if the member's TM content id was updated
        public static bool UpdateCharacter(string polId, uint contentId, string name, string info)
        {
            using MySqlConnection conn = new($"Server={HOST}; Port={PORT}; Database={DB_NAME}; UID={USERNAME}; Password={PASSWORD}");
            try
            {
                conn.Open();
                MySqlCommand cmd = new(@"
                    UPDATE characters
                    SET name = @name, info = @info
                    WHERE (id & 0xFFFFFFFF) = @contentId AND polId = @polId AND contentClass = @contentClass", conn);
                cmd.Parameters.AddWithValue("@contentId", contentId);
                cmd.Parameters.AddWithValue("@polId", polId);
                cmd.Parameters.AddWithValue("@contentClass", CONTENT_CLASS_TM);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@info", info);
                cmd.ExecuteNonQuery();

                // Matched rows, not changed rows
                cmd = new(@"
                    SELECT COUNT(*) FROM characters
                    WHERE (id & 0xFFFFFFFF) = @contentId AND polId = @polId AND contentClass = @contentClass", conn);
                cmd.Parameters.AddWithValue("@contentId", contentId);
                cmd.Parameters.AddWithValue("@polId", polId);
                cmd.Parameters.AddWithValue("@contentClass", CONTENT_CLASS_TM);
                return System.Convert.ToInt64(cmd.ExecuteScalar()) == 1;
            }
            catch (MySqlException e)
            {
                Program.Log.Error(e.ToString());
                return false;
            }
            finally
            {
                conn.Dispose();
            }
        }

        // Ret true if a TM character with this content id exists
        public static bool GetCharacter(uint contentId, out uint subId, out string name, out string info)
        {
            subId = 0;
            name = "";
            info = "";

            using MySqlConnection conn = new($"Server={HOST}; Port={PORT}; Database={DB_NAME}; UID={USERNAME}; Password={PASSWORD}");
            try
            {
                conn.Open();
                MySqlCommand cmd = new(@"
                    SELECT subId, name, info FROM characters
                    WHERE (id & 0xFFFFFFFF) = @contentId AND contentClass = @contentClass
                    LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@contentId", contentId);
                cmd.Parameters.AddWithValue("@contentClass", CONTENT_CLASS_TM);

                using MySqlDataReader reader = cmd.ExecuteReader();
                if (!reader.Read())
                    return false;

                subId = reader.GetUInt32("subId");
                name = reader.GetString("name");
                info = reader.GetString("info");
                return true;
            }
            catch (MySqlException e)
            {
                Program.Log.Error(e.ToString());
                return false;
            }
            finally
            {
                conn.Dispose();
            }
        }
    }
}
