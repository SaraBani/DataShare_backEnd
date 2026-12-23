# DataShare - Maintenance

Ce document explique comment garder DataShare à jour et en bon état : quelles dépendances surveiller, à quelle fréquence les mettre à jour, comment le faire sans rien casser, et quels risques surveiller.

## Les dépendances

### Back-end (NuGet)

| Paquet | Version | Rôle |
|---|---|---|
| .NET | 10 (LTS) | Le framework de l'API |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 10.0.* | Contrôle des tokens JWT |
| `Microsoft.Bcl.Cryptography` | 10.0.* | Imposé pour corriger une faille (voir plus bas) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | 10.0.* | Accès à PostgreSQL |
| `AWSSDK.S3` | 4.0.* | Accès à Garage |
| `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore` | 10.0.16, 3.5.2 | Documentation de l'API |
| xUnit, Testcontainers, coverlet, `Mvc.Testing` | voir les `.csproj` de `tests/` | Tests |

`10.0.*` veut dire : « la dernière version 10.0 ». Les corrections (10.0.15, 10.0.16…) arrivent donc toutes seules à la restauration, mais jamais une nouvelle version majeure.

### Front-end (npm)

| Paquet | Version | Rôle |
|---|---|---|
| Node.js | 22 (LTS) | Faire tourner les outils |
| `react`, `react-dom` | 19 | L'interface |
| `react-router` | 7 | Les pages |
| `vite`, `typescript` | 7, 5.8 | Compilation |
| `vitest`, Testing Library, `jsdom`, `cypress` | voir `package.json` | Tests |
| `eslint` | 9 | Analyse du code |

Le fichier `package-lock.json` fixe la version exacte de chaque paquet : tout le monde installe la même chose avec `npm ci`.

### Services (Docker)

| Image | Version | Rôle |
|---|---|---|
| `postgres` | 17 | Base de données |
| `dxflrs/garage` | v2.6.0 | Stockage des fichiers |
| `grafana/k6` | dernière | Test de charge |

### Fin de support à surveiller

Une version qui n'est plus supportée ne reçoit plus de correctifs de sécurité.

| Outil | Version utilisée | Fin de support | À faire |
|---|---|---|---|
| Node.js | 22 | Avril 2027 | Passer à Node 24 au premier trimestre 2027 |
| .NET | 10 (LTS) | Novembre 2028 | Passer à .NET 12 (prochaine LTS) quand elle sortira, fin 2027 |
| PostgreSQL | 17 | Novembre 2029 | Rien pour l'instant |

.NET 11 est déjà sorti, mais c'est une version à support court (STS). Rester sur .NET 10, version à support long (LTS), demande moins de mises à jour majeures.

## Les trois sortes de mises à jour

Les versions suivent la règle **majeure.mineure.correctif** (par exemple 10.0.16).

| Sorte | Exemple | Ce qui change | Risque |
|---|---|---|---|
| Correctif | 10.0.2 → 10.0.16 | Corrections de bugs et de failles | Faible |
| Mineure | 7.3 → 7.4 | Nouvelles fonctions, sans rien casser | Faible à moyen |
| Majeure | 7 → 8 | Des changements qui peuvent casser le code | Élevé : lire les notes de version avant |

## Fréquence

| Quand | Quoi | Commandes |
|---|---|---|
| **Chaque semaine**, et dès qu'une alerte de sécurité est publiée | Chercher les failles | `dotnet list package --vulnerable --include-transitive` et `npm audit` |
| **Chaque mois** | Installer les correctifs et les versions mineures | `dotnet restore --force`, `npm update` |
| **Chaque trimestre** | Faire le point sur les versions majeures et les fins de support. Prévoir une branche pour chacune | `dotnet list package --outdated`, `npm outdated` |
| **Chaque année** | Changer les secrets (`JWT_SECRET`, clés de Garage) | Voir « Autres tâches » |

Une faille **élevée** ou **critique** se corrige tout de suite, sans attendre le mois suivant.

## Procédure de mise à jour

Une mise à jour = une branche, des tests, puis une fusion. Si quelque chose casse, on abandonne la branche : `main` reste intact.

### Back-end

```powershell
cd datashare-backend
git switch -c chore/update-nuget

# 1. Voir ce qui peut être mis à jour
dotnet list package --outdated
dotnet list package --vulnerable --include-transitive

# 2. Récupérer les derniers correctifs (versions en 10.0.*)
dotnet restore --force

# 3. Pour une version précise ou une majeure : modifier la version dans le .csproj, puis
dotnet restore

# 4. Vérifier : compilation sans avertissement, puis tous les tests (Docker ouvert)
dotnet build
dotnet test
```

### Front-end

```powershell
cd datashare-frontend
git switch -c chore/update-npm

# 1. Voir ce qui peut être mis à jour
npm outdated
npm audit

# 2. Correctifs et versions mineures
npm update

# 3. Une version majeure, un paquet à la fois
npm install -D jsdom@31

# 4. Vérifier
npm run lint
npm test
npm run build
npm run e2e   # l'API et npm run dev doivent être lancés
```

### Avant de fusionner

