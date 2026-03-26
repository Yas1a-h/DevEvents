# 🚀 DevEvents

DevEvents is a backend application for managing developer events, built with ASP.NET Core and PostgreSQL.

## ✨ Features

* 🔐 User registration & login (JWT authentication)
* 📅 Event management (create, browse, register)
* ⏳ Waitlist system (planned)
* 🧱 Clean Architecture (Domain, Application, Infrastructure, API)

---

## 🛠 Tech Stack

* .NET 10
* ASP.NET Core Web API
* Entity Framework Core
* PostgreSQL
* JWT Authentication
* Swagger (OpenAPI)

---

## 🏗 Project Structure

```
DevEvents/
├── DevEvents.API            # Controllers & endpoints
├── DevEvents.Application    # Business logic (services)
├── DevEvents.Domain         # Entities
├── DevEvents.Infrastructure # Database & EF Core
```

---

## ▶️ Getting Started

### 1. Clone the repository

```
git clone https://github.com/Yas1a-h/DevEvents.git
cd DevEvents
```

---

### 2. Configure database

Make sure PostgreSQL is running and update connection string in:

```
appsettings.json
```

Example:

```
Host=localhost;Database=devevents;Username=devevents;Password=Password123
```

---

### 3. Run migrations

```
dotnet ef database update --project DevEvents.Infrastructure --startup-project DevEvents.API
```

---

### 4. Run the app

```
dotnet run --project DevEvents.API
```

---

### 5. Open Swagger

```
https://localhost:5001/swagger
```

---

## 🔐 API Endpoints

### Auth

* POST `/api/auth/register`
* POST `/api/auth/login`

---

## 📌 Future Improvements

* Password hashing (Security)
* DTO & Validation
* Role-based authorization
* Docker support
* Unit tests

---

## 👨‍💻
