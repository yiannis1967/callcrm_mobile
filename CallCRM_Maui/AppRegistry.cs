using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace CallCRM_Maui
{
    public class AppRegistry
    {
        static string _ApplicationName;
        public static string ApplicationName
        {
            get
            {
                return _ApplicationName;
            }
            set
            {
                if (_ApplicationName != value)
                {
                    _ApplicationName = value;
                    Refresh();
                }

            }
        }


        public static string AppConfigFolder
        {
            get
            {

                string oldappsfolder = System.Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                oldappsfolder += "\\arionsoftware\\" + ApplicationName;
                string appsFolder = System.Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                appsFolder += "\\arionsoftware\\" + ApplicationName;
                if (!System.IO.Directory.Exists(appsFolder))
                    System.IO.Directory.CreateDirectory(appsFolder);

                try
                {
                    if (System.IO.Directory.Exists(oldappsfolder))
                    {
                        foreach (string fileName in Directory.GetFiles(oldappsfolder, "*.*", SearchOption.AllDirectories))
                        {
                            //MessageBox.Show("App registry "+fileName);
                            File.Copy(fileName, fileName.Replace(oldappsfolder, appsFolder), true);
                        }
                        //MessageBox.Show("App registry to delete the - " + oldappsfolder);
                        Directory.Delete(oldappsfolder, true);
                        //MessageBox.Show("App registry Delveted " + oldappsfolder);

                    }
                }
                catch (Exception error)
                {

                }



                return appsFolder;
            }
        }

        public static void Refresh()
        {
            _Doc = null;
        }
        static System.Xml.XmlDocument _Doc;
        static System.Xml.XmlElement DocElement
        {
            get
            {
                if (_Doc != null)
                    return _Doc.DocumentElement;



                string appsFolder = System.Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                appsFolder += "\\arionsoftware\\" + ApplicationName;
                if (!System.IO.Directory.Exists(appsFolder))
                    System.IO.Directory.CreateDirectory(appsFolder);

                string path = appsFolder + string.Format("\\{0}.config.xml", ApplicationName);
                if (!System.IO.File.Exists(path))
                {
                    _Doc = new XmlDocument();
                    _Doc.LoadXml("<Main/>");
                    _Doc.Save(path);
                    _Doc = new XmlDocument();
                    _Doc.Load(path);
                }
                else
                {
                    _Doc = new XmlDocument();

                    _Doc.Load(path);

                }
                return _Doc.DocumentElement;
            }


        }
        public static AppRegistryKey CreateSubKey(string subkey)
        {

            System.Xml.XmlElement currentElement = DocElement;
            foreach (string keyName in subkey.Split('\\'))
            {
                if (string.IsNullOrWhiteSpace(keyName))
                    continue;

                string verifiedKeyName = "";
                try
                {
                    verifiedKeyName = XmlConvert.VerifyName(keyName);
                }
                catch (Exception error)
                {
                    verifiedKeyName = XmlConvert.EncodeName(keyName);
                }

                System.Xml.XmlElement element = GetElement(currentElement, verifiedKeyName);
                if (element == null)
                    element = currentElement.AppendChild(currentElement.OwnerDocument.CreateElement(verifiedKeyName)) as System.Xml.XmlElement;
                currentElement = element;


            }
            currentElement.OwnerDocument.Save(currentElement.OwnerDocument.BaseURI.Substring(8));
            return new AppRegistryKey(currentElement);
        }
        internal static System.Xml.XmlElement GetElement(System.Xml.XmlElement element, string name)
        {
            foreach (System.Xml.XmlNode subNode in element.ChildNodes)
            {
                if (subNode.Name.ToLower() == name.ToLower())
                    return subNode as System.Xml.XmlElement;
            }
            return null;
        }

        public static AppRegistryKey OpenSubKey(string subkey, bool write)
        {
            AppRegistryKey appReg = OpenSubKey(subkey);
            if (appReg == null && write)
                appReg = CreateSubKey(subkey);

            return appReg;

        }

        public static AppRegistryKey OpenSubKey(string subkey)
        {
            System.Xml.XmlElement currentElement = DocElement;
            foreach (string keyName in subkey.Split('\\'))
            {
                if (string.IsNullOrWhiteSpace(keyName))
                    continue;
                string verifiedKeyName = "";
                try
                {
                    verifiedKeyName = XmlConvert.VerifyName(keyName);
                }
                catch (Exception error)
                {
                    verifiedKeyName = XmlConvert.EncodeName(keyName);
                }

                System.Xml.XmlElement element = GetElement(currentElement, verifiedKeyName);
                if (element == null)
                    return null;
                currentElement = element;
            }

            //AppRegistry
            return new AppRegistryKey(currentElement);
        }
    }

    public interface IAppRegistryKey
    {
        void SetValue(string name, object value);
        object GetValue(string name);



    }
    public class AppRegistryKey : IAppRegistryKey
    {

        public List<AppRegistryKey> SubKeys
        {
            get
            {
                List<AppRegistryKey> subKeys = new List<AppRegistryKey>();
                foreach (var node in DocElement.ChildNodes)
                {
                    if (node is XmlElement)
                    {
                        if ((node as XmlElement).Name.IndexOf("V_") == 0 && !string.IsNullOrWhiteSpace((node as XmlElement).GetAttribute("Type")))
                            continue;
                        subKeys.Add(new AppRegistryKey(node as XmlElement));
                    }
                }
                return subKeys;
            }
        }
        System.Xml.XmlElement DocElement;
        internal AppRegistryKey(System.Xml.XmlElement docElement)
        {
            DocElement = docElement;
        }


        public void SetValue(string name, object value)
        {
            name = "V_" + name;
            System.Xml.XmlElement element = AppRegistry.GetElement(DocElement, name); ;
            if (element == null)
            {
                element = DocElement.AppendChild(DocElement.OwnerDocument.CreateElement(name)) as System.Xml.XmlElement;
            }
            element.SetAttribute("Value", value.ToString());
            element.SetAttribute("Type", value.GetType().FullName);
            try
            {
                element.OwnerDocument.Save(element.OwnerDocument.BaseURI.Substring(8));
            }
            catch (Exception error)
            {

                throw;
            }

        }
        public object GetValue(string name)
        {
            name = "V_" + name;
            System.Xml.XmlElement element = AppRegistry.GetElement(DocElement, name);
            if (element == null)
                return null;

            string stringValue = element.GetAttribute("Value");
            string valueType = element.GetAttribute("Type");
            if (valueType == typeof(string).FullName)
                return stringValue;

            if (valueType == typeof(int).FullName)
            {
                int intValue = 0;
                int.TryParse(stringValue, out intValue);
                return intValue;
            }

            if (valueType == typeof(long).FullName)
            {
                long longValue = 0;
                long.TryParse(stringValue, out longValue);
                return longValue;
            }

            if (valueType == typeof(bool).FullName)
            {
                bool boolValue = false;
                bool.TryParse(stringValue, out boolValue);
                return boolValue;
            }
            return null;
        }
    }
}
