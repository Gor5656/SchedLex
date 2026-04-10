# SchedLex MVP

SchedLex is a demo court hearing scheduling platform built as an MVP for local demos and prototyping.

## Tech stack

- Backend: ASP.NET Core Web API (.NET 8)
- Frontend: React + TypeScript + Vite
- Database: SQLite with Entity Framework Core
- API docs: Swagger
- Auth: simple JWT bearer authentication with seeded demo users

## Project structure

```text
SchedLex_Test/
|-- README.md
|-- NuGet.Config
|-- SchedLex_Test/
|   |-- Controllers/
|   |-- DTOs/
|   |-- Data/
|   |-- Models/
|   |-- Services/
|   |-- Properties/
|   |-- Program.cs
|   |-- appsettings.json
|-- schedlex-client/
|   |-- src/
|   |   |-- api/
|   |   |-- components/
|   |   |-- pages/
|   |   |-- types/
|   |   |-- App.tsx
|   |   |-- main.tsx
|   |   |-- styles.css
|   |-- package.json
|   |-- vite.config.ts
```

## Backend overview

- `Controllers/`: CRUD endpoints for participants, court cases, courtrooms, availability blocks, hearings, and scheduling endpoints.
- `DTOs/`: request and response contracts used by the API.
- `Data/`: EF Core `AppDbContext` plus startup seed data.
- `Models/`: core domain entities and enums.
- `Services/`: scheduling logic and hearing validation.
- `AuthController` and `UsersController`: login and admin user management.
- `CourtroomAvailabilityController`: courtroom busy-block management.

## Frontend overview

- `pages/`: dashboard and management screens.
- `components/`: reusable layout, banners, badges, and stat cards.
- `api/`: fetch wrappers and typed API calls.
- `types/`: shared frontend types.

## Scheduling algorithm

The scheduling service keeps the MVP intentionally simple:

1. Load the selected court case and its assigned judge, prosecutor, and defender.
2. Collect busy blocks for those three participants inside the requested range.
3. Collect already scheduled hearings in the same range.
4. Collect courtroom busy blocks in the same range.
5. Scan the requested date range in 30-minute increments.
6. Ignore weekends and time outside the demo workday window of `09:00` to `17:00`.
7. For each candidate start time:
   - Reject it if any assigned participant is blocked.
   - Reject it if any assigned participant is already in another scheduled hearing.
   - Reject it if a courtroom has an existing hearing or courtroom availability block.
   - Pick the first courtroom with no conflict.
8. Return the earliest valid suggestions.
9. When the user confirms one slot, validate it again before saving to avoid double booking.
10. Admin users can request an override when scheduling; Judge and Assistant users cannot.

## Seeded demo data

Startup seeding includes:

- 3 application users:
  - `admin@schedlex.local` / `Admin123!`
  - `judge@schedlex.local` / `Judge123!`
  - `assistant@schedlex.local` / `Assistant123!`
- 2 defender application users:
  - `defender.ava@schedlex.local` / `Defender123!`
  - `defender.michael@schedlex.local` / `Defender123!`
- 2 judges
- 2 prosecutors
- 2 defenders
- 2 courtrooms
- courtroom availability busy blocks
- 3 court cases
- several availability conflicts
- 2 pre-scheduled hearings

## Roles

- Admin: can manage users, manage hearings, approve/cancel hearings, and use conflict override.
- Judge: can view scheduling data and schedule/propose hearings.
- Assistant: can schedule hearings and manage participant/courtroom availability.
- Defender: can only manage their own busy time and view hearings where they are assigned as a defender.

## Run the backend

From the backend folder:

```powershell
cd C:\Users\gorko\source\repos\SchedLex_Test\SchedLex_Test
dotnet run
```

Backend URLs:

