# DataShare - Tests

Ce document explique comment DataShare est testé : ce qui est testé, avec quels outils, comment lancer les tests et ce qui ne l'est pas encore.

## En résumé

| Partie | Outil | Nombre de tests |
|---|---|---|
| Back-end | xUnit | 116 |
| Front-end, pages et composants | Vitest, Testing Library | 76 |
| Front-end, dans le navigateur | Cypress, axe-core | 7 |
| **Total** | | **199** |

Tous les tests passent.

## Stratégie

Les tests suivent les couches du code. Plus une couche est proche des règles métier, plus elle a de petits tests rapides. Plus elle est proche de l'utilisateur, plus les tests sont larges : ils traversent plusieurs couches à la fois.

```
            Cypress : le vrai navigateur, le vrai back        7
          Api.Tests : les routes HTTP, une vraie base        45
   Infrastructure.Tests : PostgreSQL, Garage, JWT            26
      Application.Tests : les actions, avec de faux services 16
        Domain.Tests : les règles, sans rien autour          29
```

Les tests ont des noms en français qui disent la règle vérifiée, par exemple `Chacun_ne_voit_et_ne_supprime_que_ses_fichiers`. Un test qui échoue dit donc directement quelle règle est cassée.

## Back-end

### Lancer les tests

Docker Desktop doit être ouvert. Dans PowerShell, à la racine du dépôt :

```powershell
dotnet test
```

Les tests n'utilisent ni le fichier `.env` ni la base de développement. Ils lancent eux-mêmes des conteneurs jetables avec Testcontainers, puis les suppriment.

### Ce que teste chaque projet

| Projet | Tests | Ce qui est vérifié |
|---|---|---|
| `DataShare.Domain.Tests` | 29 | Durée de 1 à 7 jours et date de fin, extensions interdites, taille maximale de 1 Go, tags (doublons, longueur, nettoyage), email mis en minuscules, nom du fichier dans Garage différent du nom d'origine |
| `DataShare.Application.Tests` | 16 | Inscription et connexion, mot de passe haché, même erreur pour un email inconnu et un mauvais mot de passe, envoi, mot de passe du fichier, ticket, liste, suppression, purge des fichiers expirés. Si la base échoue après l'envoi, le contenu est effacé de Garage |
| `DataShare.Infrastructure.Tests` | 26 | Requêtes sur un vrai PostgreSQL (filtres par statut et par tag, recherche par lien), stockage dans un vrai Garage, JWT (signature, expiration, taille de la clé), tickets de téléchargement, hachage des mots de passe |
| `DataShare.Api.Tests` | 45 | Chaque route, de la demande HTTP à la réponse : codes, champs renvoyés, format des erreurs, en-têtes du téléchargement, journalisation des métriques |

Dans `DataShare.Application.Tests`, la base et Garage sont remplacés par de faux services écrits à la main (`Fakes.cs`). Ces tests sont donc très rapides.

### Les tests de l'API

Ils démarrent la vraie API en mémoire avec `WebApplicationFactory`. La base est un vrai PostgreSQL dans un conteneur, créé avec `database/init.sql`. Seul Garage est remplacé par un stockage en mémoire, déjà testé à part dans `Infrastructure.Tests`.

| Fichier | Ce qui est vérifié |
|---|---|
| `StartupTests.cs` | L'API démarre, une route privée sans token donne 401 |
| `AuthTests.cs` | Inscription (201, 400, 409), connexion (token valable 3600 s), erreur identique pour un email inconnu et un mauvais mot de passe, token falsifié refusé |
| `FilesTests.cs` | Envoi (201, 7 jours par défaut, tags, mot de passe haché), fichier interdit (415), trop gros (413), champs invalides (400), liste triée et filtrée, isolation entre utilisateurs, suppression (204, puis le lien donne 404) |
| `LinksTests.cs` | Infos d'un lien sans compte, lien expiré (410), téléchargement en pièce jointe, mot de passe du fichier (bon, mauvais, vide), ticket absent ou faux (403), ticket d'un autre fichier refusé |
| `MetricsTests.cs` | Chaque requête laisse une ligne de log avec la route, le code, la durée et les tailles, sans jamais écrire le lien de partage |

