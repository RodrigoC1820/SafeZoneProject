/* ============================================================
   SAFEZONE QUITO - DB NORMALIZADA (PK/FK/Índices/Triggers/SP)
   Ejecuta TODO en SQL Server
============================================================ */

-- 0) RECREAR BD
IF DB_ID('SafeZoneDB_Quito_2026') IS NOT NULL
BEGIN
    ALTER DATABASE SafeZoneDB_Quito_2026 SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SafeZoneDB_Quito_2026;
END
GO

CREATE DATABASE SafeZoneDB_Quito_2026;
GO
USE SafeZoneDB_Quito_2026;
GO

/* =========================
   1) CATÁLOGOS
========================= */

-- Parroquias (SOLO QUITO)
CREATE TABLE dbo.Parishes (
    ParishId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Parishes PRIMARY KEY,
    ParishName   NVARCHAR(80) NOT NULL,
    ParishType   NVARCHAR(20) NOT NULL, -- 'Urbana' / 'Rural'
    IsActive     BIT NOT NULL CONSTRAINT DF_Parishes_IsActive DEFAULT(1),
    CreatedAt    DATETIME2 NOT NULL CONSTRAINT DF_Parishes_CreatedAt DEFAULT(SYSDATETIME()),
    CONSTRAINT UQ_Parishes_ParishName UNIQUE (ParishName),
    CONSTRAINT CK_Parishes_Type CHECK (ParishType IN ('Urbana','Rural'))
);
GO

-- Categorías de alerta
CREATE TABLE dbo.AlertCategories (
    CategoryId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AlertCategories PRIMARY KEY,
    CategoryName NVARCHAR(60) NOT NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_AlertCategories_IsActive DEFAULT(1),
    CONSTRAINT UQ_AlertCategories UNIQUE (CategoryName)
);
GO

-- Estados de alerta
CREATE TABLE dbo.AlertStatuses (
    StatusId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AlertStatuses PRIMARY KEY,
    StatusName   NVARCHAR(40) NOT NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_AlertStatuses_IsActive DEFAULT(1),
    CONSTRAINT UQ_AlertStatuses UNIQUE (StatusName)
);
GO

/* =========================
   2) USUARIOS / ROLES (básico)
   Nota: Si ya usas ASP.NET Identity,
   puedes OMITIR estas tablas.
========================= */

CREATE TABLE dbo.Roles (
    RoleId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleName NVARCHAR(30) NOT NULL CONSTRAINT UQ_Roles UNIQUE (RoleName)
);
GO

CREATE TABLE dbo.Users (
    UserId        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    FullName      NVARCHAR(120) NOT NULL,
    Email         NVARCHAR(120) NOT NULL,
    PasswordHash  NVARCHAR(255) NULL,  -- si usas Identity, no lo uses aquí
    IsActive      BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT(1),
    CreatedAt     DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT(SYSDATETIME()),
    CONSTRAINT UQ_Users_Email UNIQUE (Email)
);
GO

CREATE TABLE dbo.UserRoles (
    UserId INT NOT NULL,
    RoleId INT NOT NULL,
    CONSTRAINT PK_UserRoles PRIMARY KEY (UserId, RoleId),
    CONSTRAINT FK_UserRoles_User FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_UserRoles_Role FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId)
);
GO

/* =========================
   3) UBICACIONES
========================= */

CREATE TABLE dbo.Locations (
    LocationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Locations PRIMARY KEY,
    ParishId   INT NOT NULL,
    Sector     NVARCHAR(120) NOT NULL,
    Address    NVARCHAR(200) NULL,
    Latitude   DECIMAL(9,6) NULL,
    Longitude  DECIMAL(9,6) NULL,
    IsActive   BIT NOT NULL CONSTRAINT DF_Locations_IsActive DEFAULT(1),
    CreatedAt  DATETIME2 NOT NULL CONSTRAINT DF_Locations_CreatedAt DEFAULT(SYSDATETIME()),
    CONSTRAINT FK_Locations_Parish FOREIGN KEY (ParishId) REFERENCES dbo.Parishes(ParishId)
);
GO

-- Para evitar duplicados “Sector” dentro de la misma parroquia
CREATE UNIQUE INDEX UX_Locations_Parish_Sector
ON dbo.Locations(ParishId, Sector);
GO

