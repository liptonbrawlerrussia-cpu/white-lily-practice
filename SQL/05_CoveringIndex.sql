CREATE NONCLUSTERED INDEX IX_FlowerOrders_OrderDate_TotalAmount
ON dbo.FlowerOrders(OrderDate,TotalAmount)
INCLUDE(UserId,ClientPhone,Status);
