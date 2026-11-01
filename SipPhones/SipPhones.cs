using Microsoft.Win32;
using NAudio.CoreAudioApi;
using Serilog;
using SipPhones.Interop;
using System;
using System.IO;
using System.Linq;

namespace SipPhones
{
    public class SipPhonesHelper
    {


        private static bool _loggingEnabled;
        private static bool _loggerInitialized;

        public static void InitializeLogging()
        {
            if (_loggerInitialized)
                return;

            _loggerInitialized = true;

            _loggingEnabled = IsLoggingEnabled();

            if (!_loggingEnabled)
                return;

            string logFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "arionsoftware", "callcrm");

            Directory.CreateDirectory(logFolder);

            string logFile = Path.Combine(logFolder, "call_status.txt");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Async(a => a.File(
                    logFile,
                    shared: true,
                    outputTemplate:
                    "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}"))
                .CreateLogger();
        }
        private static bool IsLoggingEnabled()
        {
            try
            {
                bool ret_val = false;
                using (var reg_value = Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM"))
                {
                    if (reg_value == null)
                    {

                        Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM", true);
                        if (reg != null)
                        {

                            reg.SetValue("LogFileName", Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + @"\arionsoftware\callcrm\call_status.txt");
                            reg.SetValue("CreateLogs", 0);
                        }

                        return false;
                    }
                    else
                    {
                        var value = reg_value.GetValue("CreateLogs");
                        ret_val = value != null;
                    }


                    return ret_val;
                }
            }
            catch
            {
                return false;
            }
        }
        public static void KeepLogFile(string text, string title = "")
        {
            if (_loggingEnabled == false)
                return;

            Log.Information("{Text}", text);

        }
    }
}