/* =========================
   4) ALERTAS
========================= */

CREATE TABLE dbo.Alerts (
    AlertId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Alerts PRIMARY KEY,
    Title         NVARCHAR(120) NOT NULL,
    Description   NVARCHAR(800) NOT NULL,
    Severity      TINYINT NOT NULL, -- 1=baja 2=media 3=alta
    OccurredAt    DATETIME2 NULL,
    CategoryId    INT NOT NULL,
    StatusId      INT NOT NULL,
    LocationId    INT NOT NULL,
    ReportedById  INT NOT NULL,
    CreatedAt     DATETIME2 NOT NULL CONSTRAINT DF_Alerts_CreatedAt DEFAULT(SYSDATETIME()),
    UpdatedAt     DATETIME2 NOT NULL CONSTRAINT DF_Alerts_UpdatedAt DEFAULT(SYSDATETIME()),
    IsDeleted     BIT NOT NULL CONSTRAINT DF_Alerts_IsDeleted DEFAULT(0),
    DeletedAt     DATETIME2 NULL,

    CONSTRAINT FK_Alerts_Category FOREIGN KEY (CategoryId) REFERENCES dbo.AlertCategories(CategoryId),
    CONSTRAINT FK_Alerts_Status   FOREIGN KEY (StatusId)   REFERENCES dbo.AlertStatuses(StatusId),
    CONSTRAINT FK_Alerts_Location FOREIGN KEY (LocationId) REFERENCES dbo.Locations(LocationId),
    CONSTRAINT FK_Alerts_User     FOREIGN KEY (ReportedById) REFERENCES dbo.Users(UserId),

    CONSTRAINT CK_Alerts_Severity CHECK (Severity IN (1,2,3))
);
GO

/* =========================
   5) AUDITORÍA (opcional pero pro)
========================= */
CREATE TABLE dbo.AuditLog (
    AuditId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLog PRIMARY KEY,
    TableName   NVARCHAR(50) NOT NULL,
    ActionName  NVARCHAR(10) NOT NULL, -- INSERT/UPDATE/DELETE
    KeyValue    NVARCHAR(80) NOT NULL,
    ChangedAt   DATETIME2 NOT NULL CONSTRAINT DF_AuditLog_ChangedAt DEFAULT(SYSDATETIME()),
    ChangedById INT NULL,
    Details     NVARCHAR(1000) NULL
);
GO

/* =========================
   6) ÍNDICES (performance)
========================= */

CREATE INDEX IX_Alerts_CreatedAt     ON dbo.Alerts(CreatedAt DESC);
CREATE INDEX IX_Alerts_LocationId    ON dbo.Alerts(LocationId);
CREATE INDEX IX_Alerts_StatusId      ON dbo.Alerts(StatusId);
CREATE INDEX IX_Alerts_CategoryId    ON dbo.Alerts(CategoryId);
CREATE INDEX IX_Locations_ParishId   ON dbo.Locations(ParishId);
GO

/* =========================
   7) TRIGGERS
========================= */

-- 7.1 Actualizar UpdatedAt automáticamente
CREATE OR ALTER TRIGGER dbo.TR_Alerts_SetUpdatedAt
ON dbo.Alerts
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE a
    SET UpdatedAt = SYSDATETIME()
    FROM dbo.Alerts a
    INNER JOIN inserted i ON i.AlertId = a.AlertId;
END
GO

-- 7.2 Auditoría simple para Alerts
CREATE OR ALTER TRIGGER dbo.TR_Alerts_Audit
ON dbo.Alerts
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- INSERTS
    INSERT INTO dbo.AuditLog(TableName, ActionName, KeyValue, ChangedById, Details)
    SELECT
        'Alerts',
        'INSERT',
        CAST(i.AlertId AS NVARCHAR(80)),
        i.ReportedById,
        CONCAT('Title=', i.Title, '; Severity=', i.Severity, '; StatusId=', i.StatusId)
    FROM inserted i
    LEFT JOIN deleted d ON d.AlertId = i.AlertId
    WHERE d.AlertId IS NULL;

    -- UPDATES
    INSERT INTO dbo.AuditLog(TableName, ActionName, KeyValue, ChangedById, Details)
    SELECT
        'Alerts',
        'UPDATE',
        CAST(i.AlertId AS NVARCHAR(80)),
        i.ReportedById,
        CONCAT('UpdatedAt=', CONVERT(NVARCHAR(30), SYSDATETIME(), 126), '; IsDeleted=', i.IsDeleted)
    FROM inserted i
    INNER JOIN deleted d ON d.AlertId = i.AlertId;
