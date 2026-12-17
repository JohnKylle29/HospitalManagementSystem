using System.Collections.Generic;

namespace HospitalManagementSystem.Models
{
    public enum InventoryStockStatus
    {
        InStock,
        LowStock,
        OutOfStock
    }

    public class InventoryStockReport
    {
        public string StockFilter { get; set; }
        public string LowStockCutoff { get; set; }
        public string ErrorMessage { get; set; }
        public int TotalItems { get; set; }
        public int LowStockItems { get; set; }
        public int OutOfStockItems { get; set; }
        public List<InventoryStockItem> Items { get; } = new List<InventoryStockItem>();
    }

    public class InventoryStockItem
    {
        public int SupplyID { get; set; }
        public string SupplyName { get; set; }
        public int SupplyQty { get; set; }
        public InventoryStockStatus Status { get; set; }
    }
}
