using System.ComponentModel;

namespace FileNest.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private string _selectedFolderPath = "Henüz klasör seçilmedi";

    public string SelectedFolderPath
    {
        get => _selectedFolderPath;
        set
        {
            if (_selectedFolderPath == value)
                return;

            _selectedFolderPath = value;
            PropertyChanged?.Invoke(
                this, new PropertyChangedEventArgs(nameof(SelectedFolderPath)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}