END
GO

/* =========================
   8) STORED PROCEDURES CRUD + STATS
========================= */

-- 8.1 Crear alerta (valida parroquia por FK indirecta)
CREATE OR ALTER PROCEDURE dbo.sp_Alerts_Create
    @Title NVARCHAR(120),
    @Description NVARCHAR(800),
    @Severity TINYINT,
    @OccurredAt DATETIME2 = NULL,
    @CategoryId INT,
    @StatusId INT,
    @LocationId INT,
    @ReportedById INT
AS
BEGIN
    SET NOCOUNT ON;

    IF LEN(LTRIM(RTRIM(@Title))) < 5
        THROW 50001, 'Title demasiado corto (min 5).', 1;

    IF LEN(LTRIM(RTRIM(@Description))) < 10
        THROW 50002, 'Description demasiado corto (min 10).', 1;

    IF @OccurredAt IS NOT NULL AND @OccurredAt > SYSDATETIME()
        THROW 50003, 'OccurredAt no puede ser futuro.', 1;

    INSERT INTO dbo.Alerts(Title, Description, Severity, OccurredAt, CategoryId, StatusId, LocationId, ReportedById)
    VALUES(@Title, @Description, @Severity, @OccurredAt, @CategoryId, @StatusId, @LocationId, @ReportedById);

    SELECT SCOPE_IDENTITY() AS NewAlertId;
END
GO

-- 8.2 Editar alerta
CREATE OR ALTER PROCEDURE dbo.sp_Alerts_Update
    @AlertId INT,
    @Title NVARCHAR(120),
    @Description NVARCHAR(800),
    @Severity TINYINT,
    @OccurredAt DATETIME2 = NULL,
    @CategoryId INT,
    @StatusId INT,
    @LocationId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Alerts
    SET Title=@Title,
        Description=@Description,
        Severity=@Severity,
        OccurredAt=@OccurredAt,
        CategoryId=@CategoryId,
        StatusId=@StatusId,
        LocationId=@LocationId
    WHERE AlertId=@AlertId AND IsDeleted=0;

    IF @@ROWCOUNT=0
        THROW 50004, 'No existe alerta o está eliminada.', 1;
END
GO

-- 8.3 Soft delete
CREATE OR ALTER PROCEDURE dbo.sp_Alerts_SoftDelete
    @AlertId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Alerts
    SET IsDeleted=1,
        DeletedAt=SYSDATETIME()
    WHERE AlertId=@AlertId AND IsDeleted=0;

    IF @@ROWCOUNT=0
        THROW 50005, 'No existe alerta o ya estaba eliminada.', 1;
END
GO

-- 8.4 Consultar alertas con filtros
CREATE OR ALTER PROCEDURE dbo.sp_Alerts_Search
    @Q NVARCHAR(120) = NULL,
    @CategoryId INT = NULL,
    @StatusId INT = NULL,
    @ParishId INT = NULL,
    @FromDate DATETIME2 = NULL,
    @ToDate   DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (500)
        a.AlertId, a.Title, a.Severity, a.CreatedAt, a.OccurredAt,
        c.CategoryName, s.StatusName,
        p.ParishName, l.Sector
    FROM dbo.Alerts a
    INNER JOIN dbo.AlertCategories c ON c.CategoryId=a.CategoryId
    INNER JOIN dbo.AlertStatuses s   ON s.StatusId=a.StatusId
    INNER JOIN dbo.Locations l       ON l.LocationId=a.LocationId
    INNER JOIN dbo.Parishes p        ON p.ParishId=l.ParishId
    WHERE a.IsDeleted=0
      AND (@Q IS NULL OR a.Title LIKE '%' + @Q + '%' OR a.Description LIKE '%' + @Q + '%')
      AND (@CategoryId IS NULL OR a.CategoryId=@CategoryId)
      AND (@StatusId IS NULL OR a.StatusId=@StatusId)
      AND (@ParishId IS NULL OR l.ParishId=@ParishId)
      AND (@FromDate IS NULL OR a.CreatedAt >= @FromDate)
      AND (@ToDate   IS NULL OR a.CreatedAt <  DATEADD(DAY,1,@ToDate))
    ORDER BY a.CreatedAt DESC;
