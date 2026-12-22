# POS Inventory

POS Inventory is a web-based point-of-sale and inventory management system built with ASP.NET Web Forms, C#, ADO.NET, and SQL Server LocalDB. It supports product and category management, staff roles, stock adjustments, checkout, and sales reporting.

---

## Contents

- [Overview and features](#1-overview-and-features)
- [Technology and architecture](#2-technology-and-architecture)
- [Application pages](#3-application-pages)
- [Database design and ERD](#4-database-design-and-erd)
- [Setup and database diagrams](#5-setup-and-database-diagrams)
- [Project structure](#6-project-structure)
- [Security and operational notes](#7-security-and-operational-notes)

---

## 1. Overview and Features

The system helps a small retail business manage its product catalogue, current stock, point-of-sale transactions, and sales history in one application.

| Role | Main capabilities |
| --- | --- |
| Admin | Manage staff accounts and roles; manage products, categories, inventory, and sales. |
| Manager | Manage products, categories, and stock; review sales and dashboard reports. |
| Cashier | Process sales and view only their own sales and receipts. |

### Key functionality

- Add, edit, search, filter, activate, and deactivate products; inactive products are retained for historical records.
- Create and manage categories; deletion is blocked while products reference a category.
- Adjust stock with a reason and a recorded user, date, and before/after quantity.
- Search for products, maintain a session-based cart, calculate discount, 16% tax, payment, and change, and complete a sale. Product, category, user, sales, and cart tables default to ascending ID order.
- Save each sale, its items, and stock deductions in one database transaction.
- View dashboard totals, seven-day sales, recent sales, filtered and sortable sales history, download filtered reports as CSV, inspect sale details, and print receipts.
- Create accounts through administrator setup or the Admin-only user-management page; this is not public self-registration.

---

## 2. Technology and Architecture

| Technology | Use in this project |
| --- | --- |
| C# and .NET Framework 4.7.2 | Application code and runtime target |
| ASP.NET Web Forms | `.aspx` pages, master page, and code-behind request handling |
| ADO.NET (`System.Data.SqlClient`) | Parameterized SQL queries and database transactions |
| SQL Server LocalDB | Relational database stored in `App_Data\pos.mdf` |
| HTML and CSS | Page markup and interface styling |

The application uses Web Forms pages for the UI, code-behind files for page workflows, shared helpers/repositories in `DatabaseServices.cs` and `SalesHelper.cs`, and SQL Server tables for persistence. It does not use ASP.NET Core MVC, Entity Framework, Razor, or ASP.NET Identity.

```mermaid
flowchart LR
    User --> WebForms[ASP.NET Web Forms pages]
    WebForms --> CodeBehind[C# code-behind]
    CodeBehind --> Helpers[Auth and data repositories]
    Helpers --> ADO[ADO.NET parameterized SQL]
    ADO --> DB[(SQL Server LocalDB)]
```

---

## 3. Application Pages

| Page | Purpose |
| --- | --- |
| `Login.aspx`, `Logout.aspx` | Sign in and end the current session. |
| `AdminSetup.aspx`, `Users.aspx` | Create the first local administrator and manage staff accounts. |
| `Dashboard.aspx` | Show sales totals, product/stock totals, the seven-day overview, and recent sales. |
| `Products.aspx`, `ProductCreate.aspx`, `ProductEdit.aspx`, `ProductDetails.aspx` | Search and manage the product catalogue. |
| `Categories.aspx` | Add, edit, activate/deactivate, or safely delete categories. |
| `Inventory.aspx`, `StockAdjust.aspx` | Review stock and record auditable adjustments. |
| `POSCheckout.aspx` | Build a cart, calculate the sale, accept payment, and update inventory. |
| `Sales.aspx`, `SaleDetails.aspx`, `Receipt.aspx` | Filter and sort sales, download report data as CSV, inspect items, and print receipts. |
| `AccessDenied.aspx` | Explain when an authenticated user lacks the required role. |

---

### Web Forms Request Flow

A request is handled by an ASP.NET Web Forms page, its C# code-behind, shared helpers, and parameterized ADO.NET operations.

### Architecture Diagram

```mermaid
%%{init: {"theme": "neutral", "themeVariables": {"background": "#ffffff", "primaryColor": "#ffffff", "primaryTextColor": "#000000", "primaryBorderColor": "#000000", "secondaryColor": "#ffffff", "secondaryTextColor": "#000000", "secondaryBorderColor": "#000000", "tertiaryColor": "#ffffff", "tertiaryTextColor": "#000000", "tertiaryBorderColor": "#000000", "lineColor": "#000000", "textColor": "#000000", "mainBkg": "#ffffff", "nodeBkg": "#ffffff", "nodeBorder": "#000000", "nodeTextColor": "#000000", "clusterBkg": "#ffffff", "clusterBorder": "#000000", "edgeLabelBackground": "#ffffff", "titleColor": "#000000"}}}%%
flowchart TD
    U["Users: Admin, Cashier, Manager"]

    subgraph PRESENTATION["Presentation Layer"]
        V["ASP.NET Web Forms pages"]
        UI["HTML and CSS"]
    end

    subgraph APPLICATION["Application Layer"]
        R["Web Forms page events"]
        C["C# code-behind"]
        AUTH["Session and role checks"]
        S["Business rules and validation"]
    end

    subgraph DATA["Data Access Layer"]
        CTX["Shared data helpers"]
        EF["ADO.NET SqlClient"]
    end

    DB[("SQL Server LocalDB")]
    ID["Custom Users table"]

    U --> V
    V <--> UI
    UI --> R
    R --> C
    C --> AUTH
    AUTH --> S
    S --> CTX
    CTX --> EF
    EF <--> DB
    DB --- ID
```

### Architecture Components

| Component | Responsibility |
| --- | --- |
| ASP.NET Web Forms pages | Render the user interface and collect input |
| C# code-behind | Handle page events and coordinate workflows |
| Auth helper | Enforce login and role checks on protected pages |
| Data repositories | Apply product and inventory rules and access SQL Server |
| ADO.NET SqlClient | Execute parameterized queries and transactions |
| SQL Server LocalDB | Store users, products, categories, sales, and stock movements |

### Request Lifecycle

```mermaid
%%{init: {"theme": "neutral", "themeVariables": {"background": "#ffffff", "primaryColor": "#ffffff", "primaryTextColor": "#000000", "primaryBorderColor": "#000000", "secondaryColor": "#ffffff", "secondaryTextColor": "#000000", "secondaryBorderColor": "#000000", "tertiaryColor": "#ffffff", "tertiaryTextColor": "#000000", "tertiaryBorderColor": "#000000", "lineColor": "#000000", "textColor": "#000000", "mainBkg": "#ffffff", "nodeBkg": "#ffffff", "nodeBorder": "#000000", "nodeTextColor": "#000000", "clusterBkg": "#ffffff", "clusterBorder": "#000000", "edgeLabelBackground": "#ffffff", "titleColor": "#000000"}}}%%
sequenceDiagram
    actor User
    participant View as Web Forms page
    participant Event as Page event
    participant Code as C# code-behind
    participant Auth as Session / role checks
    participant Logic as Business rules
    participant Data as ADO.NET helper
    participant Db as SQL Server LocalDB

    User->>View: Submit a form or select an action
    View->>Event: Raise a Web Forms event
    Event->>Code: Run the page handler
    Code->>Auth: Check session and role
    Auth-->>Code: Allow or redirect
    Code->>Logic: Validate the requested operation
    Logic->>Data: Execute parameterized SQL
    Data->>Db: Read or write records
    Db-->>Data: Query result or completion
    Data-->>Logic: Return data or save result
    Logic-->>Code: Complete the workflow
    Code-->>View: Bind results or show feedback
    View-->>User: Render the response
```

A typical request begins with a Web Forms postback. The page handler validates the input, calls shared business or data-access helpers, and binds results or feedback back to the page.

---



## 4. Database Design and ERD

The ERD below was checked against the project's LocalDB schema. The foreign keys in the database enforce the relationships shown; each parent may have zero or many child records.

### Entity Relationship Diagram

The diagram below is a fixed-layout rendering of the inspected LocalDB schema. Its table positions and straight, right-angle connectors are explicit, so relationship lines do not cross. A single bar marks the `1` side and the crow's-foot marks the `0..many` side.

![POS Inventory database ERD with orthogonal, non-crossing relationship lines](Database/POSInventory-ERD.svg)

[Open the ERD image directly](Database/POSInventory-ERD.svg).

### Relationship Summary

| Parent Table | Child Table | Cardinality | Foreign key |
| --- | --- | --- | --- |
| Categories | Products | 1 to 0..many | `Products.CategoryId` |
| Users | Sales | 1 to 0..many | `Sales.UserId` |
| Sales | SaleItems | 1 to 0..many | `SaleItems.SaleId` |
| Products | SaleItems | 1 to 0..many | `SaleItems.ProductId` |
| Products | StockMovements | 1 to 0..many | `StockMovements.ProductId` |
| Users | StockMovements | 1 to 0..many | `StockMovements.UserId` |

All primary keys are integer keys assigned by the application, not SQL identity columns. Product SKU, category name, username, and email duplicates are checked in application logic; the database does not currently declare unique constraints for those values.

### Data Integrity Rules

- Foreign keys prevent sales, sale items, and stock movements from referencing missing parent records.
- `StockMovements` has check constraints requiring a non-zero quantity change and a non-negative new quantity.
- Checkout writes the sale header, sale items, and stock deductions in one transaction; failed stock checks roll back the transaction.
- Product and user uniqueness checks are currently application-level rather than database unique constraints.

---

## 5. Setup and Database Diagrams

### Prerequisites

- Visual Studio with ASP.NET and web development support.
- SQL Server LocalDB (installed with Visual Studio workloads in many setups).
- SQL Server Management Studio, if you want to generate a visual database diagram.

### Run the application

1. Open `POSInventorySystem.slnx` in Visual Studio and allow NuGet packages to restore.
2. Confirm that `Web.config` points to the database file in `App_Data`.
3. Run the project with IIS Express. This Web Forms application uses LocalDB and does not require EF migrations or `dotnet run`.
4. From the local machine, open `AdminSetup.aspx` once to create the first administrator, then sign in and create staff accounts.
5. For a fresh database, run `Database/StockMovements.sql` once. Run `Database/SampleData.sql` only when demo records are needed and an active admin exists.

### Generate a diagram in SQL Server Management Studio

1. Connect to `(localdb)\MSSQLLocalDB` using Windows Authentication.
2. Find the database attached from `App_Data` in Object Explorer and expand it.
3. Right-click **Database Diagrams**, choose **New Database Diagram**, then add `Categories`, `Products`, `Users`, `Sales`, `SaleItems`, and `StockMovements`.
4. The diagram shows declared foreign-key relationships; save it from the diagram window for the presentation.

The Mermaid ERD above is a portable diagram based on the same inspected LocalDB schema. If SSMS prompts to install diagram support objects, accept only if you are comfortable changing the local database.



### Setup Flow

```mermaid
%%{init: {"theme": "neutral", "themeVariables": {"background": "#ffffff", "primaryColor": "#ffffff", "primaryTextColor": "#000000", "primaryBorderColor": "#000000", "secondaryColor": "#ffffff", "secondaryTextColor": "#000000", "secondaryBorderColor": "#000000", "tertiaryColor": "#ffffff", "tertiaryTextColor": "#000000", "tertiaryBorderColor": "#000000", "lineColor": "#000000", "textColor": "#000000", "mainBkg": "#ffffff", "nodeBkg": "#ffffff", "nodeBorder": "#000000", "nodeTextColor": "#000000", "clusterBkg": "#ffffff", "clusterBorder": "#000000", "edgeLabelBackground": "#ffffff", "titleColor": "#000000"}}}%%
flowchart LR
    A["Open solution in Visual Studio"] --> B["Restore NuGet packages"]
    B --> C["Run with IIS Express"]
    C --> D["Create first admin via AdminSetup.aspx"]
    D --> E["Sign in"]
```

---

## 6. Database Configuration

### Database Connection

`Web.config` defines the `POSInventory` connection string. It attaches `App_Data\pos.mdf` to `(LocalDB)\MSSQLLocalDB` with Windows integrated security. Keep production database files and credentials out of source control, and use an appropriately secured SQL Server configuration for deployment.

### Environment Settings

This ASP.NET Web Forms project reads its connection string from `Web.config`; it does not use ASP.NET Core environment-specific `appsettings` files. Do not commit production credentials or database files to source control.

### User Roles

The application stores users in its custom `Users` table and checks roles in page code. Admin users manage users, products, and categories; Managers can access management and reporting features; Cashiers process sales and view permitted transaction data.

### Database Initialization

For this Web Forms application, create the initial administrator through `AdminSetup.aspx` from the local machine before exposing the app remotely. Enter a username and password of at least eight characters; the setup fills the required name and email fields automatically. The page is available only while the `Users` table is empty, and stores the password as a salted PBKDF2-SHA256 hash. After the first account is created, the setup page redirects to login and cannot create another initial account.

After signing in as an administrator, open **Users** to create staff accounts, assign Admin, Manager, or Cashier roles, change roles, and activate or deactivate accounts. Passwords are stored as salted PBKDF2-SHA256 hashes; at least one active administrator must remain.

Run `Database/StockMovements.sql` once against the configured database to enable stock-adjustment history. The script only creates the missing table and index.

---

## 7. Project Structure

The project uses ASP.NET Web Forms pages with C# code-behind files:

| Files or folder | Responsibility |
| --- | --- |
| `*.aspx` and `*.aspx.cs` | Page markup and server-side event workflows |
| `*.aspx.designer.cs` | Web Forms control declarations |
| `DatabaseServices.cs`, `SalesHelper.cs`, `PasswordHasher.cs` | Shared database, role, and password helpers |
| `Database/` | SQL scripts for sample data and stock-movement support |
| `App_Data/` | Local SQL Server database file |
| `Content/Site.css` | Shared page and responsive styles |
| `Web.config` | .NET Framework settings and LocalDB connection string |
| `POSInventorySystem.csproj` | Project references, build settings, and content files |

---

## 8. Security Considerations

Security matters because POS Inventory handles user accounts, sales transactions, and inventory records.

### Authentication and Authorization

- Authentication uses the application's custom `Users` table and session state.
- Protected pages call shared login and role checks on the server.
- Restrict user, product, and category administration to permitted roles.
- Keep the initial administrator setup page unavailable after the first account is created.

### Input Validation

- Validate user input on the server as well as in browser controls.
- Apply business rules to prices, quantities, identifiers, and checkout totals.
- Encode user-visible text and avoid rendering untrusted input as raw HTML.
- Show a safe message to users instead of exposing database exception details.

### Database Security

- Use parameterized `System.Data.SqlClient` commands for user-supplied values.
- Restrict database file and server access to authorized users.
- Protect connection strings and credentials, and back up the database regularly.

### Sales and Inventory Integrity

- Perform sale creation, sale item insertion, and stock deductions within a consistent database transaction.
- Check stock availability before completing a sale.
- Maintain transaction and stock movement records where required.

### Web Application Security

- Use HTTPS in deployed environments and configure session settings securely.
- Keep the .NET Framework and NuGet dependencies updated.
- Avoid exposing detailed exception messages or recording passwords and other secrets.
- Review Web Forms event validation and server-side authorization on state-changing actions.

### Deployment Security

- Protect production connection strings and database files.
- Set `debug="false"` in `Web.config` for deployment; the current local configuration has debugging enabled.
- Restrict database access and keep server software updated.

### Security Layers

```mermaid
%%{init: {"theme": "neutral", "themeVariables": {"background": "#ffffff", "primaryColor": "#ffffff", "primaryTextColor": "#000000", "primaryBorderColor": "#000000", "secondaryColor": "#ffffff", "secondaryTextColor": "#000000", "secondaryBorderColor": "#000000", "tertiaryColor": "#ffffff", "tertiaryTextColor": "#000000", "tertiaryBorderColor": "#000000", "lineColor": "#000000", "textColor": "#000000", "mainBkg": "#ffffff", "nodeBkg": "#ffffff", "nodeBorder": "#000000", "nodeTextColor": "#000000", "clusterBkg": "#ffffff", "clusterBorder": "#000000", "edgeLabelBackground": "#ffffff", "titleColor": "#000000"}}}%%
flowchart TD
    REQ["Web Forms request"] --> AUTHN{"Signed in and role allowed?"}
    AUTHN -- No --> DENY["Redirect or deny access"]
    AUTHN -- Yes --> MODEL["Server-side validation"]
    MODEL -- Invalid --> ERR["Show validation feedback"]
    MODEL -- Valid --> DATA["ADO.NET parameterized SQL"]
    DATA --> TX["Sale and stock transaction"]
    TX --> OK["Commit or Rollback"]
    OK --> RESP["Render page with safe feedback"]
```

---

## 9. Project Summary

POS Inventory is an ASP.NET Web Forms application for managing products, stock, users, and point-of-sale transactions. It uses C# code-behind, ADO.NET, and SQL Server LocalDB to support checkout, stock tracking, and sales reporting.

> POS Inventory: Manage sales and stock in one place.