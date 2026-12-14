# Maquettes Usine

Sources de la planche de maquettes publiée sur claude.ai (artefact « Maquettes Usine ») :
écrans des orchestrateurs, atelier, gate Teams, Usine Desktop, parcours par prompt, blueprints,
inbox de tri des retours et schémas d'architecture. Données fictives.

- `project/` : un fichier `.dc.html` par écran, et `canvas.json` (position des écrans sur la planche).
- `generateurs/` : scripts Python qui produisent les graphes (blueprints, schémas d'architecture,
  canvas de l'atelier) avec des coordonnées calculées. Ils écrivent dans un dossier de travail : adapter
  la variable `OUT` en tête de chaque script avant de les relancer.

Copie de référence : la planche en ligne peut avoir été modifiée à la main depuis.
