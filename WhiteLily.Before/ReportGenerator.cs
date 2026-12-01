using System;
using System.Collections.Generic;
using WhiteLily.Crm;
namespace WhiteLily.Before
{
    public sealed class ReportGenerator
    {
        private readonly IEnumerable<OrderRecord> _orders;
        private readonly int _year;
        private readonly int _month;
        public ReportGenerator(IEnumerable<OrderRecord> orders, int year, int month)
        {
            _orders = orders ?? throw new ArgumentNullException(nameof(orders));
            DateTime monthStart = new DateTime(year, month, 1);
            _year = monthStart.Year; _month = monthStart.Month;
        }
        public MonthlyReport BuildMonthly()
        {
            var result = new MonthlyReport();
            foreach (OrderRecord order in _orders)
            {
                if (order != null)
                {
                    if (order.OrderDate.Year == _year)
                    {
                        if (order.OrderDate.Month == _month)
                        {
                            if (order.TotalAmount >= 0)
                            {
                                result.Count = result.Count + 1;
                                result.Total = result.Total + order.TotalAmount;
                                if (order.Status == "New" || order.Status == "new" || string.Equals(order.Status, "New", StringComparison.OrdinalIgnoreCase))
                                { result.NewCount = result.NewCount + 1; }
                                else
                                {
                                    if (order.Status == "Completed" || order.Status == "completed" || string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                                    { result.CompletedCount = result.CompletedCount + 1; }
                                    else
                                    {
                                        if (order.Status == "Cancelled" || order.Status == "cancelled" || string.Equals(order.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                                        { result.CancelledCount = result.CancelledCount + 1; }
                                        else { result.OtherCount = result.OtherCount + 1; }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            return result;
        }
    }
}
