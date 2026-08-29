# Répartiteur de dépenses

Application de partage de dépenses de groupe : on crée un groupe, on y ajoute
des dépenses payées par l'un ou l'autre, et l'application dit qui doit combien
à qui — en simplifiant les dettes pour minimiser le nombre de virements.

Backend ASP.NET Core (.NET 10) et frontend React + Vite + TypeScript, dans un
même dépôt.

```
backend/    solution .NET : domaine, API HTTP, tests
frontend/   application React servie par Vite
```

## Démarrer

Les deux moitiés se lancent séparément, dans deux terminaux.

**Backend** — écoute sur `http://localhost:5196` (profil `http`, en clair, sans
redirection HTTPS). La base SQLite `expensesplitter.db` est créée au démarrage
par les migrations EF Core ; aucune installation de serveur de base de données
n'est nécessaire.

```sh
cd backend/src/ExpenseSplitter.Api
dotnet run --launch-profile http
```

**Frontend** — écoute sur `http://localhost:5173` et relaie `/api` vers le
backend.

```sh
cd frontend
npm install
npm run dev
```

Si le backend tourne sur un autre port, la cible du proxy se surcharge sans
modifier de fichier suivi :

```sh
API_PROXY_TARGET=http://localhost:5200 npm run dev
```

## Vérifier

```sh
# Backend
cd backend && dotnet test

# Frontend
cd frontend
npm run typecheck   # tsc --noEmit
npm test            # vitest
npm run build       # typecheck + build de production
```

`npm run build` enchaîne `tsc --noEmit` puis `vite build` : Vite seul transpile
sans vérifier les types, les enchaîner fait qu'un build vert vaut aussi
garantie de typage.

## Contrat HTTP

Toutes les routes sont préfixées par `/api`. Les montants circulent en
**chaînes décimales** (`"33.34"`) et jamais en nombres JSON : un décimal exact
ne survit pas à un double, et l'arrondi se ferait au mauvais endroit.

| Méthode | Route | Réponse |
| --- | --- | --- |
| `POST` | `/groups` | 201 `GroupDto` · 400 |
| `GET` | `/groups` | 200 `GroupSummaryDto[]` |
| `GET` | `/groups/{groupId}` | 200 `GroupDto` · 404 |
| `POST` | `/groups/{groupId}/members` | 201 `MemberDto` · 400 · 404 |
| `GET` | `/groups/{groupId}/expenses` | 200 `ExpenseDto[]` · 404 |
| `POST` | `/groups/{groupId}/expenses` | 201 `ExpenseDto` · 400 · 404 |
| `GET` | `/groups/{groupId}/balances` | 200 `BalanceDto[]` · 404 |
| `GET` | `/groups/{groupId}/settlements` | 200 `SettlementDto[]` · 404 |

Les sous-ressources d'un groupe inexistant répondent **404**, et non 200 avec
une liste vide.

Les erreurs de validation sont des `ValidationProblemDetails` ASP.NET Core :
`{ "errors": { "amount": ["..."] } }`. Sur une répartition personnalisée, les
clés peuvent être indexées — `customSplits[0].share`, `customSplits[1].memberId`
— en plus de la clé plate `customSplits`.

Les types TypeScript correspondants sont dans
[`frontend/src/api/types.ts`](frontend/src/api/types.ts).

## Le frontend en bref

```
src/
  api/          types du contrat, client HTTP typé
  components/   composants d'interface
  hooks/        useAsyncData : chargement / erreur / donnée
  lib/          money.ts, memberStyle.ts, date.ts
  pages/        accueil, détail de groupe, 404
```

Quelques partis pris qui expliquent la forme du code :

**L'argent est manipulé en centimes entiers.** `src/lib/money.ts` est le seul
module autorisé à lire un montant ; il n'y a pas de `parseFloat` ailleurs.
Additionner des parts en flottant dérive (`0.1 + 0.2 !== 0.3`), et c'est
précisément le calcul qui décide si une répartition personnalisée tombe juste.
Le module est couvert par des tests.

**Le système de design est en jetons.** Couleurs, ombres et primitives
(`.card`, `.field-input`, `.btn-*`) vivent dans `src/index.css` ;
`tailwind.config.js` ne fait que leur donner un nom de classe. Aucun composant
n'écrit de couleur brute.

**Le sens d'un solde ne repose pas sur la couleur.** Créditeur et débiteur se
distinguent par la phrase, le signe `+`/`−`, la flèche *et* la teinte — la
palette étant en outre choisie pour rester lisible en deutéranopie.

**Les calculs appartiennent au backend.** Soldes et règlements sont rechargés
depuis le serveur après l'ajout d'une dépense plutôt que recalculés localement,
pour que l'affichage ne puisse pas diverger silencieusement de la source de
vérité.

## Limites connues

Ce projet est une démo de portfolio, pas un service destiné à être déployé
tel quel. En particulier :

- **Aucune authentification.** `GET /api/groups` liste tous les groupes de la
  base sans restriction — n'importe qui avec l'URL voit tout. Pas de notion
  d'utilisateur ni de propriétaire de groupe.
- **Aucune pagination.** `GET /api/groups` et les listes de dépenses renvoient
  l'intégralité des lignes ; correct pour une démo locale, pas pour un usage
  réel avec beaucoup de données.
- **Messages de validation en anglais.** Le domaine (`ExpenseSplitter.Domain`)
  écrit ses messages d'erreur en anglais (convention du code) ; l'interface
  est en français. Un message de validation non anticipé par le client
  s'affichera donc tel quel, en anglais, sous le champ concerné.
- **Montant maximal d'une dépense : 999 999 999,99.** Au-delà, la création est
  rejetée en 400 (le domaine borne le montant pour rester dans une plage de
  centimes représentable en entier 64 bits).
