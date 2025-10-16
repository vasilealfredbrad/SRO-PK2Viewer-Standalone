using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using SRO.PK2API;

namespace SRO.PK2Viewer.ViewModels
{
    /// <summary>
    /// View model for folder items in the PK2 archive
    /// </summary>
    public class FolderItemViewModel : INotifyPropertyChanged
    {
        private readonly Pk2Folder _pk2Folder;
        private string _name;
        private string _fullPath;
        private string _itemCount;
        private string _icon;
        private ObservableCollection<object> _children;

        public FolderItemViewModel(Pk2Folder pk2Folder, FolderItemViewModel parent, bool loadChildren = true)
        {
            _pk2Folder = pk2Folder ?? throw new ArgumentNullException(nameof(pk2Folder));
            Name = pk2Folder.Name;
            FullPath = pk2Folder.GetFullPath();
            Icon = "📁";
            
            // Initialize children collection
            Children = new ObservableCollection<object>();
            
            // Always load children for immediate display
            LoadChildren();
            
            UpdateItemCount();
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

        public string ItemCount
        {
            get => _itemCount;
            set => SetProperty(ref _itemCount, value);
        }

        public string Icon
        {
            get => _icon;
            set => SetProperty(ref _icon, value);
        }

        public ObservableCollection<object> Children
        {
            get => _children;
            set => SetProperty(ref _children, value);
        }


        private void LoadChildren()
        {
            // Add only immediate subfolders (not recursive)
            foreach (var folder in _pk2Folder.Folders.Values.OrderBy(f => f.Name))
            {
                // Create folder items with lazy loading
                var folderItem = new FolderItemViewModel(folder, this, loadChildren: true);
                Children.Add(folderItem);
            }

            // Add only immediate files
            foreach (var file in _pk2Folder.Files.Values.OrderBy(f => f.Name))
            {
                Children.Add(new FileItemViewModel(file));
            }
        }

        private void UpdateItemCount()
        {
            int folderCount = _pk2Folder.Folders.Count;
            int fileCount = _pk2Folder.Files.Count;
            
            if (folderCount > 0 && fileCount > 0)
                ItemCount = $"({folderCount} folders, {fileCount} files)";
            else if (folderCount > 0)
                ItemCount = $"({folderCount} folders)";
            else if (fileCount > 0)
                ItemCount = $"({fileCount} files)";
            else
                ItemCount = "(empty)";
        }

        public Pk2Folder GetPk2Folder()
        {
            return _pk2Folder;
        }

        public void LoadChildrenOnDemand()
        {
            // Only load children if they haven't been loaded yet
            if (Children.Count == 0)
            {
                LoadChildren();
            }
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
