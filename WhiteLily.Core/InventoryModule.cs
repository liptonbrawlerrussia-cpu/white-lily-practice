using System;
using System.Collections.Generic;
using System.Linq;

namespace WhiteLily.InventoryModule
{
    public sealed class InventoryItem
    {
        public InventoryItem(string sku, string name, int quantity)
        {
            if (string.IsNullOrWhiteSpace(sku))
            {
                throw new ArgumentException("Укажите артикул.", nameof(sku));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Укажите наименование.", nameof(name));
            }

            if (quantity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantity));
            }

            Sku = sku;
            Name = name;
            Quantity = quantity;
        }

        public string Sku { get; }

        public string Name { get; }

        public int Quantity { get; private set; }

        public void ChangeQuantity(int change)
        {
            int next = checked(Quantity + change);
            if (next < 0)
            {
                throw new InvalidOperationException("Недостаточный остаток.");
            }

            Quantity = next;
        }
    }

    public interface IInventoryRepository
    {
        InventoryItem Find(string sku);
        IReadOnlyList<InventoryItem> GetAll();
        void Add(InventoryItem item);
    }

    public sealed class InventoryRepository : IInventoryRepository
    {
        private readonly Dictionary<string, InventoryItem> _items = new Dictionary<string, InventoryItem>(StringComparer.OrdinalIgnoreCase);
        public InventoryItem Find(string sku)
        {
            if (sku == null)
            {
                throw new ArgumentNullException(nameof(sku));
            }

            InventoryItem item;
            if (!_items.TryGetValue(sku, out item))
            {
                throw new KeyNotFoundException("Артикул не найден.");
            }

            return item;
        }

        public IReadOnlyList<InventoryItem> GetAll()
        {
            return _items.Values.OrderBy(item => item.Sku, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        public void Add(InventoryItem item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (_items.ContainsKey(item.Sku))
            {
                throw new InvalidOperationException("Артикул уже существует.");
            }

            _items.Add(item.Sku, item);
        }
    }

    public sealed class StockMovement
    {
        public StockMovement(string sku, int quantityChange)
        {
            if (string.IsNullOrWhiteSpace(sku))
            {
                throw new ArgumentException("Укажите артикул.", nameof(sku));
            }

            if (quantityChange == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(quantityChange));
            }

            Sku = sku;
            QuantityChange = quantityChange;
        }

        public string Sku { get; }

        public int QuantityChange { get; }
    }

    public sealed class InventoryService
    {
        private readonly IInventoryRepository _repository;
        public InventoryService(IInventoryRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public void Apply(StockMovement movement)
        {
            if (movement == null)
            {
                throw new ArgumentNullException(nameof(movement));
            }

            _repository.Find(movement.Sku).ChangeQuantity(movement.QuantityChange);
        }

        public IReadOnlyList<InventoryItem> GetItems()
        {
            return _repository.GetAll();
        }
    }

    public sealed class InventoryReport
    {
        private readonly IInventoryRepository _repository;
        public InventoryReport(IInventoryRepository repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public int GetTotalQuantity()
        {
            return _repository.GetAll().Sum(item => item.Quantity);
        }
    }
}