END
GO

-- 8.5 Stats: Alertas por mes (últimos 12 meses)
CREATE OR ALTER PROCEDURE dbo.sp_Stats_AlertsByMonth
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH m AS (
        SELECT CAST(DATEFROMPARTS(YEAR(DATEADD(MONTH, -v.n, GETDATE())), MONTH(DATEADD(MONTH, -v.n, GETDATE())), 1) AS DATE) AS MonthStart
        FROM (SELECT TOP 12 ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS n FROM sys.objects) v
    )
    SELECT
        m.MonthStart,
        COUNT(a.AlertId) AS Total
    FROM m
    LEFT JOIN dbo.Alerts a
      ON a.IsDeleted=0
     AND a.CreatedAt >= m.MonthStart
     AND a.CreatedAt <  DATEADD(MONTH,1,m.MonthStart)
    GROUP BY m.MonthStart
    ORDER BY m.MonthStart;
END
GO

-- 8.6 Stats: Top 5 parroquias
CREATE OR ALTER PROCEDURE dbo.sp_Stats_Top5Parishes
    @FromDate DATETIME2 = NULL,
    @ToDate   DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP 5
        p.ParishName,
        COUNT(*) AS Total
    FROM dbo.Alerts a
    INNER JOIN dbo.Locations l ON l.LocationId=a.LocationId
    INNER JOIN dbo.Parishes p  ON p.ParishId=l.ParishId
    WHERE a.IsDeleted=0
      AND (@FromDate IS NULL OR a.CreatedAt >= @FromDate)
      AND (@ToDate   IS NULL OR a.CreatedAt <  DATEADD(DAY,1,@ToDate))
    GROUP BY p.ParishName
    ORDER BY Total DESC;
END
GO

/* =========================
   9) DATA SEMILLA (Quito parroquias + catálogos)
========================= */

-- Roles
INSERT INTO dbo.Roles(RoleName) VALUES ('Admin'), ('Moderador'), ('Ciudadano');

-- Usuarios demo (opcional)
INSERT INTO dbo.Users(FullName, Email) VALUES
('Admin SafeZone', 'admin@safezone.local'),
('Moderador SafeZone', 'mod@safezone.local'),
('Ciudadano SafeZone', 'user@safezone.local');

-- Asignación roles demo
INSERT INTO dbo.UserRoles(UserId, RoleId)
SELECT u.UserId, r.RoleId
FROM dbo.Users u
JOIN dbo.Roles r ON
    (u.Email='admin@safezone.local' AND r.RoleName='Admin') OR
    (u.Email='mod@safezone.local' AND r.RoleName='Moderador') OR
    (u.Email='user@safezone.local' AND r.RoleName='Ciudadano');

-- Categorías base
INSERT INTO dbo.AlertCategories(CategoryName) VALUES
('Robo'), ('Asalto'), ('Accidente'), ('Violencia'), ('Emergencia médica'), ('Incendio'), ('Otro');

-- Estados base
INSERT INTO dbo.AlertStatuses(StatusName) VALUES
('Pendiente'), ('En proceso'), ('Resuelta'), ('Falsa');

-- Parroquias QUITO (las que me diste)
INSERT INTO dbo.Parishes(ParishName, ParishType) VALUES
-- Urbanas
('Centro Histórico','Urbana'),
('Iñaquito','Urbana'),
('La Mariscal','Urbana'),
('Belisario Quevedo','Urbana'),
('Carcelén','Urbana'),
('Cotocollao','Urbana'),
('Chillogallo','Urbana'),
('Quitumbe','Urbana'),
('Solanda','Urbana'),
('El Condado','Urbana'),
('Conocoto','Urbana'),
-- Rurales / periféricas
('Calderón','Rural'),
('Tumbaco','Rural'),
('Cumbayá','Rural'),
('San Antonio de Pichincha','Rural'),
('Pomasqui','Rural'),
('Amaguaña','Rural'),
('Guayllabamba','Rural'),
('El Quinche','Rural'),
('Pifo','Rural'),
('Nono','Rural'),
('Alangasí','Rural'),
('Calacalí','Rural'),
('Chavezpamba','Rural');

