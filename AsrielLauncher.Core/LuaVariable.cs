using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AsrielLauncher.Core
{
    public class LuaVariable : INotifyPropertyChanged
    {
        // Campos privados
        private string _name = "";
        private string _value = "";
        private string _originalValue = "";
        private string _description = "";
        private string _filePath = "";

        // Propiedades públicas con Data Binding
        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string Value
        {
            get => _value;
            set { _value = value; OnPropertyChanged(); }
        }

        public string OriginalValue
        {
            get => _originalValue;
            set { _originalValue = value; OnPropertyChanged(); }
        }

        public string Description
        {
            get => _description;
            set { _description = value; OnPropertyChanged(); }
        }

        public string FilePath
        {
            get => _filePath;
            set { _filePath = value; OnPropertyChanged(); }
        }

        // Implementación de INotifyPropertyChanged para WPF
        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}