# DataShare - Back-end

API de DataShare : elle gère les comptes, reçoit les fichiers, crée les liens de partage et sert les téléchargements. Un lien est valable de 1 à 7 jours. Chaque jour, l'API supprime les fichiers expirés.

Le front-end React est dans un autre dépôt : [DataShare_frontEnd](https://github.com/SaraBani/DataShare_frontEnd).

## Technologies

| Besoin | Outil |
|---|---|
| API | ASP.NET Core (.NET 10), C# |
| Base de données | PostgreSQL 17, avec Entity Framework Core |
| Stockage des fichiers | Garage (compatible S3) |
| Connexion | JWT, valable 1 heure |
| Tests | xUnit, WebApplicationFactory, Testcontainers |

## Prérequis

- [SDK .NET 10](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), ouvert
- Node.js 22.12 ou plus récent, seulement pour le front

## Installation

À faire une seule fois, dans PowerShell, à la racine du dépôt :

```powershell
dotnet run setup.cs
```

Ce script crée le fichier `.env` à partir du modèle `.env.example`, avec des mots de passe et des clés tirés au hasard. Le fichier `.env` ne doit jamais aller sur GitHub : il est dans `.gitignore`.

## Lancer l'application

```powershell
# 1. Démarrer PostgreSQL et Garage
docker compose up -d

# 2. Démarrer l'API
dotnet run --project src/DataShare.Api
```

L'API répond sur http://localhost:5000. En développement, la documentation interactive est sur http://localhost:5000/scalar.

Puis, dans une deuxième fenêtre, lancez le front :

```powershell
# Dans le dossier du dépôt front
npm install
npm run dev
```

L'application est sur http://localhost:5173.

Pour arrêter : `Ctrl+C` dans chaque fenêtre, puis `docker compose down`.

## Scripts d'installation et de base de données

| Fichier | Rôle |
|---|---|
| `setup.cs` | Crée le fichier `.env` avec des secrets au hasard |
| `.env.example` | Modèle des variables d'environnement, sans secret |
| `docker-compose.yml` | Lance PostgreSQL (port 5432) et Garage (port 3900) |
| `database/init.sql` | Crée les tables `users`, `files` et `file_tags` |
| `garage.toml` | Configuration de Garage |

PostgreSQL exécute `database/init.sql` tout seul, au premier démarrage seulement. Pour repartir d'une base vide (cela efface tous les comptes et les fichiers) :

```powershell
docker compose down -v
docker compose up -d
```

## Variables d'environnement

| Variable | Rôle |
|---|---|
| `APP_URL` | Adresse du front, pour fabriquer les liens de partage |
| `POSTGRES_HOST`, `_PORT`, `_DB`, `_USER`, `_PASSWORD` | Connexion à PostgreSQL |
| `S3_ENDPOINT`, `_REGION`, `_BUCKET`, `_ACCESS_KEY`, `_SECRET_KEY` | Connexion à Garage |
| `GARAGE_RPC_SECRET` | Secret interne de Garage |
| `JWT_SECRET` | Clé qui signe les tokens JWT |

## Routes

Toutes les routes commencent par `/api/v1`. Le contrat complet est dans `docs/openapi.yaml`.

| Méthode | Route | Rôle | US | Connexion |
|---|---|---|---|---|
| POST | `/auth/register` | Créer un compte | US03 | Non |
| POST | `/auth/login` | Se connecter | US04 | Non |
| POST | `/files` | Envoyer un fichier | US01 | Oui |
| GET | `/files` | Voir mes fichiers | US05 | Oui |
| DELETE | `/files/{fileId}` | Supprimer un fichier | US06 | Oui |
| GET | `/links/{token}` | Voir les infos d'un lien | US02 | Non |
| POST | `/links/{token}/access` | Donner le mot de passe du fichier | US09 | Non |
| GET | `/links/{token}/content` | Télécharger | US02 | Non |

Pour essayer les routes à la main, ouvrez `DataShare.http` dans VS Code (extension REST Client), Visual Studio ou Rider.

## Tests

Docker doit être ouvert : les tests lancent leur propre base PostgreSQL, puis la suppriment.

```powershell
dotnet test
```

## Organisation du code

| Dossier | Contenu |
|---|---|
| `src/DataShare.Domain` | Les entités et les règles métier |
| `src/DataShare.Application` | Les actions : commandes et requêtes (CQRS) |
| `src/DataShare.Infrastructure` | PostgreSQL, Garage, JWT, suppression quotidienne |
| `src/DataShare.Api` | Les routes, les erreurs, la limite d'essais |
| `tests` | Un projet de tests par couche |
| `database` | Le script de création des tables |
| `docs` | Documentation technique, schémas, contrat OpenAPI |
