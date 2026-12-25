# 06-10 — Scan d’image à la release

**Section :** 6. Docker images and container configuration (Web VM)  
**Priorité :** P1  
**Note :** 0 %  
**Statut :** Fail

**Énoncé de la checklist**

> Container and dependency vulnerability scans are part of the release process.

## Lecture

Aucun workflow ne scanne l’image avant publication. Même si NuGet est propre aujourd’hui, l’image de base peut contenir des paquets OS vulnérables. Un scan d’image doit faire partie de chaque release.

## Pistes

- Scanner l’image dans `publish-docker.yaml` et bloquer Critical/High.
- Rescanner périodiquement l’image déjà en production.

## Pour les agents

- No Trivy/Grype/Scout step in workflows.
- publish-docker builds and pushes without a scan gate.
