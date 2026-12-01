;WITH Numbers AS (
 SELECT TOP (20000) ROW_NUMBER() OVER(ORDER BY (SELECT NULL)) AS n
 FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b
)
INSERT dbo.FlowerOrders(UserId,ClientPhone,TotalAmount,OrderDate,Status)
SELECT 1+(n%5), '89991234567', CAST((n*137)%1000000 AS DECIMAL(18,2))/100,
 DATEADD(MINUTE,CAST((n/1095)%1440 AS INT),DATEADD(DAY,CAST(n%1095 AS INT),'20240101')),
 CASE n%3 WHEN 0 THEN 'New' WHEN 1 THEN 'Completed' ELSE 'Cancelled' END
FROM Numbers;
