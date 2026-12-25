# 05-03 — IHttpClientFactory

**Section :** 5. Downstream dependencies and resiliency  
**Priorité :** P1  
**Note :** 75 %  
**Statut :** Partial

**Énoncé de la checklist**

> Typed/named clients use `IHttpClientFactory` or an equivalent correct lifetime strategy.

## Lecture

`AddHttpClient()` est enregistré, et le code de production ne fait pas `new HttpClient()`. Les clients d’envoi sont toutefois des singletons qui gardent un HttpClient, plutôt que des clients typés nommés. Le cycle de vie est globalement correct ; il manque timeouts, handlers et un enregistrement plus explicite.

## Pistes

- Passer à `AddHttpClient<SendGridClient>()` etc. avec timeout.
- Éviter de capturer un HttpClient trop longtemps si les handlers doivent tourner.

## Pour les agents

- Infrastructure DependencyInjectionExtensions calls AddHttpClient().
- Message clients are keyed singletons taking HttpClient.
- No typed/named client registration.
- Tests may construct HttpClient with handlers; production path uses factory.
