# 02-07 — SQL paramétré et entrées contraintes

**Section :** 2. Authentication, authorization, and API security  
**Priorité :** P0  
**Note :** 90 %  
**Statut :** Pass

**Énoncé de la checklist**

> SQL is parameterized; untrusted URLs, paths, uploads, and deserialized content are constrained appropriately.

## Lecture

L’accès aux données passe par Entity Framework et des requêtes LINQ, donc paramétrées. Il n’y a pas d’API d’upload de fichiers. Les URL métier sont limitées à http/https. La désérialisation JSON cible des types connus. C’est l’un des contrôles les plus solides du dépôt. Il manque surtout des tests HTTP qui le confirment de bout en bout.

## Pistes

- Conserver l’interdiction du SQL brut interpolé.
- Si un upload est ajouté plus tard : type, taille, stockage hors racine web.
- Ajouter quelques tests d’injection / LIKE sur la recherche.

## Pour les agents

- Queriers use EF Core LINQ; LIKE wildcards escaped in `QueryingExtensions.ToLikePattern`.
- No `FromSql` in `backend/src`; raw SQL only in integration test reset.
- No `IFormFile` upload endpoints.
- `UrlValidator` allows absolute http/https URIs.
- JSON uses concrete DTOs, no `TypeNameHandling`.
