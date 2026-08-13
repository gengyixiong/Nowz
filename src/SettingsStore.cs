using System;
using System.IO;
using System.Runtime.Serialization.Json;

namespace Nowz
{
    internal sealed class SettingsStore
    {
        private readonly string settingsDirectory;
        private readonly string settingsPath;

        public SettingsStore()
            : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nowz"))
        {
        }

        internal SettingsStore(string directory)
        {
            settingsDirectory = directory;
            settingsPath = Path.Combine(settingsDirectory, "settings.json");
        }

        public string SettingsPath
        {
            get { return settingsPath; }
        }

        public AppSettings Load()
        {
            if (!File.Exists(settingsPath)) return AppSettings.CreateDefault();

            try
            {
                using (FileStream stream = File.OpenRead(settingsPath))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                    AppSettings settings = (AppSettings)serializer.ReadObject(stream);
                    settings.EnsureValid();
                    return settings;
                }
            }
            catch
            {
                return AppSettings.CreateDefault();
            }
        }

        public void Save(AppSettings settings)
        {
            Directory.CreateDirectory(settingsDirectory);
            string temporaryPath = settingsPath + ".tmp";

            using (FileStream stream = File.Create(temporaryPath))
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AppSettings));
                serializer.WriteObject(stream, settings);
            }

            File.Copy(temporaryPath, settingsPath, true);
            File.Delete(temporaryPath);
        }
    }
}
