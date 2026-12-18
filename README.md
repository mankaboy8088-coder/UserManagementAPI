# User Management API

An ASP.NET Core Minimal API for managing sample user records. The in-memory collection starts empty and resets on restart. Use fictional data for local testing. There is no authentication.

## Run locally

Install the .NET 10 SDK and run this command from the project directory.

```sh
dotnet run --urls http://localhost:5080
```

In a second terminal, run `python3 test.py` against the fresh server. The script uses only the Python standard library. It checks CRUD, missing users, invalid input, duplicate email addresses and updates that keep the same email.

| Method | Path | Success |
| --- | --- | --- |
| GET | /api/users | 200 with all users |
| GET | /api/users/{id} | 200 with one user |
| POST | /api/users | 201 with a Location header |
| PUT | /api/users/{id} | 200 with the updated record |
| DELETE | /api/users/{id} | 204 without a body |

POST and PUT accept JSON such as `{"name":"Amina Ali","email":"amina@example.com"}`. Names must be 2–80 characters after trimming. Email addresses undergo basic format and length checks. Invalid input returns 400, missing records return 404 for valid requests, and duplicate email addresses return 409.

Request logging middleware records method, path, status and elapsed time. Exception handling middleware returns a generic problem response for unexpected failures.

## Debugging exercise

Try changing only the name of an existing user. The email uniqueness check must exclude the record being edited. Compare this with a second POST using the same email in uppercase, which must return 409.
