CREATE TABLE dbo.Polzovateli (Id INT IDENTITY PRIMARY KEY, Login VARCHAR(50) NOT NULL, Password VARCHAR(50) NOT NULL, FIO VARCHAR(100) NOT NULL);
CREATE TABLE dbo.FlowerOrders (OrderId INT IDENTITY PRIMARY KEY, UserId INT NOT NULL, ClientPhone VARCHAR(15), TotalAmount FLOAT NOT NULL, OrderDate DATETIME NOT NULL, Status VARCHAR(20));
CREATE TABLE dbo.AuditLog (LogId INT IDENTITY PRIMARY KEY, OrderId INT NOT NULL, ActionDescription VARCHAR(255) NOT NULL, LogDate DATETIME DEFAULT GETDATE());
GO
CREATE VIEW dbo.v_AllOrders AS SELECT * FROM dbo.FlowerOrders;
GO
CREATE PROCEDURE dbo.UpdateOrderStatus @oId INT, @newStatus VARCHAR(20) AS
BEGIN
 UPDATE dbo.FlowerOrders SET Status=@newStatus WHERE OrderId=@oId;
 INSERT dbo.AuditLog (OrderId,ActionDescription) VALUES (@oId,'Статус заказа изменен на '+@newStatus);
END;
GO