Chaque client de test a sa propre adresse IP. Ainsi, la limite de 10 essais par minute ne bloque pas les tests entre eux.

### Couverture du code

Mesurée avec coverlet, puis regroupée avec ReportGenerator. Le code créé automatiquement par .NET n'est pas compté.

| Couche | Lignes couvertes |
|---|---|
| Application | 100 % |
| Api | 98,5 % |
| Domain | 97,9 % |
| Infrastructure | 88,3 % |
| **Total** | **94,9 % des lignes, 87 % des branches** |

Pour refaire la mesure :

```powershell
# 1. Lancer les tests en mesurant la couverture
dotnet test --collect:"XPlat Code Coverage" --results-directory TestResults

# 2. Installer ReportGenerator (une seule fois), puis fabriquer le rapport
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage-report -reporttypes:Html -classfilters:"-Microsoft.AspNetCore.OpenApi.Generated*;-System.Runtime.CompilerServices*"

# 3. Ouvrir le rapport
start coverage-report/index.html
```

Le dossier `TestResults` n'est pas mis sur Git. Ne commitez pas non plus `coverage-report` : il se refait à chaque mesure.

## Front-end

Les tests sont dans le dépôt [DataShare_frontEnd](https://github.com/SaraBani/DataShare_frontEnd).

### Tests des pages et des composants

```powershell
npm test
```

Ils tournent sans l'API : les appels réseau sont simulés. Ils vérifient :

- les règles copiées du back pour répondre vite : extensions interdites, taille, validation des formulaires ;
- les appels à l'API et la lecture des erreurs ;
- chaque page : inscription, connexion, envoi d'un fichier, téléchargement avec ou sans mot de passe, liste et suppression dans « Mon espace » ;
- la session : si le back refuse le token, « Mon espace » redemande la connexion.

Les tests utilisent Testing Library : ils cherchent les éléments comme un utilisateur, par leur texte ou leur rôle, et pas par leur code HTML.

### Tests dans le navigateur

L'API et `npm run dev` doivent être lancés avant.

```powershell
npm run e2e
```

| Fichier | Ce qui est vérifié |
|---|---|
| `parcours.cy.ts` | Le parcours complet avec le vrai back : créer un compte, envoyer un fichier, le télécharger par son lien, puis le supprimer |
| `accessibilite.cy.ts` | 6 pages ou états contrôlés avec axe-core : accueil, inscription avec erreurs, connexion, formulaire d'envoi, téléchargement protégé, mon espace |

Les contrôles d'accessibilité ont trouvé des textes trop peu contrastés. Ils ont été corrigés.

Le parcours complet crée un compte `e2e-...@example.com` dans la base de l'API. Il supprime son fichier, mais le compte reste.

## Tests faits à la main

- Chaque route avec `DataShare.http`, et avec la documentation interactive http://localhost:5000/scalar.
- La limite de 10 essais par minute : la 11e connexion donne 429.
- Le parcours complet dans le navigateur, avec un vrai fichier dans Garage.

## Ce qui n'est pas testé automatiquement

| Point | Pourquoi | Ce qu'on pourrait faire |
|---|---|---|
| La limite de 10 essais par minute | Le test devrait attendre une minute ou dépendre de l'horloge | Rendre la fenêtre de temps réglable pour les tests |
| La fin du ticket après 5 minutes | Le ticket utilise la vraie horloge | Donner une horloge (`TimeProvider`) aux tickets, pour l'avancer dans les tests |
| La tâche de suppression quotidienne (`DailyPurge`) | C'est une tâche de fond qui tourne une fois par jour | L'action de purge elle-même est testée. Seul le minuteur ne l'est pas |
| Un envoi réel de 1 Go | Trop long pour des tests lancés souvent | La limite est testée avec une taille annoncée de 2 Go |

## Quand lancer les tests

- Avant chaque commit : `dotnet test` dans le back, `npm test` dans le front.
- Avant de fusionner dans `main`, et après une mise à jour des dépendances : tous les tests, y compris `npm run e2e`.
