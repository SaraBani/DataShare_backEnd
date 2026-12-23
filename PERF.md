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

À compléter : test de charge et temps de réponse.

## Suivi des métriques

À compléter : journalisation des temps de réponse et de la taille des fichiers.
