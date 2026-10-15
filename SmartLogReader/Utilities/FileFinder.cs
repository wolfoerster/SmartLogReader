//******************************************************************************************
// Copyright © 2017 - 2026 Wolfgang Foerster (wolfoerster@gmx.de)
//
// This file is part of the SmartLogReader project which can be found on github.com
//
// SmartLogReader is free software: you can redistribute it and/or modify it under the terms 
// of the GNU General Public License as published by the Free Software Foundation, 
// either version 3 of the License, or (at your option) any later version.
// 
// SmartLogReader is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; 
// without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. 
// See the GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <http://www.gnu.org/licenses/>.
//******************************************************************************************

using System.Collections.Generic;
using System.IO;

namespace SmartLogReader
{
    internal static class FileFinder
    {
        public static List<string> Search(string fileName, bool removeArchives = false)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return new List<string>();

            var files = GetFiles(fileName);
            if (files.Count == 0)
                return files;

            if (removeArchives)
            {
                var i = files.IndexOf(fileName);
                if (i > 0)
                    files.RemoveRange(0, i);
            }
    
            return files;
        }

        private static List<string> GetFiles(string fileName)
        {
            var dir = Path.GetDirectoryName(fileName);
            var ext = Path.GetExtension(fileName);
            var name = Path.GetFileNameWithoutExtension(fileName);
            var baseName = SplitName(name, out _);
            var result = new List<string>();
            var list = new List<string>();

            var files = Directory.GetFiles(dir, baseName + ext);
            if (files.Length == 1)
                result.Add(files[0]);

            files = Directory.GetFiles(dir, baseName + "_??" + ext);
            if (files.Length == 0)
                return result;

            foreach (var file in files)
            {
                SplitName(Path.GetFileNameWithoutExtension(file), out var n);
                if (n > -1)
                    list.Add(file);
            }

            list.Sort((file1, file2) =>
            {
                SplitName(Path.GetFileNameWithoutExtension(file1), out var n1);
                SplitName(Path.GetFileNameWithoutExtension(file2), out var n2);
                return n1.CompareTo(n2);
            });

            result.AddRange(list);
            return result;
        }

        private static string SplitName(string name, out int number)
        {
            if (name.Length < 4 || name[name.Length - 3] != '_')
            {
                number = -1;
                return name;
            }

            var sub = name.Substring(name.Length - 2);
            if (!int.TryParse(sub, out number))
            {
                number = -1;
                return name;
            }

            return name.Substring(0, name.Length - 3);
        }
    }
}
