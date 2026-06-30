# UniManage Full ASP.NET MVC Starter Project

This ZIP is a **full starter project structure** for the UniManage University Course Management System based on your UI design.

## What is included
- ASP.NET Core MVC project
- role-based login and registration
- Student, Lecturer, and Administrator dashboards
- course, enrollment, assignment, submission, messaging, and reporting structure
- SQL Server database script
- clean design system close to your provided mockups

## Important note
This package is a **starter implementation** and not a fully finished production system.
It includes the complete project structure and major pages, but some advanced features are still placeholders, such as:
- file upload handling
- full grading workflow forms
- chart generation
- edit/delete forms for admin pages
- full prerequisite validation logic
- full messaging compose/reply page

## Visual Studio
This project targets **.NET 8**, so use **Visual Studio 2022 or newer**.

## How to run
1. Extract the ZIP.
2. Open `UniManage.csproj` in Visual Studio.
3. Update `appsettings.json` connection string if needed.
4. Run `Database/UniManageDB.sql` in SQL Server Management Studio.
5. Restore NuGet packages.
6. Run the project.

## Default flow
- Register a student, lecturer, or admin from the Register page.
- Login using the selected role.
- The system redirects to the matching dashboard.

## Recommended next steps
- add EF Core migrations
- build create/edit/delete forms
- add file upload for submissions and materials
- add reports with charts
- add message compose and reply actions
- add stronger password hashing such as ASP.NET Identity or PBKDF2
