using Microsoft.Win32;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration.Install;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;

namespace AutovisionExtension
{
    [RunInstaller(true)]
    public partial class Installer : System.Configuration.Install.Installer
    {
        public Installer()
        {
            InitializeComponent();


        }

        protected override void OnAfterInstall(IDictionary savedState)
        {

            //MessageBox.Show("AutovisionExtension installed successfully.");

            string pluginName = "AutovisionExtension.AutovisionPlugin, AutovisionExtension, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";
            //AddPluginInfoToRegistry(pluginName, true);

            base.OnAfterInstall(savedState);

        }
        protected override void OnAfterUninstall(IDictionary savedState)
        {
            MessageBox.Show("AutovisionExtension uninstalled successfully.");
            AddPluginInfoToRegistry("", false);
            base.OnAfterUninstall(savedState);

        }

        override protected void OnBeforeUninstall(IDictionary savedState)
        {
            //MessageBox.Show("AutovisionExtension uninstall starting.");
            //try
            //{
            //    AddPluginInfoToRegistry("", false);
            //}
            //catch (Exception error)
            //{

            //    MessageBox.Show($"Error from exception = {error.Message}");
            //}
            base.OnBeforeUninstall(savedState);
        }

        private static void AddPluginInfoToRegistry(string PluginName, bool add)
        {
            Microsoft.Win32.RegistryKey reg = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\ArionSoftware\CallCRM", true);

            //MessageBox.Show("Adding plugin info to registry: " + (add ? "Adding" : "Removing"));

            if (add)
            {
                if (reg == null)
                {
                    MessageBox.Show("Creating registry key for CallCRM plugin.");
                    reg = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\ArionSoftware\CallCRM",true);
                    //AutovisionExtension.AutovisionPlugin, AutovisionExtension, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
                }
                reg.SetValue("CallCRMPlugin", PluginName);
                //MessageBox.Show("Plugin info added to registry: " + PluginName);
                reg.Close();

            }
            else
            {
                if (reg != null)
                {
                    MessageBox.Show("Removing plugin info from registry.");
                    reg.DeleteValue("CallCRMPlugin");
                    MessageBox.Show("Plugin info removed from registry.");
                    reg.Close();
                }
            }
            


        }

        //public override void Install(IDictionary stateSaver)
        //{
        //    base.Install(stateSaver);


        //    return;

        //    string mainAppPath = Context.Parameters["mainapp"];
        //    string pluginSource = Context.Parameters["targetdir"];



        //    //string mainAppPath = Context.Parameters["mainapp"];
        //    string targetDir = Path.GetDirectoryName(mainAppPath);



        //    File.AppendAllText(@"C:\SetupAutovosion_DebugLog.txt",$"[{DateTime.Now}] mainapp: {mainAppPath}\ntargetdir: {pluginSource}\n");




        //    if (string.IsNullOrEmpty(mainAppPath) || !File.Exists(mainAppPath))
        //    {
        //        throw new InstallException("Main application not found. Plugin cannot be installed.");
        //    }

            

        //    // Example: Copy plugin files to main app folder
        //    //string pluginSource = Context.Parameters["targetdir"]; // where MSI extracted files
        //    foreach (var file in Directory.GetFiles(pluginSource))
        //    {
        //        File.Copy(file, Path.Combine(targetDir, Path.GetFileName(file)), overwrite: true);
        //    }


        //}
    }
}
