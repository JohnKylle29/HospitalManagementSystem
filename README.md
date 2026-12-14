# Hospital Management System

A personal C# project that models everyday hospital operations, from patient registration and outpatient visits to inpatient care, pharmacy, billing, and discharge. It brings those workflows into one web application so staff can follow a patient’s case across modules.

## What the application covers

| Module | What it does |
| --- | --- |
| Patients and outpatient care | Register and search patients, update demographics, create outpatient visits, and admit a patient from an outpatient case. |
| Inpatient care | Record diagnoses and supplies, check discharge readiness, and record discharge. |
| Pharmacy and inventory | Review supplies recorded against a case, track dispensing, and update stock as supplies are used. |
| Billing | Review case charges and payment status, record a payment, and check readiness for discharge. |
| Staff and user administration | Maintain staff records, manage user accounts and module access, and sign in to the application dashboard. |

A typical walkthrough starts by registering a fictional patient and opening an outpatient visit. From there, follow a case through admission, supply usage, dispensing, payment, and discharge.

## Technology

- C#, .NET Framework 4.7.2, ASP.NET MVC 5, and Razor
- SQL Server via `System.Data.SqlClient`
- JavaScript, Bootstrap, jQuery, and DataTables
- Visual Studio 2022, IIS Express, and NuGet with `packages.config`

## Run locally

1. Open [HospitalManagementSystem.sln](HospitalManagementSystem.sln) in Visual Studio 2022 on Windows. You’ll need the **ASP.NET and web development** workload and the **.NET Framework 4.7.2 targeting pack**.
2. Restore NuGet packages and build the solution.
3. Provision a local SQL Server database that matches the application’s expected schema. A database setup script and demo account are currently missing from the repository, so this step requires an existing development schema and development user.
4. Configure the `WMS_DBConnection` entry in your local `HospitalManagementSystem/Web.config` to point to that database. Keep connection details and credentials out of Git.
5. Start the application with **IIS Express** in Visual Studio and sign in using a development account.

Use fictional patient records and a dedicated local development database for demos. This project is a portfolio demonstration.

## Repository layout

- [Controllers](HospitalManagementSystem/Controllers) handles feature requests and SQL Server operations.
- [Models](HospitalManagementSystem/Models) contains view models and request types.
- [Views](HospitalManagementSystem/Views) contains Razor pages and feature partials.
- [Scripts](HospitalManagementSystem/Scripts) and [Content](HospitalManagementSystem/Content) contain browser scripts and styles.

## Author

[John Kylle Eries A. Carreon](https://github.com/JohnKylle29)
