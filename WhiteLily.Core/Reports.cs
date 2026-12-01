using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace WhiteLily.Crm
{
    public sealed class OrderRecord
    {
        public int OrderId { get; set; }

        public int UserId { get; set; }

        public DateTime OrderDate { get; set; }

        public decimal TotalAmount { get; set; }

        public string Status { get; set; }
    }

    public sealed class OrderView
    {
        public int OrderId { get; set; }

        public string Employee { get; set; }

        public DateTime OrderDate { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal AmountToPay { get; set; }
    }

    public sealed class MonthlyReport
    {
        public int Count { get; set; }

        public decimal Total { get; set; }

        public int NewCount { get; set; }

        public int CompletedCount { get; set; }

        public int CancelledCount { get; set; }

        public int OtherCount { get; set; }

        public static MonthlyReport Create(IEnumerable<OrderRecord> orders)
        {
            OrderRecord[] records = orders.ToArray();
            return new MonthlyReport{Count = records.Length, Total = records.Sum(order => order.TotalAmount), NewCount = CountStatus(records, "New"), CompletedCount = CountStatus(records, "Completed"), CancelledCount = CountStatus(records, "Cancelled"), OtherCount = records.Count(order => !IsKnownStatus(order.Status))};
        }

        private static int CountStatus(IEnumerable<OrderRecord> orders, string status)
        {
            return orders.Count(order => string.Equals(order.Status, status, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsKnownStatus(string status)
        {
            return new[]{"New", "Completed", "Cancelled"}.Contains(status, StringComparer.OrdinalIgnoreCase);
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "count={0}; total={1:0.00}; new={2}; completed={3}; cancelled={4}; other={5}", Count, Total, NewCount, CompletedCount, CancelledCount, OtherCount);
        }
    }

    public sealed class ReportGenerator
    {
        private readonly IEnumerable<OrderRecord> _orders;
        private readonly int _year;
        private readonly int _month;
        public ReportGenerator(IEnumerable<OrderRecord> orders, int year, int month)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            DateTime monthStart = new DateTime(year, month, 1);
            _year = monthStart.Year;
            _month = monthStart.Month;
        }

        public MonthlyReport BuildMonthly()
        {
            return MonthlyReport.Create(_orders.Where(IsIncluded));
        }

        private bool IsIncluded(OrderRecord order)
        {
            return order != null && order.OrderDate.Year == _year && order.OrderDate.Month == _month && order.TotalAmount >= 0;
        }
    }
}
