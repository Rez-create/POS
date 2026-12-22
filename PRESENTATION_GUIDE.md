# POS Inventory Presentation Guide

Use this as a practical run sheet for an **8–10 minute** project presentation. Adjust the timing to match your assessor's instructions.

## 1. Prepare before presenting

- Open the project in Visual Studio and confirm it runs with IIS Express.
- Check that LocalDB is available and the application can connect to `App_Data\pos.mdf`.
- Sign in with a prepared demo account. Have a separate account ready if you plan to demonstrate role restrictions.
- Ensure the demo database has a few categories, active products with stock, and at least one previous sale. Avoid making last-minute changes to your only database copy.
- Open the dashboard and check the Products, Inventory, POS Checkout, Sales, and Users pages you plan to show.
- Have the ERD ready in the README or SQL Server Management Studio. If demonstrating CSV download, know where your browser saves downloaded files.
- Close unrelated windows, increase the browser zoom if needed, and keep a backup screenshot or exported ERD available in case of technical problems.

## 2. Suggested presentation flow

| Time | What to present |
| --- | --- |
| 0:00–0:45 | Introduce the project and the problem it addresses. |
| 0:45–1:30 | Explain the user roles and the main workflow. |
| 1:30–2:30 | Show the architecture and ERD. |
| 2:30–6:30 | Demonstrate a complete workflow in the application. |
| 6:30–7:30 | Explain validation, security, and transaction safety. |
| 7:30–8:30 | Show reports and CSV download; summarize benefits and limitations. |
| 8:30–10:00 | Answer questions or use the remaining time for a short demonstration. |

## 3. Opening: project and problem

You can say:

> “Good morning. My project is POS Inventory, a web-based point-of-sale and inventory system for a small retail business. It brings product management, stock tracking, checkout, and sales reporting into one application. It helps staff record sales consistently and lets authorized users review inventory and business activity.”

Then briefly state the core workflow:

> “A staff member selects products, creates a cart, takes payment, and completes a sale. The system records the sale and its items and updates stock. Managers and administrators can then review inventory and sales reports.”

Avoid claiming that it is hosted online or integrated with a live payment provider unless you have actually implemented those features.

## 4. Explain the technology and architecture

Point to the architecture diagram and explain it in plain language:

1. The user works with ASP.NET Web Forms pages.
2. C# code-behind handles page events and validates operations.
3. Shared helpers and repositories perform application and access-control checks.
4. ADO.NET sends parameterized SQL to SQL Server LocalDB.
5. The database stores users, products, categories, sales, sale items, and stock movements.

A concise description is:

> “The project uses C# and ASP.NET Web Forms on .NET Framework 4.7.2. It accesses SQL Server LocalDB using ADO.NET; it does not use ASP.NET Core MVC or Entity Framework.”

## 5. Explain the ERD

Show the ERD and identify the main relationships:

- One category can classify many products; each product references a category.
- One user can process many sales; each sale records its user.
- One sale can contain many sale items; each sale item references a product.
- Products and users are also referenced by stock movement records.

Explain the transaction design:

> “The sale header, sale items, and stock deductions are written in one database transaction. If a stock check fails, the transaction is rolled back so the system does not keep a partial sale.”

If asked about constraints, point out that foreign keys enforce the shown relationships. Product SKU, category name, username, and email duplicate checks are handled by application logic rather than database unique constraints.

## 6. Live demonstration: use one clear workflow

Keep the demo focused and follow this order:

1. **Dashboard:** Point out sales and stock summaries, the seven-day overview, and recent sales.
2. **Products:** Show the product list, search or category filter, and product IDs. Briefly mention active/inactive handling.
3. **Inventory:** Show on-hand quantities. If time allows, demonstrate a small stock adjustment with a clear reason and show that the adjustment is recorded.
4. **POS Checkout:** Search for a product, add it to the cart, and explain quantity, subtotal, discount, tax, payment, and change.
5. **Validation:** If safe in your demo environment, try an invalid or insufficient payment and show the helpful message. Do not complete that invalid transaction. Then enter sufficient payment and complete the sale.
6. **Receipt and sale history:** Show the receipt, then find the sale in Sales History. Point out the date and payment filters, sortable columns, and **Download CSV** button.
7. **CSV export:** Download the report and, if time permits, open it in a spreadsheet application to show the report is usable outside the system.

Do not spend too long clicking through every page. The completed sale is the strongest demonstration because it connects the interface, business rules, database, inventory, and report.

## 7. Explain security and validation

Mention only implemented behavior:

- Users sign in; protected pages require a session, and sensitive pages check roles on the server.
- Cashiers are limited to their own sales; administrators and managers can review sales according to their permissions.
- Passwords are stored as salted PBKDF2-SHA256 hashes, not as plain text.
- Checkout validates the cart, discount, payment amount, and payment method on the server.
- Sales use parameterized database commands and a transaction to keep sale and stock records consistent.

For deployment, note that the current `Web.config` has debugging enabled and should be configured appropriately before production use.

## 8. Close with a short summary

You can say:

> “POS Inventory provides a connected workflow for product and stock management, checkout, and sales reporting. Its main strength is that completing a sale updates both the sales records and stock within one transaction. The system can be extended in future with features such as more report formats, stronger database-level uniqueness constraints, and production deployment hardening. Thank you; I’m happy to answer questions.”

## 9. Questions you may be asked

**Why use a database transaction during checkout?**  
To save the sale, its line items, and stock deductions together, or roll them all back if a stock check or database operation fails.

**How are the relationships enforced?**  
Foreign keys connect products to categories, sales to users, sale items to sales and products, and stock movements to products and users.

**How does the system limit access?**  
It checks the signed-in session and user role on the server for protected operations. Cashier sales queries are limited to that cashier's user ID.

**Can reports be exported?**  
Yes. Sales History can download the rows matching the selected date and payment filters as a CSV file. Cashier access remains limited to that cashier's sales.

**What would you improve next?**  
Possible next steps include adding database-level unique constraints, adding more export formats, and completing production configuration and deployment hardening.

## Presenter reminders

- Explain the purpose before showing each screen.
- Use the ERD to explain how the transaction data is connected.
- Keep a steady pace and prioritize the successful end-to-end sale.
- If a live feature fails, explain the intended workflow and use your prepared backup; do not spend the presentation troubleshooting.
- Be clear about what is implemented and what would be future work.
