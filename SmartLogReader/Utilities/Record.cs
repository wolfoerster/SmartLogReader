//******************************************************************************************
// Copyright © 2017 - 2025 Wolfgang Foerster (wolfoerster@gmx.de)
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

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Windows.Data;
using System.Windows.Media;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SmartLogging;
using SmartLogReader.Common;

namespace SmartLogReader
{
    /// <summary>
    /// 
    /// </summary>
    public class Record : Notifier
    {
        private static readonly SolidColorBrush blackBrush;

        static Record()
        {
            blackBrush = new SolidColorBrush(Color.FromRgb(34, 34, 34));
            blackBrush.Freeze();
        }

        /// <summary>
        /// 
        /// </summary>
        public Record(LogEntry entry)
        {
            TimeString = entry.Time;
            LevelString = entry.Level;
            ConnId = entry.ThreadId;
            Class = entry.Context;
            Method = entry.Method;
            Message = entry.Message;

            if (entry is LogEntryJson jsonEntry)
                Json = jsonEntry.Json;
        }

        /// <summary>
        /// 
        /// </summary>
        public JObject Json { get; set; }

        /// <summary>
        /// The record time in UTC.
        /// </summary>
        public DateTime UtcTime { get; protected set; }

        /// <summary>
        /// 
        /// </summary>
        public string Class { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public string Method { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public LogLevel Level { get; protected set; }

        /// <summary>
        /// 
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public ulong RecordNum { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public override bool Equals(object obj)
        {
            if (obj is Record record)
                return record.TimeString == this.TimeString
                    && record.ConnId == this.ConnId
                    && record.Level == this.Level
                    && record.Class == this.Class
                    && record.Method == this.Method
                    && record.Message == this.Message;

            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        public override int GetHashCode()
        {
            int GetHashCode(object obj) => obj == null ? 0 : obj.GetHashCode();

            return GetHashCode(TimeString) ^ GetHashCode(ConnId) ^ GetHashCode(Level)
                ^ GetHashCode(Class) ^ GetHashCode(Method) ^ GetHashCode(Message);
        }

        /// <summary>
        /// On set, the string is assumed to hold the time in UTC.
        /// On get, it will return the local time.
        /// </summary>
        public string TimeString
        {
            get { return timeString; }
            set
            {
                if (value == null)
                    return;

                timeString = value.Replace(',', '.');

                if (timeString.IsDateTimeOffset(out var timeOffset))
                {
                    UtcTime = timeOffset.UtcDateTime;
                    timeString = timeOffset.LocalDateTime.ToStringN();
                }
                else
                {
                    timeString = timeString.Replace('T', ' ');
                    timeString = timeString.Replace('Z', ' ');

                    if (DateTime.TryParse(timeString, out DateTime time))
                    {
                        UtcTime = DateTime.SpecifyKind(time, DateTimeKind.Utc);
                        time = UtcTime.ToLocalTime();
                        //--- even if the log file has more than 3 digits for the seconds, 
                        //--- the resolution will not be higher than a millisecond!!!
                        timeString = time.ToStringN();
                    }
                }
            }
        }
        string timeString;

        /// <summary>
        /// 
        /// </summary>
        public string TimeDiffString => timeString == null ? null : (this.UtcTime - GetZeroTime()).TotalMilliseconds.ToString("F0");

        public Func<DateTime> GetZeroTime { get; set; }// = () => zeroTime;

        //private static readonly DateTime zeroTime = DateTime.UtcNow;

        /// <summary>
        /// 
        /// </summary>
        public string ConnId { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public string LevelString
        {
            get { return levelString; }
            set
            {
                levelString = value;
                if (Enum.TryParse(value, true, out LogLevel level))
                    Level = level;
                else
                    Level = TryParseLevel(value);
            }
        }

        public static LogLevel TryParseLevel(string value)
        {
            if (value == null)
                return LogLevel.None;

            if (value.contains("verbose") || value.contains("trace"))
                return LogLevel.Verbose;

            if (value.contains("dbg") || value.contains("debug"))
                return LogLevel.Debug;

            if (value.contains("inf") || value.contains("info"))
                return LogLevel.Information;

            if (value.contains("wrn") || value.contains("warn"))
                return LogLevel.Warning;

            if (value.contains("err"))
                return LogLevel.Error;

            if (value.contains("ftl") || value.contains("fatal"))
                return LogLevel.Fatal;

            return LogLevel.None;
        }

        string levelString;

        /// <summary>
        /// Shows up in QuickFilterDialog.
        /// </summary>
        public string ShortMessage
        {
            get { return FirstLine(Message); }
        }

        /// <summary>
        /// Shows up as tooltip.
        /// </summary>
        public string MessageToolTip
        {
            get { return string.IsNullOrEmpty(Message) ? "no message" : JsonMessage; }
        }

        /// <summary>
        /// Shows up in the main list.
        /// </summary>
        public string ShortString
        {
            get { return GetPrefix(false) + FirstLine(Message); }
        }

        /// <summary>
        /// Shows up in the DetailsWindow and the clipboard.
        /// </summary>
        public string LongString
        {
            get
            {
                if (Json != null)
                    return Json.ToString(Formatting.Indented);

                return GetPrefix(true) + JsonMessage;
            }
        }

        private string JsonMessage
        {
            get
            {
                if (Message.StartsWith("{"))
                    return Beautify(Message);

                return Message;
            }
        }

        private static string Beautify(string json)
        {
            try
            {
                var jToken = JValue.Parse(json);
                return jToken.ToString(Formatting.Indented);
            }
            catch (Exception exception)
            {
                Trace.WriteLine(exception.ToString());
            }

            return json;
        }

        /// <summary>
        /// 
        /// </summary>
        private string GetPrefix(bool showAll)
        {
            StringBuilder sb = new StringBuilder();

            if (showAll || ShowTime)
                sb.Append(Align(TimeString, AmountOfTime, showAll));

            if (ShowTimeDiff)
                sb.Append(Align(TimeDiffString, AmountOfTimeDiff, showAll));

            if (showAll || ShowThreadIds)
                sb.Append(Align(ConnId, AmountOfThreadIds, showAll));

            if (showAll || ShowLevel)
                sb.Append(Align(LevelString, AmountOfLevel, showAll, true));

            if (showAll || ShowLogger)
                sb.Append(Align(Class, AmountOfLogger, showAll));

            if (showAll || ShowMethod)
                sb.Append(Align(Method, AmountOfMethod, showAll));

            return sb.ToString();
        }

        public static bool ShowTime = true;
        public static bool ShowTimeDiff = false;
        public static bool ShowThreadIds = false;
        public static bool ShowLevel = false;
        public static bool ShowLogger = true;
        public static bool ShowMethod = true;

        public static int AmountOfTime = 12;
        public static int AmountOfTimeDiff = 6;
        public static int AmountOfThreadIds = 9;
        public static int AmountOfLevel = 3;
        public static int AmountOfLogger = 23;
        public static int AmountOfMethod = 23;

        /// <summary>
        /// 
        /// </summary>
        private string Align(string str, int length, bool showAll, bool fromStart = false)
        {
            if (str == null)
                return "";

            if (!showAll)
            {
                if (str.Length > length)
                {
                    if (fromStart)
                        str = str.Substring(0, length);
                    else
                        str = str.Substring(str.Length - length);
                }

                if (str.Length < length)
                {
                    StringBuilder sb = new StringBuilder(str);
                    int maxi = length - str.Length;

                    for (int i = 0; i < maxi; i++)
                        sb.Append(" ");

                    str = sb.ToString();
                }
            }

            return str + "  ";
        }

        /// <summary>
        /// 
        /// </summary>
        public override string ToString()
        {
            return ShortString;
        }

        /// <summary>
        /// 
        /// </summary>
        string FirstLine(string str)
        {
            if (str == null)
                return string.Empty;

            int cr = str.IndexOf('\r');
            int lf = str.IndexOf('\n');
            int limit = 240;

            //--- index not found?
            if (cr < 0 && lf < 0)
            {
                if (str.Length > limit)
                    return str.Substring(0, limit);

                return str;
            }

            //--- take the smaller index
            int index = cr < lf ? cr : lf;

            //--- if this is invalid, take the other
            if (index < 0)
                index = cr < 0 ? lf : cr;

            return str.Substring(0, Math.Min(limit, index));
        }

        /// <summary>
        /// 
        /// </summary>
        public bool Contains(string text)
        {
            if (Message != null && Message.contains(text))
                return true;

            if (timeString != null && timeString.contains(text))
                return true;

            if (Class != null && Class.contains(text))
                return true;

            if (levelString != null && levelString.contains(text))
                return true;

            if (ConnId != null && ConnId.contains(text))
                return true;

            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        public Brush Background
        {
            get
            {
                var brush = blackBrush;

                if (ColorSpecs != null)
                {
                    foreach (var colorSpec in ColorSpecs)
                    {
                        if (colorSpec.Test(this))
                        {
                            brush = ColorBox.GetBrush(colorSpec.ColorIndex);
                            break;
                        }
                    }
                }

                return brush;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        public bool IsSelected
        {
            get { return isSelected; }
            set
            {
                if (isSelected != value)
                {
                    isSelected = value;
                    OnPropertyChanged();
                    OnPropertyChanged("Background");
                }
            }
        }
        private bool isSelected;

        /// <summary>
        /// 
        /// </summary>
        static public ColorSpecCollection ColorSpecs { get; set; }

        /// <summary>
        /// 
        /// </summary>
        static public ColorSpecCollection GetDefaultColorSpecs()
        {
            ColorSpec newSpec(string logLevel, int colorIndex)
                => new ColorSpec() { PropertyIndex = 2, OpCodeIndex = 0, ExpectedValue = logLevel, ColorIndex = colorIndex };

            ColorSpecCollection colorSpecs = new ColorSpecCollection
            {
                newSpec("Verbose", 0),
                newSpec("Debug", 1),
                newSpec("Information", 2),
                newSpec("Warning", 3),
                newSpec("Error", 4),
                newSpec("Fatal", 5),
            };

            return colorSpecs;
        }
    }

    public class RecordCollection : List<Record>
    {
        public RecordCollection()
        {
        }

        public RecordCollection(IEnumerable<Record> collection)
            : base(collection)
        {
        }

        public RecordCollection(List<Record> collection)
            : base(collection)
        {
        }

        public DateTime UtcTime0 { get; set; }

        public new void Add(Record record)
        {
            record.GetZeroTime = () => UtcTime0;
            base.Add(record);
        }
    }

    public class RecordsView : ListCollectionView
    {
        private readonly RecordCollection records;

        public RecordsView(IList list)
            : base(list)
        {
            records = list as RecordCollection;
        }

        public RecordCollection Records => records;
    }
}
