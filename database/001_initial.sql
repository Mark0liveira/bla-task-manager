BEGIN;

CREATE TABLE IF NOT EXISTS accounts (
    id uuid PRIMARY KEY,
    email varchar(254) NOT NULL UNIQUE CHECK (email = lower(email)),
    password_hash text NOT NULL
);

CREATE TABLE IF NOT EXISTS tasks (
    id uuid PRIMARY KEY,
    owner_id uuid NOT NULL REFERENCES accounts (id),
    title varchar(120) NOT NULL CHECK (length(title) > 0),
    description varchar(2000) NOT NULL CHECK (length(description) > 0),
    status text NOT NULL CHECK (status IN ('Pending', 'InProgress', 'Completed')),
    due_date date NOT NULL
);

CREATE INDEX IF NOT EXISTS tasks_owner_due_date_idx ON tasks (owner_id, due_date, id);

COMMIT;