-- Locations demo
DECLARE @parishId INT;
SELECT @parishId = ParishId FROM dbo.Parishes WHERE ParishName='Iñaquito';
INSERT INTO dbo.Locations(ParishId, Sector, Address) VALUES
(@parishId, 'Parque La Carolina', 'Av. de los Shyris');

SELECT @parishId = ParishId FROM dbo.Parishes WHERE ParishName='Centro Histórico';
INSERT INTO dbo.Locations(ParishId, Sector, Address) VALUES
(@parishId, 'Plaza Grande', 'García Moreno');

GO

/* =========================
   10) PRUEBAS RÁPIDAS
========================= */

-- Crear alerta demo
EXEC dbo.sp_Alerts_Create
 @Title='Robo reportado',
 @Description='Se reporta robo cerca del parque.',
 @Severity=3,
 @OccurredAt=NULL,
 @CategoryId=1,
 @StatusId=1,
 @LocationId=1,
 @ReportedById=1;

-- Stats
EXEC dbo.sp_Stats_AlertsByMonth;
EXEC dbo.sp_Stats_Top5Parishes;
GO



CREATE TRIGGER trg_ValidateParish
ON Alerts
AFTER INSERT
AS
BEGIN
    IF EXISTS (
        SELECT 1
        FROM inserted i
        LEFT JOIN Parishes p ON i.ParishId = p.ParishId
        WHERE p.ParishId IS NULL
    )
    BEGIN
        RAISERROR('Parroquia no válida para SafeZone Quito',16,1)
        ROLLBACK TRANSACTION
    END
END


CREATE INDEX IX_Alerts_CreatedAt ON Alerts(CreatedAt);
CREATE INDEX IX_Alerts_ParishId ON Alerts(ParishId);
CREATE INDEX IX_Alerts_Severity ON Alerts(Severity);
CREATE INDEX IX_Alerts_StatusId ON Alerts(StatusId);



CREATE OR ALTER PROCEDURE dbo.sp_Stats_AlertsByMonth
    @From DATE = NULL,
    @To   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Defaults: últimos 12 meses
    IF @To   IS NULL SET @To = CAST(GETDATE() AS DATE);
    IF @From IS NULL SET @From = DATEADD(MONTH, -11, DATEFROMPARTS(YEAR(@To), MONTH(@To), 1));

    ;WITH Months AS (
        SELECT DATEFROMPARTS(YEAR(@From), MONTH(@From), 1) AS MonthStart
        UNION ALL
        SELECT DATEADD(MONTH, 1, MonthStart)
        FROM Months
        WHERE MonthStart < DATEFROMPARTS(YEAR(@To), MONTH(@To), 1)
    )
    SELECT 
        m.MonthStart,
        COUNT(a.AlertId) AS Total
    FROM Months m
    LEFT JOIN dbo.Alerts a
        ON a.IsDeleted = 0
       AND DATEFROMPARTS(YEAR(COALESCE(a.OccurredAt, a.CreatedAt)),
                         MONTH(COALESCE(a.OccurredAt, a.CreatedAt)), 1) = m.MonthStart
       AND COALESCE(a.OccurredAt, a.CreatedAt) >= @From
       AND COALESCE(a.OccurredAt, a.CreatedAt) < DATEADD(DAY, 1, @To)
    GROUP BY m.MonthStart
    ORDER BY m.MonthStart
    OPTION (MAXRECURSION 400);
END
GO


EXEC dbo.sp_Stats_AlertsByMonth;                 -- últimos 12 meses
EXEC dbo.sp_Stats_AlertsByMonth '2026-01-01','2026-12-31';  -- año 2026


/* =========================================================
   1) CATALOGO PARROQUIAS QUITO (URBANAS + RURALES)
   ========================================================= */
IF OBJECT_ID('dbo.QuitoParishes','U') IS NULL
BEGIN
    CREATE TABLE dbo.QuitoParishes(
        ParishId     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ParishName   NVARCHAR(100) NOT NULL UNIQUE,
        ParishType   NVARCHAR(20)  NOT NULL CHECK (ParishType IN ('URBANA','RURAL')),
        IsActive     BIT NOT NULL DEFAULT(1)
    );
END
GO

