-- HospitalManagementSystem schema reconstructed from the application source.
-- SQL Server 2019. Select a new, empty development database before running.
-- Set @ExpectedDatabase to the approved database name if it differs.
-- String lengths, decimal scale, keys, and indexes are reconstruction choices.
-- No database, accounts, or sample records are created by this script.

DECLARE @ExpectedDatabase sysname = N'HMS_DB';

IF DB_ID() <= 4 OR DB_NAME() <> @ExpectedDatabase
    THROW 50001, 'Select the expected HMS development database before running this script.', 1;

IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 50002, 'The target already contains user tables. Use a new development database.', 1;

IF @@TRANCOUNT <> 0
    THROW 50003, 'Run this script outside an existing transaction.', 1;

SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    CREATE TABLE dbo.Users
    (
        UserID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        FullName nvarchar(200) NOT NULL,
        Username nvarchar(100) NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
        Email nvarchar(254) NOT NULL,
        [Password] nvarchar(255) NOT NULL,
        Department nvarchar(100) NOT NULL,
        [Role] nvarchar(50) NOT NULL CONSTRAINT DF_Users_Role DEFAULT (N'User'),
        ProfilePicture nvarchar(500) NULL,
        CanAccessPatients bit NOT NULL CONSTRAINT DF_Users_CanAccessPatients DEFAULT (0),
        CanAccessPharmacy bit NOT NULL CONSTRAINT DF_Users_CanAccessPharmacy DEFAULT (0),
        CanAccessBilling bit NOT NULL CONSTRAINT DF_Users_CanAccessBilling DEFAULT (0),
        CanAccessUsers bit NOT NULL CONSTRAINT DF_Users_CanAccessUsers DEFAULT (0)
    );

    -- Audit user IDs can be null and remain recorded after an account is deleted.
    CREATE TABLE dbo.Patients
    (
        PatientID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Patients PRIMARY KEY,
        FirstName nvarchar(100) NOT NULL,
        MiddleName nvarchar(100) NULL,
        LastName nvarchar(100) NOT NULL,
        BirthDate date NULL,
        Age smallint NULL,
        Gender nvarchar(50) NOT NULL,
        CivilStatus nvarchar(50) NOT NULL,
        [Address] nvarchar(500) NOT NULL,
        DateCreated datetime2(3) NOT NULL,
        DateUpdated datetime2(3) NULL,
        UpdatedBy int NULL,
        IsOutpatient bit NOT NULL CONSTRAINT DF_Patients_IsOutpatient DEFAULT (0),
        IsInpatient bit NOT NULL CONSTRAINT DF_Patients_IsInpatient DEFAULT (0),
        IsDischarge bit NOT NULL CONSTRAINT DF_Patients_IsDischarge DEFAULT (0),
        HasSupply bit NOT NULL CONSTRAINT DF_Patients_HasSupply DEFAULT (0)
    );

    CREATE TABLE dbo.Complains
    (
        ComplainID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Complains PRIMARY KEY,
        PatientID int NOT NULL CONSTRAINT FK_Complains_Patients REFERENCES dbo.Patients (PatientID),
        ComplainText nvarchar(max) NOT NULL,
        DateComplain datetime2(3) NOT NULL
    );

    -- Patient registration creates the patient. The OPD insert generates the case.
    CREATE TABLE dbo.OPDPatients
    (
        CaseID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_OPDPatients PRIMARY KEY,
        PatientID int NOT NULL CONSTRAINT FK_OPDPatients_Patients REFERENCES dbo.Patients (PatientID),
        OPDDate datetime2(3) NOT NULL
    );

    -- Admission reuses the OPD CaseID and generates a separate InpatientID.
    CREATE TABLE dbo.IPDPatients
    (
        InpatientID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_IPDPatients PRIMARY KEY,
        CaseID int NOT NULL CONSTRAINT FK_IPDPatients_OPDPatients REFERENCES dbo.OPDPatients (CaseID),
        PatientID int NOT NULL CONSTRAINT FK_IPDPatients_Patients REFERENCES dbo.Patients (PatientID),
        IPDDate datetime2(3) NOT NULL,
        UserIdDischargedBy int NULL
    );

    CREATE TABLE dbo.Diagnosis
    (
        DiagnoseID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Diagnosis PRIMARY KEY,
        CaseID int NOT NULL CONSTRAINT FK_Diagnosis_OPDPatients REFERENCES dbo.OPDPatients (CaseID),
        DiagnoseText nvarchar(max) NOT NULL,
        DateDiagnose datetime2(3) NOT NULL
    );

    CREATE TABLE dbo.MedicalSupply
    (
        SupplyID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_MedicalSupply PRIMARY KEY,
        SupplyName nvarchar(200) NOT NULL,
        SupplyPrice decimal(19, 2) NOT NULL,
        SupplyQty int NOT NULL,
        DateAdded datetime2(3) NOT NULL,
        DateUpdated datetime2(3) NULL,
        UpdatedBy int NULL
    );

    CREATE TABLE dbo.Pharmacy
    (
        PharmacyID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Pharmacy PRIMARY KEY,
        CaseID int NOT NULL CONSTRAINT FK_Pharmacy_OPDPatients REFERENCES dbo.OPDPatients (CaseID),
        SupplyID int NOT NULL CONSTRAINT FK_Pharmacy_MedicalSupply REFERENCES dbo.MedicalSupply (SupplyID),
        SupplyQtyUsed int NOT NULL,
        DateSupplied datetime2(3) NOT NULL,
        IsMedicineGiven bit NOT NULL CONSTRAINT DF_Pharmacy_IsMedicineGiven DEFAULT (0),
        CONSTRAINT UQ_Pharmacy_Case_Supply UNIQUE (CaseID, SupplyID)
    );

    CREATE TABLE dbo.Billing
    (
        BillingID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Billing PRIMARY KEY,
        CaseID int NOT NULL CONSTRAINT FK_Billing_OPDPatients REFERENCES dbo.OPDPatients (CaseID),
        SupplyID int NOT NULL CONSTRAINT FK_Billing_MedicalSupply REFERENCES dbo.MedicalSupply (SupplyID),
        SupplyQtyUsed int NOT NULL,
        DateSupplied datetime2(3) NOT NULL,
        CONSTRAINT UQ_Billing_Case_Supply UNIQUE (CaseID, SupplyID)
    );

    CREATE TABLE dbo.BillingDetails
    (
        BillingDetailsID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_BillingDetails PRIMARY KEY,
        -- The model exposes BillingID. The app records payment against CaseID and omits BillingID.
        BillingID int NULL,
        CaseID int NOT NULL CONSTRAINT FK_BillingDetails_OPDPatients REFERENCES dbo.OPDPatients (CaseID),
        TotalPrice decimal(19, 2) NOT NULL,
        PaidDate datetime2(3) NOT NULL,
        UserIdPaidBy int NULL,
        IsForDischarge bit NOT NULL CONSTRAINT DF_BillingDetails_IsForDischarge DEFAULT (0)
    );

    CREATE TABLE dbo.Staff
    (
        StaffID int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Staff PRIMARY KEY,
        FirstName nvarchar(100) NOT NULL,
        MiddleName nvarchar(100) NULL,
        LastName nvarchar(100) NOT NULL,
        BirthDate date NULL,
        Age smallint NULL,
        Gender nvarchar(50) NOT NULL,
        CivilStatus nvarchar(50) NOT NULL,
        [Address] nvarchar(500) NOT NULL,
        Department nvarchar(100) NOT NULL
    );

    CREATE INDEX IX_Complains_Patient_Date ON dbo.Complains (PatientID, DateComplain DESC);
    CREATE INDEX IX_OPDPatients_Patient_Case ON dbo.OPDPatients (PatientID, CaseID DESC);
    CREATE INDEX IX_IPDPatients_Patient_Case ON dbo.IPDPatients (PatientID, CaseID DESC);
    CREATE INDEX IX_IPDPatients_Case ON dbo.IPDPatients (CaseID);
    CREATE INDEX IX_Diagnosis_Case_Date ON dbo.Diagnosis (CaseID, DateDiagnose DESC);
    CREATE INDEX IX_BillingDetails_Case_PaidDate ON dbo.BillingDetails (CaseID, PaidDate DESC);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
