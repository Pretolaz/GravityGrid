using System;
using System.IO;
using System.Text.Json;
using GravityGrid.Models;

namespace GravityGrid.Services
{
    public class SettingsService
    {
        private readonly string _filePath;
        private AppSettings? _currentSettings;

        public SettingsService()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string folder = Path.Combine(appData, "GravityGrid");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            _filePath = Path.Combine(folder, "settings.json");
        }

        public AppSettings Load()
        {
            if (_currentSettings != null) return _currentSettings;

            if (File.Exists(_filePath))
            {
                try
                {
                    string json = File.ReadAllText(_filePath);
                    _currentSettings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
                catch
                {
                    _currentSettings = new AppSettings();
                }
            }
            else
            {
                _currentSettings = new AppSettings();
            }

            return _currentSettings;
        }

        public void Save(AppSettings settings)
        {
            _currentSettings = settings;
            string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json);
        }
    }
}