- Swagger: [http://localhost:5094/swagger](http://localhost:5094/swagger)
- API base: [http://localhost:5094/api](http://localhost:5094/api)

Notes:

- SQLite database file: `SchedLex_Test/schedlex.db`
- The app uses `Database.EnsureCreated()` and seeds demo data automatically on first run.

## Run the frontend

Node.js is required. This machine currently does not have `node`/`npm` installed, so the frontend build could not be executed here.

After installing Node.js 20+:

```powershell
cd C:\Users\gorko\source\repos\SchedLex_Test\schedlex-client
npm install
npm run dev
```

Frontend URL:

- App: [http://localhost:5173](http://localhost:5173)

## Implemented backend endpoints

- `POST /api/auth/login`
- `POST /api/auth/register`
- `GET/POST/PUT/DELETE /api/users`
- `GET /api/account/me`
- `PUT /api/account/update-login`
- `PUT /api/account/change-password`
- `GET/POST/PUT /api/admin/users`
- `POST /api/admin/users/{id}/reset-password`
- `GET /api/defender/hearings`
- `GET /api/defender/availability`
- `POST /api/defender/availability`
- `PUT /api/defender/availability/{id}`
- `DELETE /api/defender/availability/{id}`
- `GET/POST/PUT/DELETE /api/participants`
- `GET/POST/PUT/DELETE /api/courtcases`
- `PUT /api/cases/{id}/participants`
- `POST /api/cases/{id}/defenders`
- `DELETE /api/cases/{id}/defenders/{defenderId}`
- `GET/POST/PUT/DELETE /api/courtrooms`
- `GET/POST/PUT/DELETE /api/availabilityblocks`
- `GET/POST/DELETE /api/courtroom-availability`
- `GET/POST/PUT/DELETE /api/hearings`
- `POST /api/scheduling/find-slots`
- `POST /api/scheduling/schedule-hearing`
- `GET /api/admin/hearings`
- `POST /api/admin/hearings/{id}/approve`
- `POST /api/admin/hearings/{id}/cancel`

## Multiple defenders

Cases now support one judge, one prosecutor, and multiple defenders through the `CaseDefenders` join table.

Create or update a case:

```json
{
  "caseNumber": "2026-CR-010",
  "title": "State v. Example",
  "durationMinutes": 90,
  "priority": "High",
  "judgeId": 1,
  "prosecutorId": 3,
  "defenderIds": [5, 6]
}
```

Update only participants:

```http
PUT /api/cases/1/participants
```

```json
{
  "judgeId": 1,
  "prosecutorId": 3,
  "defenderIds": [5, 6]
}
```

Add one defender:

```http
POST /api/cases/1/defenders
```

```json
{
  "defenderId": 6
}
```

Remove one defender:

```http
DELETE /api/cases/1/defenders/6
```

When participants are changed after hearings exist, the system allows the update but marks affected hearings as `Conflict` if the new participants are unavailable or already booked.

## Account management

Admins create accounts from the Admin Panel or API. Passwords are never returned by the API and are stored as hashes.

Create user:

```http
POST /api/admin/users
```

```json
{
  "fullName": "Defender Demo",
  "email": "defender.demo@schedlex.local",
  "password": "Temp123!",
  "role": "Defender",
  "participantId": 5,
  "isActive": true,
  "mustChangePassword": true
}
```

Reset password:

```http
POST /api/admin/users/4/reset-password
```

```json
{
  "temporaryPassword": "Reset123!",
  "mustChangePassword": true
}
```

Logged-in users can change their own login and password:

```http
PUT /api/account/update-login
```

```json
{
  "fullName": "Updated Name",
  "email": "new.login@schedlex.local"
}
```

```http
PUT /api/account/change-password
```

```json
{
  "currentPassword": "Temp123!",
  "newPassword": "NewPassword123!"
}
```

## Notes

- Enums are serialized as readable strings for the frontend and Swagger.
- CORS is enabled for `http://localhost:5173`.
- The UI includes hearing status badges and conflict warnings during scheduling.
