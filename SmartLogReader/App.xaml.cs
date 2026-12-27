//******************************************************************************************
// Copyright © 2017 Wolfgang Foerster (wolfoerster@gmx.de)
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
using System.IO;
using System.Linq;
using System.Windows;
using System.Threading;
using System.Reflection;
using System.Diagnostics;
using System.Configuration;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Threading;
using SmartLogging;
using SmartLogReader.Common;

namespace SmartLogReader
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private static readonly SmartLogger Log;
        public static Version Version;

        /// <summary>
        /// 
        /// </summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            string theme = "PresentationFramework.Aero;V3.0.0.0;31bf3856ad364e35;component\\themes/aero.normalcolor.xaml";
            //string theme = "/PresentationFramework.Classic;v3.0.0.0;31bf3856ad364e35;Component/themes/classic.xaml";
            //string theme = "/PresentationFramework.Royale;v3.0.0.0;31bf3856ad364e35;Component/themes/royale.normalcolor.xaml";
            //string theme = "/PresentationFramework.Luna;v3.0.0.0;31bf3856ad364e35;Component/themes/luna.normalcolor.xaml";
            //string theme = "/PresentationFramework.Luna;v3.0.0.0;31bf3856ad364e35;Component/themes/luna.homestead.xaml";
            //string theme = "/PresentationFramework.Luna;v3.0.0.0;31bf3856ad364e35;Component/themes/luna.metallic.xaml";
            Uri uri = new Uri(theme, UriKind.Relative);
            Resources.MergedDictionaries.Add(Application.LoadComponent(uri) as ResourceDictionary);
        }

        /// <summary>
        /// 
        /// </summary>
        static App()
        {
            ToolTipService.ShowDurationProperty.OverrideMetadata(typeof(UIElement), new FrameworkPropertyMetadata(30000));
            ToolTipService.ShowOnDisabledProperty.OverrideMetadata(typeof(UIElement), new FrameworkPropertyMetadata(true));

            var assembly = Assembly.GetExecutingAssembly();
            var name = assembly.GetName();
            Version = name.Version;

            LogWriter.Init();
            LogWriter.MinimumLogLevel = GetMinimumLogLevel();
            Log = new SmartLogger();
#if false
#warning TODO: DEACTIVATE THIS TEST CODE !!!
            LogWriter.MinimumLogLevel = LogLevel.Verbose;
            Log.Verbose("Testing Log.Verbose");
            Log.Debug("Testing Log.Debug");
            Log.Information("Testing Log.Information");
            Log.Warning("Testing Log.Warning");
            Log.Error("Testing Log.Error");
            Log.Fatal("Testing Log.Fatal");
#endif
        }

        /// <summary>
        /// If a command line parameter is specified it must be either "/nocheck", "/restart" or a file name. 
        /// "/restart" is used internally during updates. 
        /// "/nocheck" will not check for updates.
        /// </summary>
        public App()
        {
            //--- get the name of the executable and optional parameter
            string[] args = Environment.GetCommandLineArgs();
            string option = args.Length > 1 ? args[1] : null;
            localName = args[0];
            localDir = Path.GetDirectoryName(localName);
            blockingFile = localDir + "\\SmartLogReader.blocking";

            //--- don't start twice
            String myprocessname = Process.GetCurrentProcess().ProcessName;
            int count = Process.GetProcesses().Count(p => p.ProcessName == myprocessname);
            if (count > 1)
            {
                Log.Debug($"found {count} processes with the same name {myprocessname} ==> shutdown");
                Shutdown();
                return;
            }

            string action = option == "/restart" ? "Restarting" : "Starting";
            Log.Debug($"{action} application {localName}, option: '{option}'");

            //--- attach overall exception handler
            DispatcherUnhandledException += MeDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += MeDomainUnhandledException;

            //--- if option is "/nocheck", we're done
            if (option == "/nocheck")
            {
                Log.Debug($"Option '{option}' detected ==> will not check for new version");
                return;
            }

            //--- if option specifies a file name, we're done
            var files = FileFinder.Search(option);
            if (files.Count > 0)
            {
                OpenFileName = option;
                Log.Debug($"File '{option}' will be opened ==> will not check for new version");
                return;
            }

#if false
            //--- so option is either "/restart" or unknown
            if (NeedToRestart())
                Shutdown();
#endif
        }
        public static string OpenFileName;
        string localName, localDir, blockingFile;

        /// <summary>
        /// 
        /// </summary>
        protected override void OnExit(ExitEventArgs e)
        {
            Log.Debug($"Exiting application {localName}");
            base.OnExit(e);
        }

        /// <summary>
        /// 
        /// </summary>
        private static LogLevel GetMinimumLogLevel()
        {
            var str = ConfigurationManager.AppSettings["MinimumLogLevel"];

            if (Enum.TryParse<LogLevel>(str, out LogLevel logLevel))
                return logLevel;

            return LogLevel.Information;
        }

        /// <summary>
        /// 
        /// </summary>
        void MeDomainUnhandledException(object sender, UnhandledExceptionEventArgs args)
        {
            Exception e = (Exception)args.ExceptionObject;
            Log.Error(e.ToString());
            Log.Debug($"args.IsTerminating = {args.IsTerminating}");
            MessageBox.Show(e.Message, "DomainUnhandledException");
        }

        /// <summary>
        /// 
        /// </summary>
        void MeDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs args)
        {
            Exception e = (Exception)args.Exception;
            Log.Error(e.ToString());
            MessageBox.Show(e.Message, "DispatcherUnhandledException");
            args.Handled = true;
        }

        /// <summary>
        /// 
        /// </summary>
        bool NeedToRestart()
        {
            string original = localDir + "\\SmartLogReader.exe";
            string tempName = localDir + "\\SmartLogReaderTemp.exe";

            //--- if this is the temporary executable, we're in the middle of the update
            if (localName.equals(tempName))
            {
                Log.Debug($"About to copy temp file to {original}");
                if (CopyFile(localName, original))
                    Start(original);

                return true;
            }
            else//--- the original executable is running
            {
                //--- if there is a temporary executable, we're nearly finished with the update
                if (File.Exists(tempName))
                {
                    Log.Debug($"About to delete temp file {tempName}");
                    DeleteFile(tempName);
                    UpdateFinished();
                    return false;
                }

                //--- check for new version
                string newName = CheckForNewFile();
                if (newName != null)
                {
                    //--- start the update process
                    Log.Debug($"About to copy new file to {tempName}");
                    if (CopyFile(newName, tempName))
                        Start(tempName);

                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        async void UpdateFinished()
        {
            IsBlocked = false;
            await Task.Run(() => updateFinished());
        }

        void updateFinished()
        {
            //try
            //{
            //	lock (locker)
            //	{
            //		string ids = string.Format("{0}/{1}/{2}", Process.GetCurrentProcess().Id, AppDomain.CurrentDomain.Id, Thread.CurrentThread.ManagedThreadId);
            //		string msg = string.Format("{0}{1}Update finished on '{2}'\r\n", DateTime.Now.ToString("dd-MMM-yy HH:mm:ss.fff "), Utils.FillUp(ids, 12), Environment.MachineName);
            //		File.AppendAllText(@"\\remotecomputer\temp\SmartLogReader.log", msg);
            //	}
            //}
            //catch
            //{
            //}
        }
        private static object locker = new Object();

        /// <summary>
        /// 
        /// </summary>
        void Start(string path)
        {
            Log.Debug($"About to start {Path.GetFileName(path)}");
            Process.Start(path, "/restart");
        }

        /// <summary>
        /// 
        /// </summary>
        string CheckForNewFile()
        {
            if (IsBlocked)
            {
                Log.Debug("Blocking file detected! Will shutdown.");
                Shutdown();
                return null;
            }
            IsBlocked = true;

            FileInfo localInfo = GetFileInfo(localName);
            FileInfo remoteInfo = GetRemoteFileInfo();

            if (remoteInfo != null)
            {
                if (remoteInfo.LastWriteTime > localInfo.LastWriteTime)
                {
                    Log.Debug("Found new version on remote directory");
                    //--- IsBlocked will be set to false in UpdateFinished()
                    return remoteInfo.FullName;
                }

                Log.Debug("No new version on remote directory");
            }

            IsBlocked = false;
            return null;
        }

        /// <summary>
        /// Prevent two instances to update simultaneously.
        /// </summary>
        bool IsBlocked
        {
            get { return File.Exists(blockingFile); }
            set
            {
                if (value == false)
                {
                    Log.Debug("Remove blocking file");
                    Utils.DeleteFile(blockingFile);
                }
                else
                {
                    Log.Debug("Create blocking file");
                    lock (locker)
                    {
                        File.WriteAllText(blockingFile, "Blocking new instances");
                    }
                }
            }
        }

        /// <summary>
        /// 
        /// </summary>
        FileInfo GetRemoteFileInfo()
        {
            string remoteDir = ConfigurationManager.AppSettings["RemoteDir"];
            if (string.IsNullOrWhiteSpace(remoteDir))
            {
                Log.Debug("Did not find RemoteDir in appSettings");
                return null;
            }

            if (!Directory.Exists(remoteDir))
            {
                Log.Debug($"Did not find remote directory >{remoteDir}<");
                return null;
            }

            Log.Debug($"Remote directory is {remoteDir}");
            return GetFileInfo(remoteDir + "\\" + Path.GetFileName(localName));
        }

        /// <summary>
        /// 
        /// </summary>
        FileInfo GetFileInfo(string name)
        {
            if (!File.Exists(name))
            {
                Log.Debug($"File >{name}< does not exist");
                return null;
            }
            try
            {
                FileInfo fileInfo = new FileInfo(name);
                Log.Debug($"LastWriteTime is {fileInfo.LastWriteTime}");
                return fileInfo;
            }
            catch (Exception e)
            {
                Log.Error(e.ToString());
            }
            return null;
        }

        /// <summary>
        /// 
        /// </summary>
        bool CopyFile(string source, string dest)
        {
            while (true)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (Utils.CopyFile(source, dest))
                    {
                        Log.Debug("success");
                        return true;
                    }
                    Sleep();
                }
                string msg = string.Format("could not copy file '{0}' to target '{1}'. Check if target is running. Try again?", source, dest);
                MessageBoxResult res = MessageBox.Show(msg, "Copy File Error", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                    break;
            }
            Log.Debug("cancelled");
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        bool DeleteFile(string source)
        {
            while (true)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (Utils.DeleteFile(source))
                    {
                        Log.Debug("success");
                        return true;
                    }
                    Sleep();
                }
                string msg = string.Format("could not delete file '{0}'. Check if file is running. Try again?", source);
                MessageBoxResult res = MessageBox.Show(msg, "Delete File Error", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (res != MessageBoxResult.Yes)
                    break;
            }
            Log.Debug("cancelled");
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        void Sleep()
        {
            int delay = 50;
            Log.Debug($"Going to sleep for {delay}ms");
            Thread.Sleep(delay);
            Log.Debug("Woke up from sleep");
        }
    }
}
