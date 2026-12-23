# DataShare - Performance

Ce document fixe un budget de performance, donne les mesures réelles et propose des optimisations.

## Front-end

### Budget de performance

Un budget est une limite à ne pas dépasser. Si une modification la dépasse, il faut la justifier ou optimiser avant de la fusionner.

Mesures du 23 décembre 2026, sur la version de production (`npm run build`).

| Métrique | Budget | Mesuré | Résultat |
|---|---|---|---|
| JavaScript au chargement (compressé gzip) | 120 Ko max | 92 Ko | ✅ |
| CSS (compressé gzip) | 10 Ko max | 3,5 Ko | ✅ |
| Polices téléchargées | 80 Ko max | 59 Ko (2 fichiers) | ✅ |
| Poids total d'une page | 250 Ko max | 155 Ko | ✅ |
| Nombre de requêtes | 10 max | 6 | ✅ |
| Score Lighthouse Performance (mobile) | 90 min | 98 à 99 | ✅ |
| Largest Contentful Paint (LCP) | 2,5 s max | 1,7 à 1,8 s | ✅ |
| Total Blocking Time (TBT) | 200 ms max | 0 à 10 ms | ✅ |
| Cumulative Layout Shift (CLS) | 0,1 max | 0,008 max | ✅ |

Les seuils de LCP et de CLS sont ceux que Google considère comme « bons » (Core Web Vitals).

### Poids du bundle

Résultat de `npm run build` :

| Fichier | Taille | Compressé (gzip) |
|---|---|---|
| JavaScript (`index-*.js`) | 288 Ko | 92 Ko |
| CSS (`index-*.css`) | 13 Ko | 3,5 Ko |

Le JavaScript contient React, React Router et le code des 5 pages.

Les polices Inter et DM Sans existent en plusieurs alphabets (latin, cyrillique, grec…). Le navigateur ne télécharge que ce dont la page a besoin : les 2 fichiers latins, soit 59 Ko.

### Scores Lighthouse

Lighthouse en mode mobile simulé (téléphone moyen, réseau 4G lent) :

| Page | Performance | Accessibilité | Bonnes pratiques | SEO |
|---|---|---|---|---|
| Accueil `/` | 99 | 100 | 100 | 100 |
| Connexion `/login` | 99 | 100 | 100 | 100 |
| Inscription `/register` | 98 | 100 | 100 | 100 |

En mode ordinateur, l'accueil obtient 100 en performance (LCP 0,4 s).

### Optimisations déjà faites

La première mesure a trouvé trois défauts. Ils ont été corrigés :

| Défaut | Correction | Avant | Après |
|---|---|---|---|
| Pas d'icône : erreur 404 dans la console | `public/favicon.svg` | Bonnes pratiques 96 | 100 |
| Pas de description de la page | `<meta name="description">` dans `index.html` | SEO 82 | 100 |
| Pas de `robots.txt` | `public/robots.txt`, qui demande aussi aux moteurs de ne pas indexer les liens de partage `/d/` | | |

Ce qui était déjà en place :

- Vite compresse et minifie le code, et donne aux fichiers un nom qui change à chaque version : ils peuvent rester longtemps dans le cache du navigateur.
- Pas de bibliothèque de composants ni de framework CSS : seulement des CSS Modules écrits à la main, 3,5 Ko en tout.
- Les polices sont hébergées avec le site (`@fontsource`) : pas d'appel à un serveur externe.
- Une seule image, une petite icône SVG. Le reste de l'interface est fait en CSS.

### Optimisations possibles

| Piste | Gain estimé | Effort |
|---|---|---|
| Charger chaque page seulement quand on l'ouvre (`React.lazy`) | Lighthouse estime 54 Ko de JavaScript inutilisé au chargement | Moyen |
| Précharger les deux polices (`<link rel="preload">`) | Affichage du texte un peu plus tôt | Faible |
| Mettre dans la page le CSS du haut de l'écran | Lighthouse estime 450 ms gagnées sur mobile lent | Moyen |

Avec des scores déjà au-dessus du budget, ces pistes ne sont pas prioritaires. Le découpage par page deviendra utile si l'application grossit.

### Refaire les mesures

```powershell
# Dans le dépôt du front
npm run build     # affiche la taille de chaque fichier
npm run preview   # sert la version de production sur http://localhost:4173
```

Puis, dans Chrome ou Edge : ouvrir http://localhost:4173, appuyer sur `F12`, onglet **Lighthouse**, choisir « Mobile », puis « Analyser le chargement de la page ». Faites la mesure dans une fenêtre de navigation privée, pour que les extensions du navigateur ne faussent pas le résultat.

À refaire avant chaque fusion dans `main` qui ajoute une bibliothèque ou une page.

## Back-end

### Le test de charge

