# DataShare - Sécurité

Ce document décrit comment DataShare protège les comptes, les fichiers et les liens, ce qui reste à faire avant une mise en ligne, et comment surveiller les failles des dépendances.

## Principes

- **L'API décide de tout.** Le front vérifie les formulaires pour répondre vite, mais l'API refait chaque contrôle.
- **Ne rien révéler.** Les erreurs disent ce qui ne va pas, sans donner d'indice à un attaquant.
- **Aucun secret dans le code.** Les mots de passe et les clés sont dans `.env`, qui n'est pas sur Git.

## Comptes et connexion

| Protection | Comment |
|---|---|
| Mot de passe du compte | 8 à 128 caractères |
| Stockage du mot de passe | Haché avec le `PasswordHasher` de Microsoft (PBKDF2, avec un sel aléatoire). Jamais gardé en clair |
| Email | Mis en minuscules et unique : `Lea@x.fr` et `lea@x.fr` sont le même compte |
| Erreur de connexion | Même code (401) et même message pour un email inconnu et un mauvais mot de passe : on ne peut pas savoir si un email a un compte |
| Temps de réponse | Si l'email est inconnu, l'API calcule quand même un hachage. La réponse prend le même temps, ce qui ne trahit pas non plus l'email |
| Réponse à l'inscription | Seulement `id`, `email` et `createdAt`, jamais le hachage |

## Token JWT

| Point | Valeur |
|---|---|
| Durée | 1 heure |
| Signature | HMAC-SHA256, avec la clé `JWT_SECRET` |
| Clé | Au moins 32 caractères, sinon l'API refuse de démarrer. `setup.cs` en tire une au hasard |
| Contrôles à chaque demande | Signature, émetteur, destinataire, date de fin (30 secondes de marge), algorithme |
| Contenu | Seulement l'identifiant de l'utilisateur (`sub`) : ni email, ni mot de passe |

Un token faux, modifié ou expiré donne 401.

## Droits d'accès

- Il n'y a pas d'administrateur. Chacun ne voit et ne supprime que ses fichiers.
- Si quelqu'un demande le fichier d'un autre, l'API répond 404 « Fichier introuvable », comme pour un fichier qui n'existe pas. Elle ne confirme donc pas qu'il existe.
- Les routes `/files` demandent un token. Les routes `/links` sont publiques : c'est le lien lui-même qui donne l'accès.

## Liens de partage

- Le lien contient 32 octets tirés au hasard par `RandomNumberGenerator`, soit 43 caractères. Il est impossible à deviner ou à parcourir.
- Un lien marche de 1 à 7 jours. Ensuite, l'API répond 410, et la tâche quotidienne supprime le fichier.
- Supprimer un fichier rend son lien inutilisable tout de suite (404).

## Fichiers protégés par mot de passe

1. Le mot de passe du fichier (6 à 128 caractères) est haché comme celui d'un compte.
2. Le destinataire l'envoie dans le corps d'une demande `POST /links/{token}/access`, jamais dans l'adresse. Il n'apparaît donc pas dans l'historique du navigateur ni dans les logs des serveurs.
3. S'il est bon, l'API donne un **ticket valable 5 minutes**, signé par ASP.NET Core Data Protection.
4. Le ticket ne marche que pour ce lien. Un ticket faux, absent ou fait pour un autre fichier donne 403.

## Envoi de fichiers

| Contrôle | Règle |
|---|---|
| Taille | 1 Go maximum. Une demande annoncée plus grande est refusée avant d'être lue (413) |
| Extensions interdites | `.exe`, `.bat`, `.cmd`, `.com`, `.msi`, `.scr`, `.ps1`, `.vbs`, `.sh`, sans tenir compte des majuscules (415) |
| Ruses sur le nom | Le chemin, les caractères invisibles et les points ou espaces finaux sont retirés : `virus.exe. ` est vu comme `virus.exe` et refusé |
| Nom dans Garage | Un identifiant créé par l'API, jamais le nom d'origine. Un nom de fichier ne peut donc pas viser un autre emplacement |
| Échec en cours d'envoi | Si la base refuse l'enregistrement, le contenu déjà envoyé à Garage est effacé |

## Téléchargement

- Le fichier est envoyé en `application/octet-stream`, en pièce jointe (`Content-Disposition: attachment`). Le navigateur l'enregistre, il ne l'ouvre jamais dans la page. Un fichier HTML piégé ne peut donc pas s'exécuter sur le site.
- `X-Content-Type-Options: nosniff` empêche le navigateur de deviner un autre type.
- `Cache-Control: no-store` empêche de garder une copie dans un cache.

## Limite d'essais

L'inscription, la connexion et le mot de passe d'un fichier sont limités à **10 essais par minute, pour une même adresse IP et une même route**. Au-delà, l'API répond 429. Cela freine ceux qui essaient des mots de passe en boucle.

## Erreurs

