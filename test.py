"""Run against a fresh local instance with Python 3."""
import json
from urllib.request import Request, urlopen
from urllib.error import HTTPError

base = "http://localhost:5080/api/users"

def check(method, path, expected, body=None):
    data = json.dumps(body).encode() if body is not None else None
    req = Request(base + path, data, {"Content-Type": "application/json"}, method=method)
    try:
        response = urlopen(req, timeout=5)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        assert response.code == expected, (method, path, response.code, raw)
        print(method, path, expected)
        return json.loads(raw) if raw else None

person = {"name": "Amina", "email": "amina@example.com"}
check("POST", "", 400, {"name": " ", "email": "bad"})
user = check("POST", "", 201, person)
path = "/" + str(user["id"])
assert user in check("GET", "", 200)
assert check("GET", path, 200) == user
check("POST", "", 409, dict(person, email="AMINA@example.com"))
check("PUT", path, 400, dict(person, email="invalid"))
assert check("GET", path, 200) == user
updated = check("PUT", path, 200, dict(person, name="Amina Ali"))
assert updated["name"] == "Amina Ali"
assert check("GET", path, 200) == updated
check("DELETE", path, 204)
check("GET", path, 404)
check("PUT", path, 404, person)
check("DELETE", path, 404)