Le script [perf/load-test.js](perf/load-test.js) utilise [k6](https://k6.io). Il joue deux scénarios :

1. **Usage normal**, pendant 1 minute 30. On monte jusqu'à **20 utilisateurs en même temps**, qui restent 1 minute. Chacun, en boucle : envoie un fichier de 1 Mo, lit les infos du lien, télécharge le fichier, liste ses fichiers, supprime le fichier, puis attend 1 seconde.
2. **Gros fichier** : ensuite, un seul utilisateur envoie, télécharge puis supprime 3 fichiers de 50 Mo.

Chaque fichier est supprimé à la fin de son tour : le test ne remplit pas la base. Il crée seulement 5 comptes `perf-...@example.com`. Pas plus, car la limite de 10 essais par minute bloquerait les inscriptions suivantes.

Le script contient des **objectifs** (`thresholds`) : si l'un n'est pas atteint, k6 signale l'échec.

### Conditions de la mesure

| Élément | Valeur |
|---|---|
| Date | 23 décembre 2026 |
| Ordinateur | Portable, Intel Core Ultra 5 135H, 16 Go de mémoire |
| API | `dotnet run -c Release` (version optimisée) |
| PostgreSQL et Garage | Dans Docker, sur le même ordinateur |
| k6 | v2.4, dans Docker |

Tout tourne sur le même ordinateur : il n'y a pas le délai d'un vrai réseau. En ligne, il faudrait ajouter le temps de trajet entre l'utilisateur et le serveur.

### Résultats

Au total : **5 885 requêtes, 0 erreur**, 55 requêtes par seconde, 1,4 Go envoyés et 1,4 Go reçus.

Le **p95** est le temps sous lequel se trouvent 95 % des requêtes. Il est plus parlant qu'une moyenne : il montre ce que vivent presque tous les utilisateurs, y compris les plus lents.

| Action | Route | Objectif (p95) | Médiane | p95 | Résultat |
|---|---|---|---|---|---|
| Connexion | `POST /auth/login` | 1 s | 48 ms | 87 ms | ✅ |
| Envoi de 1 Mo | `POST /files` | 1 s | 78 ms | 152 ms | ✅ |
| Infos du lien | `GET /links/{token}` | 300 ms | 6 ms | 17 ms | ✅ |
| Téléchargement de 1 Mo | `GET /links/{token}/content` | 500 ms | 170 ms | 296 ms | ✅ |
| Liste de mes fichiers | `GET /files` | 300 ms | 4 ms | 12 ms | ✅ |
| Suppression | `DELETE /files/{id}` | 300 ms | 10 ms | 25 ms | ✅ |

La connexion n'a que 5 mesures, à cause de la limite d'essais. Les autres actions en ont environ 1 170 chacune.

Gros fichiers (3 essais) :

| Action | Objectif (max) | Mesuré | Débit |
|---|---|---|---|
| Envoi de 50 Mo | 10 s | 0,93 à 1,01 s | environ 50 Mo/s |
| Téléchargement de 50 Mo | 10 s | 2,3 à 2,6 s | environ 20 Mo/s |

### Analyse

- **Les lectures sont très rapides** (liste, infos du lien : moins de 20 ms pour 95 % des requêtes). Les colonnes recherchées ont un index dans `database/init.sql` : le lien (`token`, unique), et le couple propriétaire et date d'envoi (`user_id, created_at DESC`), qui donne la liste déjà triée.
- **La connexion prend environ 50 ms, et c'est voulu.** Le hachage des mots de passe est lent exprès, pour qu'un attaquant qui volerait la base mette très longtemps à tester des mots de passe.
- **Le téléchargement est plus lent que l'envoi.** L'API ne donne pas d'accès direct à Garage : elle lit le fichier dans Garage et le renvoie au navigateur. Le fichier fait donc deux trajets. C'est le prix de la sécurité : seule l'API a les clés, et elle contrôle le ticket et la date de fin à chaque téléchargement.
- **Quelques requêtes isolées dépassent 2 s**, au tout début du test. C'est le démarrage à froid : .NET compile le code au premier appel, et les connexions à la base s'ouvrent. Elles n'apparaissent pas dans le p95.
- **Un fichier de 1 Go** prendrait environ 20 secondes à envoyer et 50 secondes à télécharger, à ces débits. Ce cas n'a pas été mesuré.

### Optimisations possibles

| Piste | Gain | Contrepartie |
|---|---|---|
| Télécharger directement depuis Garage avec une adresse temporaire signée (URL pré-signée S3), créée par l'API après ses contrôles | Le fichier ne fait plus qu'un trajet : téléchargement plus rapide, API moins chargée | Garage doit être joignable depuis Internet. Les en-têtes `nosniff` et `no-store` doivent être réglés côté Garage |
| Préparer l'API au démarrage (ReadyToRun, une requête de chauffe) | Plus de requête lente au début | Une compilation un peu plus longue |
| Mettre en cache la liste des fichiers | Moins de requêtes à la base | Inutile aujourd'hui : la liste répond déjà en 12 ms |

À cette charge, aucune optimisation n'est nécessaire. La première piste deviendrait utile avec beaucoup de gros téléchargements en même temps.

### Refaire le test

L'API doit être lancée en Release, avec PostgreSQL et Garage :

```powershell
# Fenêtre 1
docker compose up -d
dotnet run -c Release --project src/DataShare.Api

# Fenêtre 2, à la racine du dépôt
docker run --rm -v "${PWD}/perf:/perf" grafana/k6 run /perf/load-test.js
```

Le test dure environ 2 minutes. Pour viser une autre adresse, ajoutez `-e API_URL=http://...` après `docker run --rm`.

Lancez-le avant de fusionner un changement qui touche aux routes, à la base ou au stockage, et comparez avec le tableau ci-dessus.

## Suivi des métriques

À compléter : journalisation des temps de réponse et de la taille des fichiers.
