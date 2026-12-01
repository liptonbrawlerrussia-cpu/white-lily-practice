using System;
using System.Collections.Generic;
using System.Linq;
namespace WhiteLily.Before.InventoryModule
{
    public class inventory_item
    {
        private string sku;
        public inventory_item(string article, int initialQuantity) { sku = article; quantity = initialQuantity; }
        public int quantity { get; set; }
        public string get_sku() { return sku; }
    }
    public interface inventory_repository_interface
    {
        inventory_item find_item(string sku);
        void add_item(inventory_item item);
        IList<inventory_item> get_all();
    }
    public class inventory_repository : inventory_repository_interface
    {
        private List<inventory_item> items = new List<inventory_item>();
        public inventory_item find_item(string sku) { return items.Single(item => item.get_sku() == sku); }
        public void add_item(inventory_item item) { items.Add(item); }
        public IList<inventory_item> get_all() { return items; }
    }
    public class stock_movement { public string sku; public int quantity_change; }
    public class inventory_service
    {
        private inventory_repository repository;
        public inventory_service(inventory_repository source) { repository = source; }
        public void apply_movement(stock_movement movement)
        {
            if (movement != null)
                repository.find_item(movement.sku).quantity += movement.quantity_change;
        }
    }
    public class inventory_report
    {
        private inventory_repository repository;
        public inventory_report(inventory_repository source) { repository = source; }
        public int get_total() { return repository.get_all().Sum(item => item.quantity); }
    }
}
