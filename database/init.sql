-- Création des tables. Exécuté automatiquement par Docker au tout premier démarrage de PostgreSQL.

CREATE TABLE users (
  id            uuid         PRIMARY KEY,
  email         varchar(254) NOT NULL UNIQUE CHECK (email = lower(email)),
  password_hash text         NOT NULL,
  created_at    timestamptz  NOT NULL
);

CREATE TABLE files (
  id            uuid         PRIMARY KEY,
  user_id       uuid         REFERENCES users(id) ON DELETE RESTRICT, -- vide = dépôt anonyme
  token         varchar(43)  NOT NULL UNIQUE,
  original_name varchar(255) NOT NULL,
  mime_type     varchar(255) NOT NULL,
  size_bytes    bigint       NOT NULL CHECK (size_bytes BETWEEN 0 AND 1073741824),
  storage_key   varchar(255) NOT NULL UNIQUE,
  password_hash text,                                                 -- vide = non protégé
  created_at    timestamptz  NOT NULL,
  expires_at    timestamptz  NOT NULL,
  CHECK (expires_at >= created_at + interval '24 hours'
     AND expires_at <= created_at + interval '168 hours')
);
CREATE INDEX files_user_created_idx ON files (user_id, created_at DESC);
CREATE INDEX files_expires_idx      ON files (expires_at);

CREATE TABLE file_tags (
  file_id uuid        NOT NULL REFERENCES files(id) ON DELETE CASCADE,
  label   varchar(30) NOT NULL CHECK (length(label) >= 1),
  PRIMARY KEY (file_id, label)                                        -- pas de doublon par fichier
);
