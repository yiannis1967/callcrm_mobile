using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace AutovisionExtension
{
    /// <summary>
    /// Interaction logic for AutovisionExtensionSettings.xaml
    /// </summary>
    public partial class AutovisionExtensionSettings : Window
    {

        public string SettingsJson { get; private set; }
        public AutovisionExtensionSettings(string settingsJson)
        {
            SettingsJson = settingsJson;
            Settings = new Settings();


            if(!string.IsNullOrWhiteSpace(settingsJson))
            {
                try
                {
                    Settings = Newtonsoft.Json.JsonConvert.DeserializeObject<Settings>(settingsJson);
                }
                catch (Exception error)
                {

                    
                }
                
            }
            DataContext = Settings;
            InitializeComponent();
        }

        Settings Settings;
        public AutovisionExtensionSettings()
        {
            InitializeComponent();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SettingsJson= Newtonsoft.Json.JsonConvert.SerializeObject(Settings);

            base.OnClosing(e);
        }
    }


    /// <MetaDataID>{7a20b010-e3bb-42fb-a986-5e03656e2d7a}</MetaDataID>
    public class Settings
    {
        public string ApiKey { get; set; }

        public string KTEOID { get; set; }

        public bool AutoVisionAppoitmentsEnable { get; set; }

        public string InitiateAI { get; set; }

    }
}
