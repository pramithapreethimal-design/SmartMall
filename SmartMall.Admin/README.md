# React + Vite

This template provides a minimal setup to get React working in Vite with HMR and some ESLint rules.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the ESLint configuration

If you are developing a production application, we recommend using TypeScript with type-aware lint rules enabled. Check out the [TS template](https://github.com/vitejs/vite/tree/main/packages/create-vite/template-react-ts) for information on how to integrate TypeScript and [`typescript-eslint`](https://typescript-eslint.io) in your project.




# SmartMall Admin Panel – Project Handover

## 1. Project Overview

We are developing a role-based Admin Panel for the GCC SmartMall system.

The purpose is to allow different mall staff members to manage mall operations through one centralized dashboard.

We are using:

- **Backend:** ASP.NET Core Web API (.NET 10)
- **Frontend:** React + Vite
- **Database:** PostgreSQL through Supabase
- **Authentication:** ASP.NET Core Identity + JWT
- **Authorization:** Role-based and permission-based access control
- **Service communication:** HMAC request signing between the Admin API and Main API

## 2. What We Have Completed So Far

### Backend – SmartMall.Admin.API

We have implemented:

1. Admin authentication and JWT login.
2. ASP.NET Core Identity for admin accounts.
3. Role and permission management.
4. Six main admin roles:
   - MallOwner
   - MallManager
   - TechnicalOfficer
   - MarketingManager
   - ParkingManager
   - SecurityOfficer
5. Permission-based API authorization.
6. Admin management APIs:
   - View admins
   - Create admins
   - Update admins
   - Deactivate admins
   - Assign roles
7. Dashboard summary API.
8. Recent activity API.
9. Audit log API.
10. Roles API.
11. Secure communication with the Main API using HMAC.

### Main API Integration

The Admin API communicates with the existing SmartMall.API.

We have implemented internal endpoints for:

- Checking the Main API connection.
- Retrieving shops.
- Creating shops.
- Updating shops.

The Admin API signs requests using HMAC, and the Main API verifies those signatures.

### Frontend – SmartMall.Admin

We have implemented:

- Admin login page.
- Role-aware dashboard selection.
- Owner Dashboard.
- Mall Manager Dashboard.
- Parking Manager Dashboard.
- Security Officer Dashboard.
- Marketing Manager Dashboard.
- Technical Officer Dashboard.
- Admin Management page.
- Shops Management page.
- Add Shop functionality.
- Edit Shop functionality.
- Permission-based navigation.

The six dashboards currently have different role-specific layouts. Some operational statistics and features are still placeholders and need backend integration.

## 3. Project Architecture

There are three important parts:

**1. SmartMall.Admin**

React frontend. Admin users interact with this application.

**2. SmartMall.Admin.API**

Handles admin authentication, JWT, roles, permissions, admin management, dashboards, and audit logs.

**3. SmartMall.API**

The existing Main API. It owns the actual mall operational data, including shops and other mall information.

The Admin API communicates with the Main API through protected internal endpoints using HMAC.

The Admin API has its own Supabase database for admin-related information. It should not directly access the Main API operational database.

## 4. How to Run the Project Locally

### Requirements

Install:

- Git
- .NET 10 SDK
- Node.js and npm
- Visual Studio or Visual Studio Code
- Access to the required Supabase development database

### Step 1 – Clone the Repository

```powershell
git clone https://github.com/pramithapreethimal-design/SmartMall.git
cd SmartMall
```

Switch to the development branch:

```powershell
git checkout smartmall-admin-panel
```

Pull the latest changes:

```powershell
git pull origin smartmall-admin-panel
```

### Step 2 – Configure Backend Secrets

Open the `SmartMall.Admin.API` project in Visual Studio.

Configure local development settings using Visual Studio User Secrets or environment variables.

Required configuration includes:

- Admin database connection string.
- JWT signing secret.
- JWT issuer.
- JWT audience.
- Main API base URL.
- HMAC signing secret.

Do not copy production secrets from another developer.

Each developer should create their own development secrets.

### Step 3 – Configure the Main API

Open the `SmartMall.API` project.

Configure its local HMAC verification secret.

**Important:** The HMAC secret configured in SmartMall.API must match the HMAC secret configured in SmartMall.Admin.API on the same developer's machine.

Each developer can generate a different secret.

For example:

- Developer A: Admin API secret A + Main API secret A.
- Developer B: Admin API secret B + Main API secret B.

The two developers do not need to share HMAC secrets.

### Step 4 – Run the Main API

Open `SmartMall.API` in Visual Studio.

Set it as the startup project and run it.

Check the local URL and configure the Admin API's `MainApi:BaseUrl` to match it.

### Step 5 – Run the Admin API

Open `SmartMall.Admin.API` in Visual Studio.

Set it as the startup project and run it.

The development Swagger URL used in our current setup is:

```text
https://localhost:7041/swagger
```

The API should connect successfully to the Admin database.

### Step 6 – Run the React Frontend

Open a PowerShell terminal:

```powershell
cd SmartMall.Admin
npm install
```

Configure the frontend `.env` file:

```env
VITE_API_BASE_URL=https://localhost:7041/api
```

Then start the frontend:

```powershell
npm run dev -- --port 5173 --strictPort
```

Open:

```text
http://localhost:5173
```

### Step 7 – Login

Login using an existing MallOwner account that has been provisioned in the Admin database.

The MallOwner account must have the required permissions, including `admins.create`, to create other administrators.

Admin account creation is not public registration.

## 5. What Does My Friend Need to Configure?

My friend does not need my personal HMAC secret.

They can generate their own random development secret and configure it in both local APIs.

They need:

1. Access to the GitHub repository.
2. .NET 10 SDK.
3. Node.js and npm.
4. Their own local development configuration.
5. An approved Admin database connection if they need to use the shared Admin database.
6. Their own JWT signing secret.
7. Their own matching HMAC secret in their local Admin API and Main API.
8. A valid MallOwner account if they need to test admin creation.

**Important distinction:**

HMAC is only required for signed communication between the Admin API and Main API.

HMAC is not required for:
- Opening the React frontend.
- Logging into the Admin API.
- Creating an admin account through the Admin Management endpoint.

The Admin API still needs its database, JWT configuration, and a MallOwner account to perform those operations.

If my friend uses the same Supabase development database, changes to admin accounts will affect that shared database. We should only provide database access to authorized collaborators.

## 6. What We Plan to Do Next

### Phase 1 – Complete Admin Management

- Add Edit Admin UI.
- Add Deactivate Admin UI.
- Add Role Assignment UI.
- Improve validation and error handling.

### Phase 2 – Complete Role-Specific Dashboards

Connect each dashboard to real backend data.

- Mall Owner: overall mall statistics.
- Mall Manager: shops, dining, entertainment, facilities.
- Parking Manager: parking availability and parking operations.
- Security Officer: security operations and incident information.
- Marketing Manager: promotions and campaign statistics.
- Technical Officer: system health and technical information.

### Phase 3 – Expand Mall Management

- Dining management.
- Entertainment management.
- Promotions management.
- Parking management.
- Facilities management.
- Security management.
- Mall maps management.

### Phase 4 – Security Improvements

- Review all API authorization policies.
- Improve HMAC replay protection for production.
- Use secure secret management.
- Improve audit logging.
- Test access restrictions for every role.

### Phase 5 – Testing and Deployment

- Test all six roles.
- Test permission restrictions.
- Test Admin API to Main API communication.
- Test frontend and backend integration.
- Prepare production deployment.

## 7. Important Development Rules

1. Never commit `.env` files or real secrets to GitHub.
2. Never share production JWT or HMAC secrets.
3. Use local User Secrets or environment variables.
4. Each developer can generate their own HMAC secret.
5. The two APIs on one developer's machine must use matching HMAC secrets.
6. Do not directly access the Main API operational database from the Admin API.
7. Always enforce permissions on the backend, not only in React.
8. Do not delete existing roles or database records without discussing it first.

**Current Status:** The authentication foundation, role and permission system, initial dashboards, Admin Management APIs, and Shops Management integration are implemented. We are now continuing with the remaining admin UI features, real dashboard data, and additional mall management modules.
