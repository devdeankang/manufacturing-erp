#nullable enable

namespace PaperGreen.Wpf.ViewModels.Inventory
{
    public class InventoryWarehouseOption
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";

        public string DisplayText
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Code) && string.IsNullOrWhiteSpace(Name))
                    return "";

                if (string.IsNullOrWhiteSpace(Name))
                    return Code;

                if (string.IsNullOrWhiteSpace(Code))
                    return Name;

                return $"{Code} - {Name}";
            }
        }
    }
}