/* Seed (si está vacío) */
IF NOT EXISTS (SELECT 1 FROM dbo.QuitoParishes)
BEGIN
    INSERT INTO dbo.QuitoParishes (ParishName, ParishType)
    VALUES
    -- Urbanas (principales)
    (N'Centro Histórico', N'URBANA'),
    (N'Iñaquito', N'URBANA'),
    (N'La Mariscal', N'URBANA'),
    (N'Belisario Quevedo', N'URBANA'),
    (N'Carcelén', N'URBANA'),
    (N'Cotocollao', N'URBANA'),
    (N'Chillogallo', N'URBANA'),
    (N'Quitumbe', N'URBANA'),
    (N'Solanda', N'URBANA'),
    (N'El Condado', N'URBANA'),
    (N'Conocoto', N'URBANA'),

    -- Rurales (conurbadas/periféricas)
    (N'Calderón', N'RURAL'),
    (N'Tumbaco', N'RURAL'),
    (N'Cumbayá', N'RURAL'),
    (N'San Antonio de Pichincha', N'RURAL'),
    (N'Pomasqui', N'RURAL'),
    (N'Amaguaña', N'RURAL'),
    (N'Guayllabamba', N'RURAL'),
    (N'El Quinche', N'RURAL'),
    (N'Pifo', N'RURAL'),
    (N'Nono', N'RURAL'),
    (N'Alangasí', N'RURAL'),
    (N'Calacalí', N'RURAL'),
    (N'Chavezpamba', N'RURAL');
END
GO


/* =========================================================
   2) LOCATIONS: vincular cada Location a una parroquia permitida
   ========================================================= */

/* Agrega ParishId si no existe */
IF COL_LENGTH('dbo.Locations', 'ParishId') IS NULL
BEGIN
    ALTER TABLE dbo.Locations ADD ParishId INT NULL;
END
GO

/* Intentar mapear ParishId con lo que ya tengas en Locations.Sector (si coincide) */
UPDATE L
SET L.ParishId = P.ParishId
FROM dbo.Locations L
JOIN dbo.QuitoParishes P
    ON L.Sector = P.ParishName
WHERE L.ParishId IS NULL;
GO

/* Si todavía quedan Locations sin parroquia, las puedes revisar así: */
-- SELECT * FROM dbo.Locations WHERE ParishId IS NULL;

/* FK: Locations.ParishId -> QuitoParishes.ParishId */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Locations_QuitoParishes')
BEGIN
    ALTER TABLE dbo.Locations
    WITH CHECK ADD CONSTRAINT FK_Locations_QuitoParishes
    FOREIGN KEY (ParishId) REFERENCES dbo.QuitoParishes(ParishId);
END
GO

/* Index para filtros por parroquia */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Locations_ParishId' AND object_id=OBJECT_ID('dbo.Locations'))
BEGIN
    CREATE INDEX IX_Locations_ParishId ON dbo.Locations(ParishId);
END
GO


/* =========================================================
   3) ALERTS: índices para performance (gráficos y filtros)
   ========================================================= */

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Alerts_CreatedAt' AND object_id=OBJECT_ID('dbo.Alerts'))
BEGIN
    CREATE INDEX IX_Alerts_CreatedAt ON dbo.Alerts(CreatedAt) INCLUDE (Severity, StatusId, CategoryId, LocationId, IsDeleted);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Alerts_LocationId' AND object_id=OBJECT_ID('dbo.Alerts'))
BEGIN
    CREATE INDEX IX_Alerts_LocationId ON dbo.Alerts(LocationId) INCLUDE (CreatedAt, Severity, IsDeleted);
END
GO


/* =========================================================
   4) STATS SPs: por mes + Top parroquias (para tus gráficos)
   ========================================================= */

/* Alerts por mes (From/To) */
CREATE OR ALTER PROCEDURE dbo.sp_Stats_AlertsByMonth
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @FromDate IS NULL SET @FromDate = DATEFROMPARTS(YEAR(GETDATE()), 1, 1);
    IF @ToDate   IS NULL SET @ToDate   = GETDATE();

    ;WITH Months AS (
        SELECT DATEFROMPARTS(YEAR(@FromDate), MONTH(@FromDate), 1) AS MonthStart
        UNION ALL
        SELECT DATEADD(MONTH, 1, MonthStart)
        FROM Months
        WHERE MonthStart < DATEFROMPARTS(YEAR(@ToDate), MONTH(@ToDate), 1)
    )
    SELECT
        M.MonthStart,
        Total = COUNT(A.AlertId)
    FROM Months M
    LEFT JOIN dbo.Alerts A
        ON A.IsDeleted = 0
        AND A.CreatedAt >= M.MonthStart
        AND A.CreatedAt < DATEADD(MONTH, 1, M.MonthStart)
        AND A.CreatedAt >= @FromDate
        AND A.CreatedAt < DATEADD(DAY, 1, @ToDate)
    GROUP BY M.MonthStart
    ORDER BY M.MonthStart
    OPTION (MAXRECURSION 1000);
