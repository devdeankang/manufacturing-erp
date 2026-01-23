using PaperGreen.Wpf.ViewModels.Inventory;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace PaperGreen.Wpf.Views.Dialogs
{
    public partial class InventoryMergeConflictWindow : Window
    {
        public ObservableCollection<ConflictRowVM> Items { get; }
        public Dictionary<string, ConflictChoice> Result { get; private set; } = new();
        public bool IsApplied { get; private set; }

        public InventoryMergeConflictWindow(IEnumerable<SyncConflict> conflicts)
        {
            InitializeComponent();

            Items = new ObservableCollection<ConflictRowVM>(
                conflicts.Select(c => new ConflictRowVM(c)));

            Grid.ItemsSource = Items;
        }

        private void OnClickApplyBulk(object sender, RoutedEventArgs e)
        {
            ConflictChoice choice = BulkCombo.SelectedIndex switch
            {
                0 => ConflictChoice.UseErp,
                1 => ConflictChoice.KeepManual,
                _ => ConflictChoice.KeepEdited
            };

            foreach (var it in Items)
                it.Choice = choice;
        }

        private void OnClickCancel(object sender, RoutedEventArgs e)
        {
            IsApplied = false;
            Close();
        }

        private void OnClickApply(object sender, RoutedEventArgs e)
        {
            Result = Items.ToDictionary(x => x.Key, x => x.Choice);
            IsApplied = true;
            Close();
        }

        public class ConflictRowVM
        {
            public string Key { get; }
            public InventoryRow Erp { get; }
            public InventoryRow Local { get; }

            public ConflictChoice Choice { get; set; }

            public ConflictRowVM(SyncConflict c)
            {
                Key = c.Key;
                Erp = c.Erp;
                Local = c.Local;
                Choice = c.DefaultChoice; // 기본값: 로컬이 편집이면 편집 유지, 수기면 수기 유지
            }
        }
    }
}
