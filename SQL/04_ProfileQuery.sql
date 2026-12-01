SET STATISTICS IO ON;
SET STATISTICS TIME ON;
SELECT OrderId,UserId,ClientPhone,TotalAmount,OrderDate,Status
FROM dbo.FlowerOrders
WHERE OrderDate >= '20260301' AND OrderDate < '20260302' AND TotalAmount >= 5000 AND TotalAmount < 7000
OPTION(RECOMPILE);
