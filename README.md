
# EventFlow API

Needs the .NET 10 SDK and SQL Server LocalDB (comes with Visual Studio).

    cd EventFlow.Api
    dotnet run

The first run creates the database, tables, departments and super admin (see appsettings.json).
Change the JWT key and password before sharing or deploying.

## Flow example
1. POST /api/auth/login as super admin, then send `Authorization: Bearer <token>`
2. POST /api/super/organizations `{"name":"Air University"}`
3. POST /api/super/organizations/1/admins `{"name":"Organizer","email":"org@au.local","password":"Organizer123"}`
4. Log in as organizer, POST /api/admin/events
   `{"title":"TechFest 2027","department":"Computing","focalPerson":"Sam","description":"Tech event","venue":"Auditorium","start":"2027-01-15T09:00","end":"2027-01-15T17:00","deadline":"2027-01-10T23:59","limit":200,"volunteersNeeded":15}`
5. Super admin: POST /api/super/events/1/approve
6. Organizer: POST /api/admin/events/1/publish
7. Student: POST /api/auth/signup, login, POST /api/events/1/register
=======
# Eventflow
full stack project
