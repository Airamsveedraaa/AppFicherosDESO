using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FileSystemVisualizer.Helpers;
using FileSystemVisualizer.Models.Core;
using FileSystemVisualizer.Services;
using FileSystemVisualizer.Views;

namespace FileSystemVisualizer.ViewModels
{
    public class SelectionViewModel : INotifyPropertyChanged
    {
        private readonly NavigationService _navigationService;

        public ICommand SelectFatCommand { get; }
        public ICommand SelectUnixCommand { get; }
        public ICommand SelectNtfsCommand { get; }

        public SelectionViewModel(NavigationService navigationService)
        {
            _navigationService = navigationService;

            SelectFatCommand = new RelayCommand(_ => NavigateToFat());
            SelectUnixCommand = new RelayCommand(_ => NavigateToUnix());
            SelectNtfsCommand = new RelayCommand(_ => NavigateToNtfs());
        }

        private void NavigateToFat()
        {
            _navigationService.NavigateTo(new ExerciseView(_navigationService, FsKind.FAT));
        }

        private void NavigateToUnix()
        {
            _navigationService.NavigateTo(new ExerciseView(_navigationService, FsKind.Unix));
        }

        private void NavigateToNtfs()
        {
            _navigationService.NavigateTo(new ExerciseView(_navigationService, FsKind.NTFS));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
