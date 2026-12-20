using BarcodeList.Models;
using BarcodeList.Resources.Strings;
using BarcodeList.Services;
using BarcodeList.Views.Details;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace BarcodeList.ViewModels
{
    public partial class FolderViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<BarcodeFolder> folders = new();

        private readonly DatabaseService _databaseService;
        private readonly FolderService _folderService;
        public FolderViewModel(DatabaseService databaseService, FolderService folderService)
        {
            _databaseService = databaseService;
            _folderService = folderService;
        }

        [RelayCommand]
        private async Task CreateFolder() 
        {
           var result =  await _folderService.CreateFolderAsync();
            if(result != null) 
            {
                await InitializeAsync();
            }
        }

        [RelayCommand]
        private async Task DeleteFolder(BarcodeFolder folder)
        {
            // フォルダを消すと中のバーコードを開く手段も無くなるため、空でなければ件数も示す
            var confirmed = await Shell.Current.DisplayAlertAsync(
                string.Format(AppResources.Folder_DeleteConfirmTitle, folder.Name),
                folder.Count > 0 ? string.Format(AppResources.Folder_DeleteConfirmMessage, folder.Count) : "",
                AppResources.Common_Delete,
                AppResources.Common_Cancel);

            if (!confirmed)
                return;

            var result = await _databaseService.DeleteFolderAsync(folder);
            if(result > 0)
            {
                Folders.Remove(folder);
            }
        }

        [RelayCommand]
        private async Task OpenFolder(BarcodeFolder folder)
        {
            // フォルダ一覧を取得する処理を実装する
            await Shell.Current.GoToAsync(nameof(FolderDetailView),
                new Dictionary<string, object> { ["folder"] = folder });
        }

        internal async Task InitializeAsync()
        {
            var folders = await _databaseService.GetFoldersAsync();
            foreach (var folder in folders)
            {
                var barcodes = await _databaseService.GetBarcodesAsync(folder.Id);
                folder.Count = barcodes.Count;
            }

            Folders = new ObservableCollection<BarcodeFolder>(folders);
        }
    }
}
