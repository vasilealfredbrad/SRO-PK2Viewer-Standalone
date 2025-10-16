using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using SRO.PK2API;

namespace SRO.PK2Viewer.ViewModels
{
    /// <summary>
    /// View model for file items in the PK2 archive
    /// </summary>
    public class FileItemViewModel : INotifyPropertyChanged
    {
        private readonly Pk2File _pk2File;
        private string _name;
        private string _fullPath;
        private uint _size;
        private string _sizeText;
        private string _icon;

        public FileItemViewModel(Pk2File pk2File)
        {
            _pk2File = pk2File ?? throw new ArgumentNullException(nameof(pk2File));
            Name = pk2File.Name;
            FullPath = pk2File.GetFullPath();
            Size = pk2File.Size;
            SizeText = FormatFileSize(pk2File.Size);
            Icon = "📄";
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public string FullPath
        {
            get => _fullPath;
            set => SetProperty(ref _fullPath, value);
        }

        public uint Size
        {
            get => _size;
            set
            {
                if (SetProperty(ref _size, value))
                {
                    SizeText = FormatFileSize(value);
                }
            }
        }

        public string SizeText
        {
            get => _sizeText;
            set => SetProperty(ref _sizeText, value);
        }

        public string Icon
        {
            get => _icon;
            set => SetProperty(ref _icon, value);
        }

        public byte[] GetContent()
        {
            return _pk2File.GetContent();
        }

        public Pk2File GetPk2File()
        {
            return _pk2File;
        }

        private string FormatFileSize(uint size)
        {
            if (size < 1024)
                return $"{size} B";
            else if (size < 1024 * 1024)
                return $"{size / 1024.0:F1} KB";
            else
                return $"{size / (1024.0 * 1024.0):F1} MB";
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