- [ ] La compilation ne donne aucun avertissement.
- [ ] Tous les tests passent : `dotnet test`, `npm test`, `npm run e2e`.
- [ ] Pour une mise à jour de React, Vite ou du back : refaire le test de charge et Lighthouse, et comparer avec PERF.md.
- [ ] L'application marche à la main : inscription, envoi, lien, téléchargement.
- [ ] Le message du commit dit ce qui a changé et pourquoi.

## Exemple réel : les deux failles corrigées le 23 décembre 2026

### Back-end : `Microsoft.Bcl.Cryptography`

1. **Le signal.** La compilation affichait l'avertissement `NU1903` : faille de gravité élevée dans `Microsoft.Bcl.Cryptography` 10.0.2.
2. **L'origine.** Ce paquet n'est pas dans nos `.csproj`. `dotnet nuget why` montre qui l'amène : `JwtBearer` → `Microsoft.IdentityModel.Tokens` 8.19.2 → `Microsoft.Bcl.Cryptography` 10.0.2.
3. **La piste écartée.** Mettre à jour `Microsoft.IdentityModel.Tokens` ne suffit pas : même sa dernière version (8.25.0) demande encore la 10.0.2.
4. **La correction.** Une référence directe à `Microsoft.Bcl.Cryptography` en `10.0.*`, dans `DataShare.Infrastructure.csproj`. NuGet garde la version la plus haute demandée : la 10.0.16, corrigée. Un commentaire explique pourquoi la ligne est là, et quand la retirer.
5. **Le piège.** Après la correction, la compilation affichait encore l'avertissement. Il venait d'un vieux cache (`obj/**/*.assets.cache`). Supprimer ces fichiers, ou le dossier `obj`, l'a fait disparaître.
6. **La vérification.** `dotnet list package --vulnerable` ne trouve plus rien, la compilation n'a plus d'avertissement, et les 116 tests passent.

### Front-end : `jsdom`

1. **Le signal.** `npm audit` signalait 2 failles élevées dans `parse5`, amené par `jsdom` 26.
2. **Le risque.** `jsdom` sert seulement aux tests. Le code livré n'était pas touché : `npm audit --omit=dev` ne trouvait rien.
3. **La correction.** Une version majeure : `npm install -D jsdom@31`.
4. **La vérification.** Les 76 tests et le lint passent. `npm audit` ne trouve plus rien. Le fichier JavaScript livré est identique, octet pour octet : la mise à jour ne change rien pour l'utilisateur.

## Risques à surveiller

| Risque | Pourquoi c'est un problème | Ce qu'on fait |
|---|---|---|
| Une version majeure casse le code | Nouvelles règles, fonctions retirées | Une branche par mise à jour, notes de version lues avant, tous les tests |
| Une faille dans une dépendance indirecte | On ne la voit pas dans nos fichiers | `--include-transitive` et `npm audit` vérifient aussi les dépendances indirectes |
| Une dépendance n'est plus maintenue | Plus de correctifs de sécurité | Regarder la date de la dernière version lors du point trimestriel |
| Deux installations différentes | Les versions `10.0.*` du back peuvent changer d'une restauration à l'autre | Les tests passent avant chaque fusion. Amélioration possible : un fichier de verrouillage NuGet (`RestorePackagesWithLockFile`) |
| Une alerte ignorée | Dans `Directory.Build.props`, les avertissements `NU1900` à `NU1904` ne bloquent pas la compilation, pour qu'une nouvelle alerte n'empêche pas de travailler | Les lire à chaque compilation, et les corriger vite |
| Un changement de la base | `database/init.sql` ne s'exécute qu'au premier démarrage : il ne modifie pas une base existante | Écrire un script `ALTER TABLE` daté pour chaque changement. Amélioration possible : les migrations d'Entity Framework |
| Une nouvelle version de PostgreSQL ou de Garage | Le format des données sur le disque peut changer | Sauvegarde avant, puis la procédure officielle de mise à jour |

## Autres tâches de maintenance

| Tâche | Fréquence | Comment |
|---|---|---|
| Sauvegarder la base | Chaque jour, une fois en ligne | `docker compose exec postgres pg_dump -U datashare datashare > sauvegarde.sql` |
| Sauvegarder les fichiers de Garage | Chaque jour, une fois en ligne | Copie du volume `garage-data` |
| Vérifier la suppression quotidienne | Chaque semaine | Chercher « Purge terminée » dans les logs de l'API |
| Surveiller les temps de réponse | En continu | Les lignes `DataShare.Metrics` et les seuils de PERF.md |
| Changer les secrets | Chaque année, et tout de suite en cas de fuite | Nouveau `JWT_SECRET` (tout le monde doit se reconnecter), nouvelles clés de Garage |

## Outils pour automatiser

- **Dependabot** (GitHub) : il ouvre tout seul une pull request quand une dépendance a une mise à jour ou une faille. Il suffit d'ajouter un fichier `.github/dependabot.yml` dans chaque dépôt.
- **GitHub Actions** : lancer `dotnet test`, `npm test` et `npm audit` à chaque pull request. Une mise à jour proposée par Dependabot serait alors testée automatiquement.
