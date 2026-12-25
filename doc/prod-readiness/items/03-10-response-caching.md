# 03-10 — Cache de réponses sûr

**Section :** 3. HTTP contracts, exception handling, and runtime behaviour  
**Priorité :** P1  
**Note :** 100 %  
**Statut :** Pass

**Énoncé de la checklist**

> Response caching is absent or safely configured for authenticated / tenant-specific data.

## Lecture

L’API n’active pas de cache HTTP de réponses. Les données authentifiées ou propres à un realm ne risquent donc pas d’être resservies à un autre appelant par ce mécanisme. Le cache mémoire des sessions est un état serveur, pas un cache de réponses. Si un cache est ajouté plus tard, il devra varier selon l’identité et le realm.

## Pistes

- Ne pas ajouter `ResponseCache` / `OutputCache` sur les routes authentifiées sans `Vary` et sans clé d’usager/realm.
- Si Nginx cache un jour, exclure `/api` authentifié.

## Pour les agents

- No AddResponseCaching, ResponseCache, or OutputCache in application code.
- AddDistributedMemoryCache is used for session state only.
- Score 100% because the control is satisfied by absence, which is allowed by the checklist wording.
