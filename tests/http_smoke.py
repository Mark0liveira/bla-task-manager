"""Exercise the running API against a migrated PostgreSQL database."""

import http.cookiejar
import json
import os
import urllib.error
import urllib.request
import uuid

BASE = os.environ.get("TASK_MANAGER_URL", "http://localhost:5188")
PASSWORD = "Local smoke test 2026"


class Session:
    def __init__(self):
        self.cookies = http.cookiejar.CookieJar()
        self.client = urllib.request.build_opener(
            urllib.request.HTTPCookieProcessor(self.cookies)
        )

    def request(self, method, path, expected, body=None, csrf=True):
        headers = {}
        if body is not None:
            headers["Content-Type"] = "application/json"
        if csrf:
            for cookie in self.cookies:
                if cookie.name == "XSRF-TOKEN":
                    headers["X-XSRF-TOKEN"] = cookie.value
        data = json.dumps(body).encode() if body is not None else None
        request = urllib.request.Request(BASE + path, data, headers, method=method)
        try:
            response = self.client.open(request, timeout=10)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            content = response.read()
            assert response.code == expected, (method, path, response.code, expected, content)
            return json.loads(content) if content else None, response.headers

    def token(self):
        self.request("GET", "/api/auth/csrf", 204)

    def register_and_login(self):
        self.token()
        email = f"{uuid.uuid4().hex}@example.test"
        credentials = {"email": email, "password": PASSWORD}
        self.request("POST", "/api/auth/register", 400, credentials, csrf=False)
        self.request("POST", "/api/auth/register", 201, credentials)
        self.request("POST", "/api/auth/register", 409, {**credentials, "email": email.upper()})
        bad, _ = self.request("POST", "/api/auth/login", 401, {**credentials, "password": "Wrong password"})
        unknown, _ = self.request("POST", "/api/auth/login", 401, {**credentials, "email": "unknown@example.test"})
        assert bad["title"] == unknown["title"]
        self.request("POST", "/api/auth/login", 400, credentials, csrf=False)
        self.request("GET", "/api/auth/me", 401)
        self.request("POST", "/api/auth/login", 204, credentials)
        self.token()
        user, _ = self.request("GET", "/api/auth/me", 200)
        assert user["email"] == email
        return user


def main():
    anonymous = Session()
    anonymous.request("GET", "/api/tasks", 401)
    anonymous.request("POST", "/api/tasks", 401, {})
    alice = Session()
    bob = Session()
    alice.register_and_login()
    bob_user = bob.register_and_login()
    empty, _ = alice.request("GET", "/api/tasks", 200)
    assert empty == []

    task = {"title": "  Verify data isolation  ", "description": "Review the API", "due_date": "2020-01-02"}
    alice.request("POST", "/api/tasks", 400, task, csrf=False)
    invalid, _ = alice.request("POST", "/api/tasks", 400, {"title": " ", "description": "", "due_date": "02/01/2020"})
    assert {"title", "description", "due_date"} <= set(invalid["errors"])
    created, headers = alice.request("POST", "/api/tasks", 201, {**task, "ownerId": bob_user["id"]})
    assert created["title"] == task["title"].strip()
    assert created["status"] == "Pending"
    assert created["due_date"] == task["due_date"]
    path = "/api/tasks/" + created["id"]
    assert headers["Location"].endswith(path)
    empty, _ = bob.request("GET", "/api/tasks", 200)
    assert empty == []
    bob.request("GET", path, 404)
    bob.request("PUT", path, 404, {**task, "status": "Completed"})
    bob.request("DELETE", path, 404)
    persisted, _ = alice.request("GET", path, 200)
    assert persisted == created
    alice.request("PUT", path, 400, {**task, "status": "2"})
    alice.request("PUT", path, 204, {**task, "title": "Done", "status": "Completed"})
    updated, _ = alice.request("GET", path, 200)
    assert updated["title"] == "Done" and updated["status"] == "Completed"
    alice.request("PUT", path, 204, {**task, "status": "Pending"})
    alice.request("DELETE", path, 204)
    alice.request("GET", path, 404)
    alice.request("DELETE", path, 404)
    alice.request("POST", "/api/auth/logout", 400, csrf=False)
    alice.request("GET", "/api/auth/me", 200)
    alice.request("POST", "/api/auth/logout", 204)
    alice.request("GET", "/api/tasks", 401)
    print("HTTP checks passed: authentication, CSRF, validation, task CRUD and owner isolation.")


if __name__ == "__main__":
    main()