Toutes les erreurs ont la même forme : `statusCode`, `code`, `message`, et `details` pour les champs invalides. Une erreur imprévue donne 500 avec un message général. Le détail technique va dans les logs, jamais dans la réponse.

## Secrets et infrastructure

- Tous les secrets sont dans `.env` : mots de passe de PostgreSQL et de Garage, clés S3, `JWT_SECRET`. Le fichier est dans `.gitignore`. `.env.example` ne contient que les noms.
- `setup.cs` tire chaque secret au hasard : chaque installation a les siens.
- PostgreSQL et Garage n'écoutent que sur `127.0.0.1` : ils ne sont pas joignables depuis un autre ordinateur.
- Seule l'API a les clés de Garage. Le front ne parle jamais directement au stockage.
- Entity Framework Core envoie des requêtes paramétrées : pas d'injection SQL.
- La documentation interactive (`/scalar`) n'existe qu'en développement.

## Front-end

- Le token est gardé dans le `localStorage`, et oublié après une heure. Un script injecté dans la page pourrait le lire. React échappe tous les textes affichés, ce qui limite ce risque.
- Le front n'affiche jamais de HTML venant de l'API.
- Si l'API refuse le token, le front oublie la session et redemande la connexion.

## Correspondance avec l'OWASP Top 10

| Risque OWASP | Réponse dans DataShare |
|---|---|
| A01 Contrôle d'accès défaillant | Chaque requête sur un fichier filtre par propriétaire. Fichier d'un autre = 404 |
| A02 Défaillances cryptographiques | Mots de passe hachés avec un sel, JWT signé, tickets signés, liens aléatoires |
| A03 Injection | Requêtes paramétrées (EF Core), React échappe l'affichage |
| A04 Conception non sécurisée | Mot de passe jamais dans une adresse, ticket limité à un fichier et à 5 minutes |
| A05 Mauvaise configuration | Secrets dans `.env`, bases sur `127.0.0.1`, Scalar seulement en développement |
| A06 Composants vulnérables | Vérification avec `dotnet list package --vulnerable` et `npm audit` (voir plus bas) |
| A07 Authentification défaillante | Limite d'essais, même erreur pour email inconnu et mauvais mot de passe, token d'une heure |
| A09 Journalisation insuffisante | Chaque requête laisse une ligne de log (route, code, durée, tailles), sans jamais écrire le lien de partage. Les erreurs imprévues y sont aussi. Il manque encore des alertes automatiques (voir PERF.md) |

## Failles dans les dépendances

Dernière vérification : 23 décembre 2026. **Aucune faille connue** dans le back ni dans le front.

Les deux failles trouvées ce jour-là ont été corrigées. Le détail est dans MAINTENANCE.md.

| Dépendance | Gravité | Où | Correction |
|---|---|---|---|
| `Microsoft.Bcl.Cryptography` 10.0.2 (NuGet) | Élevée | Dépendance indirecte du back, par `JwtBearer` | Version 10.0.16 imposée dans `DataShare.Infrastructure.csproj` |
| `parse5`, par `jsdom` 26 (npm) | Élevée | Front, seulement pour les tests | `jsdom` passé en version 31 |

Pour vérifier :

```powershell
# Back
dotnet list package --vulnerable --include-transitive

# Front
npm audit
npm audit --omit=dev   # seulement ce qui part chez l'utilisateur
```

## Limites connues

- **Contenu des fichiers** : seule l'extension est contrôlée. Un programme renommé en `.txt` passerait. Un antivirus, par exemple ClamAV, serait une amélioration.
- **Token dans le `localStorage`** : un cookie `HttpOnly` serait plus sûr contre le vol par un script. Il faudrait alors ajouter une protection CSRF.
- **Pas de déconnexion côté serveur** : un token volé reste valable jusqu'à sa fin, une heure au plus.
- **Pas de règle de complexité** pour les mots de passe, seulement une longueur minimale.

## Avant une mise en ligne

- [ ] Mettre HTTPS, par exemple avec Nginx devant l'API et le front.
- [ ] Derrière Nginx, activer `ForwardedHeaders` : sinon toutes les demandes semblent venir de Nginx, et la limite d'essais bloquerait tout le monde à la fois.
- [ ] Ajouter les en-têtes de sécurité du front : `Content-Security-Policy`, `Strict-Transport-Security`.
- [ ] Garder les clés de Data Protection dans un endroit partagé, si plusieurs copies de l'API tournent. Sinon, un ticket créé par une copie serait refusé par une autre.
- [ ] Mettre les secrets dans un coffre (variables du serveur ou gestionnaire de secrets), pas dans un fichier.
- [ ] Vérifier une dernière fois les failles des dépendances (commandes ci-dessus).

## Signaler une faille

Ne créez pas d'issue publique sur GitHub. Contactez directement l'auteur du projet, en donnant les étapes pour reproduire le problème.
