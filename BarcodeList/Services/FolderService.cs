using BarcodeList.Models;
using BarcodeList.Resources.Strings;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using ZXing.Net.Maui;

namespace BarcodeList.Services
{
    public class FolderService
    {
        private readonly DatabaseService _databaseService;

        public FolderService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        public async Task<BarcodeFolder?> CreateFolderAsync()
        {
            // フォルダ名を入力するためのプロンプトを表示
            var folderName = await Shell.Current.DisplayPromptAsync(
                AppResources.Common_NewFolder,
                AppResources.Common_FolderCreatePromptMessage,
                AppResources.Common_OK,
                AppResources.Common_Cancel);

            if (string.IsNullOrWhiteSpace(folderName)) 
            {
                Console.WriteLine("キャンセルされました。");
                return null;
            }

            var folder = new BarcodeFolder
            {
                Name = folderName,
                CreatedAt = DateTime.Now
            };

            await _databaseService.SaveFolderAsync(folder);
            Console.WriteLine($"フォルダが作成されました: {folder.Name}");
            return folder;
        }
        public async Task<ObservableCollection<BarcodeFolder>> LoadFoldersAsync()
        {
            var folderList = await _databaseService.GetFoldersAsync();
            return new ObservableCollection<BarcodeFolder>(folderList);
        }


        public async Task<bool> SaveToFolderAsync(
            string barcodeValue,
            BarcodeFormat barcodeType,
            BarcodeFolder selectedFolder,
            bool isGs1 = false,
            string? name = null)
        {
            if (selectedFolder == null)
            {
                Console.WriteLine("Selected folder is null.");
                return false;
            }
            var savedBarcode = new SavedBarcode
            {
                BarcodeValue = barcodeValue,
                BarcodeType = barcodeType.ToString(),
                IsGs1 = isGs1,
                FolderId = selectedFolder.Id,
                Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
                CreatedAt = DateTime.Now,
            };
            Console.WriteLine($"Saving barcode: {savedBarcode.BarcodeValue} to folder: {selectedFolder.Name} BarcodeType: {savedBarcode.BarcodeType} CreatedAt: {savedBarcode.CreatedAt}");
            await _databaseService.SaveBarcodeAsync(savedBarcode);
            return true;
        }
    }
}
