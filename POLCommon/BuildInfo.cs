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

using System.Linq;
using System.Reflection;

namespace Crystal.Common
{
    /// <summary>
    /// The git commit, git branch, and build profile (Debug/Release) of the running server. Anything that wasn't available at build time is "unknown".
    /// </summary>
    public static class BuildInfo
    {
        private const int SHORT_HASH_LENGTH = 10;
        private const string UNKNOWN = "unknown";

        public static readonly string Commit = GetCommit();
        public static readonly string Branch = GetBranch();
        public static readonly string Profile = GetProfile();

        public static string Summary => $"{Commit} ({Branch}) [{Profile}]";

        // The .NET SDK appends the commit to the informational version at build time, ie: "1.0.0+227420b7975f..."
        private static string GetCommit()
        {
            string version = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            int hashStart = (version?.IndexOf('+') ?? -1) + 1;
            if (hashStart == 0)
                return UNKNOWN;

            string commit = version[hashStart..];
            return commit.Length > SHORT_HASH_LENGTH ? commit[..SHORT_HASH_LENGTH] : commit;
        }

        // Added at build time by Directory.Build.targets, missing if a detached HEAD was built
        private static string GetBranch()
        {
            return Assembly.GetEntryAssembly()?.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(metadata => metadata.Key == "BuildBranch")?.Value ?? UNKNOWN;
        }

        private static string GetProfile()
        {
            return Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration ?? UNKNOWN;
        }
    }
}