END
GO

/* Top 5 parroquias */
CREATE OR ALTER PROCEDURE dbo.sp_Stats_Top5Parishes
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @FromDate IS NULL SET @FromDate = DATEADD(MONTH, -6, GETDATE());
    IF @ToDate   IS NULL SET @ToDate   = GETDATE();

    SELECT TOP 5
        P.ParishName,
        Total = COUNT(A.AlertId)
    FROM dbo.Alerts A
    JOIN dbo.Locations L ON L.LocationId = A.LocationId
    JOIN dbo.QuitoParishes P ON P.ParishId = L.ParishId
    WHERE A.IsDeleted = 0
      AND A.CreatedAt >= @FromDate
      AND A.CreatedAt < DATEADD(DAY, 1, @ToDate)
    GROUP BY P.ParishName
    ORDER BY Total DESC, P.ParishName ASC;
END
GO


EXEC dbo.sp_Alerts_Create
 @Title=N'Prueba Febrero',
 @Description=N'Alerta de prueba',
 @Severity=2,
 @OccurredAt='2025-02-15',
 @CategoryId=1,
 @StatusId=1,
 @LocationId=1,
 @ReportedById=1;

EXEC dbo.sp_Alerts_Create
 @Title=N'Prueba Marzo',
 @Description=N'Alerta de prueba',
 @Severity=1,
 @OccurredAt='2025-03-10',
 @CategoryId=1,
 @StatusId=1,
 @LocationId=1,
 @ReportedById=1;

EXEC dbo.sp_Stats_AlertsByMonth @FromDate='2025-02-01', @ToDate='2025-03-31';
EXEC dbo.sp_Stats_Top5Parishes @FromDate='2025-01-01', @ToDate='2025-12-31';



USE SafeZoneDB_Quito_2026;
GO

-- 1) Trigger incorrecto (referencia Alerts.ParishId que no existe)
IF OBJECT_ID('dbo.trg_ValidateParish', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_ValidateParish;
GO

-- 2) Índice incorrecto (si alguien lo creó alguna vez)
IF EXISTS (SELECT 1 FROM sys.indexes 
           WHERE name = 'IX_Alerts_ParishId' 
             AND object_id = OBJECT_ID('dbo.Alerts'))
BEGIN
    DROP INDEX IX_Alerts_ParishId ON dbo.Alerts;
END
GO



USE SafeZoneDB_Quito_2026;
GO

CREATE OR ALTER VIEW dbo.vw_AlertsDetail
AS
SELECT
    a.AlertId,
    a.Title,
    a.Description,
    a.Severity,
    a.OccurredAt,
    a.CreatedAt,
    a.UpdatedAt,
    a.IsDeleted,
    a.DeletedAt,

    c.CategoryId,
    c.CategoryName,

    s.StatusId,
    s.StatusName,

    l.LocationId,
    l.Sector,
    l.Address,
    l.Latitude,
    l.Longitude,
    l.ParishId,          -- si está en Locations

    p.ParishName,        -- si tu Locations FK apunta a Parishes
    u.UserId AS ReportedById,
    u.FullName AS ReportedByName,
    u.Email AS ReportedByEmail
FROM dbo.Alerts a
LEFT JOIN dbo.AlertCategories c ON c.CategoryId = a.CategoryId
LEFT JOIN dbo.AlertStatuses  s ON s.StatusId   = a.StatusId
LEFT JOIN dbo.Locations      l ON l.LocationId = a.LocationId
LEFT JOIN dbo.Parishes       p ON p.ParishId   = l.ParishId
LEFT JOIN dbo.Users          u ON u.UserId     = a.ReportedById
WHERE a.IsDeleted = 0;
GO
