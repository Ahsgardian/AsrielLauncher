using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AsrielLauncher.Core;

namespace AsrielLauncher.Services
{
    public class LuaConfigService 
    { 
        public int DetectedLuaFilesCount { get; private set; } = 0;

        public List<string> ScanForLuaFiles(string gameDirectory)
        {
            if (string.IsNullOrWhiteSpace(gameDirectory) || !Directory.Exists(gameDirectory))
            {
                DetectedLuaFilesCount = 0;
                return new List<string>();
            }

            try
            {
                var files = Directory.GetFiles(gameDirectory, "*.lua", SearchOption.AllDirectories).ToList();
                DetectedLuaFilesCount = files.Count;
                return files;
            }
            catch (UnauthorizedAccessException)
            {
                DetectedLuaFilesCount = 0;
                return new List<string>();
            }
        }

        public List<LuaVariable> ParseLuaFile(string filePath)
        {
            var extractedVariables = new List<LuaVariable>();

            if (!File.Exists(filePath)) 
                return extractedVariables;

            var lines = File.ReadAllLines(filePath);
            string pattern = @"^\s*local\s+([\w]+)\s*=\s*([^\s]+)(?:\s+--\s*(.*))?";
            Regex regex = new Regex(pattern, RegexOptions.IgnoreCase);

            foreach (var line in lines)
            {
                Match match = regex.Match(line);
                if (match.Success)
                {
                    string name = match.Groups[1].Value;
                    string value = match.Groups[2].Value;
                    string description = match.Groups[3].Success ? match.Groups[3].Value.Trim() : "Sin descripción";

                    var luaVar = new LuaVariable
                    {
                        Name = name,
                        Value = value,
                        OriginalValue = value,
                        Description = description,
                        FilePath = filePath
                    };

                    extractedVariables.Add(luaVar);
                }
            }

            return extractedVariables;
        }
    }
}
