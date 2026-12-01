CREATE TABLE dbo.Polzovateli (
 Id INT IDENTITY PRIMARY KEY, Login NVARCHAR(50) NOT NULL UNIQUE,
 PasswordHash VARBINARY(32) NOT NULL, PasswordSalt VARBINARY(16) NOT NULL,
 PasswordIterations INT NOT NULL CHECK(PasswordIterations>=100000), FIO NVARCHAR(100) NOT NULL);
CREATE TABLE dbo.FlowerOrders (
 OrderId INT IDENTITY PRIMARY KEY, UserId INT NOT NULL REFERENCES dbo.Polzovateli(Id),
 ClientPhone VARCHAR(15), TotalAmount DECIMAL(18,2) NOT NULL CHECK(TotalAmount>=0),
 OrderDate DATETIME2 NOT NULL, Status NVARCHAR(20) NOT NULL DEFAULT N'New');
CREATE TABLE dbo.AuditLog (
 LogId INT IDENTITY PRIMARY KEY, OrderId INT NOT NULL REFERENCES dbo.FlowerOrders(OrderId),
 ActionDescription NVARCHAR(255) NOT NULL, LogDate DATETIME2 NOT NULL DEFAULT SYSDATETIME());
GO
CREATE VIEW dbo.v_AllOrders AS SELECT OrderId,UserId,ClientPhone,TotalAmount,OrderDate,Status FROM dbo.FlowerOrders;
GO
CREATE PROCEDURE dbo.sp_UpdateOrderStatus @oId INT, @newStatus NVARCHAR(20) AS
BEGIN
 SET NOCOUNT ON;
 SET XACT_ABORT ON;
 BEGIN TRY
  IF NULLIF(LTRIM(RTRIM(@newStatus)),N'') IS NULL THROW 50001,N'Статус не задан.',1;
  BEGIN TRANSACTION;
  UPDATE dbo.FlowerOrders SET Status=@newStatus WHERE OrderId=@oId;
  IF @@ROWCOUNT<>1 THROW 50002,N'Заказ не найден.',1;
  INSERT dbo.AuditLog(OrderId,ActionDescription) VALUES(@oId,N'Статус заказа изменен на '+@newStatus);
  COMMIT TRANSACTION;
 END TRY
 BEGIN CATCH
  IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
  THROW;
 END CATCH
END;
GO
