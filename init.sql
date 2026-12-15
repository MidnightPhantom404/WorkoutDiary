CREATE TABLE IF NOT EXISTS exercises (
    id   SERIAL PRIMARY KEY,
    name VARCHAR(200) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS sets (
    id          SERIAL PRIMARY KEY,
    exercise_id INTEGER NOT NULL REFERENCES exercises(id) ON DELETE CASCADE,
    date        DATE NOT NULL,
    repetitions INTEGER NOT NULL CHECK (repetitions > 0),
    weight      NUMERIC(10,2) NOT NULL CHECK (weight >= 0)
);
