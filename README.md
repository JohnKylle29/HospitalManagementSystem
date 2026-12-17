# Hospital Management System

A personal ASP.NET MVC project that models hospital operations from patient registration through outpatient care, inpatient admission, pharmacy dispensing, billing, and discharge.

## What the application covers

| Module | What it does |
| --- | --- |
| Dashboard | Shows registered patients, active OPD and IPD patients, and inpatients ready for discharge. Users with Billing access can see today's recorded collections. |
| Patients and Outpatient | Register and search patients, update demographics, open outpatient visits, record supplies, and admit patients to inpatient care. |
| Inpatient | Record diagnoses and supplies, review discharge eligibility, and record discharge. |
| Pharmacy and Inventory | Review case supplies, record dispensing, maintain supply quantities and prices, and print the current stock report with low-stock and out-of-stock filters. |
| Billing | Review case charges, record payments, and switch between unpaid cases and all billing records. The Collections Report shows saved payments, totals, and who recorded them for a selected date range. |
| Accounts and administration | Register and sign in, manage users and module permissions, and validate unique usernames and email addresses. |

A typical demo starts by registering a fictional patient and opening an outpatient visit. You can then follow a case through admission, supply usage, dispensing, payment, and discharge.

## Technology

- C#, .NET Framework 4.7.2, ASP.NET MVC 5, and Razor
- SQL Server via `System.Data.SqlClient`
- JavaScript, Bootstrap, jQuery, and DataTables
- Visual Studio 2022, IIS Express, and NuGet with `packages.config`

## Run locally

1. Open [HospitalManagementSystem.sln](HospitalManagementSystem.sln) in Visual Studio 2022 on Windows. Install the **ASP.NET and web development** workload and the **.NET Framework 4.7.2 targeting pack** if needed.
2. Create an empty `HMS_DB` database on your local SQL Server instance. Select `HMS_DB` and run [Database/01_CreateSchema.sql](Database/01_CreateSchema.sql). The script targets SQL Server 2019 and creates the application tables.
3. Copy [ConnectionStrings.example.config](HospitalManagementSystem/ConnectionStrings.example.config) to `HospitalManagementSystem/ConnectionStrings.config`. Set `HMS` to your development SQL Server instance. The example uses Windows authentication. Keep your local connection file out of Git.
4. Restore NuGet packages, build, and run with **IIS Express**. Use **Register** to create a development account. An authorized administrator or database owner can assign module permissions in the development environment. The schema script starts with an empty `Users` table.

Use synthetic patient data and a dedicated local development database for demos. This project is a portfolio demonstration.

When updating an older checkout, rename the connection string entry in your local configuration to `HMS`. The database name stays `HMS_DB`.

## Repository layout

- [Controllers](HospitalManagementSystem/Controllers) handle feature requests and SQL Server operations.
- [Models](HospitalManagementSystem/Models) contains view models and request types.
- [Views](HospitalManagementSystem/Views) contains Razor pages and feature partials.
- [Scripts](HospitalManagementSystem/Scripts) and [Content](HospitalManagementSystem/Content) contain browser scripts and styles.
- [Database](Database) contains the development schema script.

## Author

[John Kylle Eries A. Carreon](https://github.com/JohnKylle29)
