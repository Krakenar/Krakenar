# 09-02 — Moniteur externe

**Section :** 9. Health, logs, metrics, and alerting  
**Priorité :** P0  
**Note :** 0 %  
**Statut :** Unknown

**Énoncé de la checklist**

> An external monitor detects API downtime even when the Web VM is offline.

## Lecture

Si la VM web est éteinte, un contrôle qui tourne sur cette même VM ne dira rien. Il faut une sonde externe, depuis un autre réseau, qui alerte quand l’URL publique ne répond plus. Aucune preuve dans le dépôt.

## Pistes

- Configurer un uptime check externe sur l’URL HTTPS publique.
- Alerter une personne nommée.
- Tester en coupant volontairement le service, hors heures si besoin.

## Pour les agents

- Unknown. Need monitor URL, interval, destination.
