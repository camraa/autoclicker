# Audit d'Auto Clic

Sources : le code 2.6.0 (`src/`), la v1 (`v1/`) et un journal d'usage réel du 17 au 23/11/2026 de la 2.5.1 (1 977 lignes).

## Bugs constatés (2.5.1)

| Priorité | Constat | Preuve | Correction proposée |
|---|---|---|---|
| **Corrigé (2.6.1)** | « JOUER » était reconnu dans « SIGNALER JOUEUR » : le programme cliquait sur le signalement d'un joueur | Capture à l'appui ; 16 clics autour de (244, 1040) | Texte court : une lettre différente est tolérée, plus une lettre en plus ou en moins (`src/TextFinder.cs`). « REJOUER » reste accepté |
| **Corrigé (2.6.2)** | Autres clics peu sûrs (75 à 85 %) | 29 clics vers (1775, 928), quelques-uns isolés ; cible non vérifiée | Seuil à 88 % par défaut (presque tous les clics du bouton habituel sont à 90 % ou plus). Une config déjà enregistrée garde son seuil : le passer à 88 dans les paramètres |
| **Corrigé (2.6.2)** | Alertes d'inactivité à chaque partie | 316 alertes ; 316 écarts de plus de 10 min entre détections (médiane 14,8, p90 18,3, max 40,9) | Délai de 25 min par défaut (`Config.DefaultIdleMin`). Une config déjà enregistrée garde son délai |
| **Corrigé (2.6.2)** | Double action sur le même bouton | 71 détections à moins de 5 s de la précédente | Après une action, le bouton doit disparaître (au plus 8 s) avant la suivante (`MustDisappear`, `src/Engine.cs`) |
| **Déjà fait** | `CopyFromScreen` échoue : « Descripteur non valide » | 23/11 07:23, écran sans doute verrouillé | La détection note l'erreur une fois et réessaie chaque seconde (`DetectLoop`) |
| **Corrigé (2.6.2)** | Alertes perdues si le réseau tombe | 5 alertes non envoyées | Gardées 30 min (10 au plus) et renvoyées toutes les 20 s ; les erreurs de réglage ne sont pas renvoyées (`Reporter`) |
| **Corrigé (2.6.2)** | Fermetures non propres | 9 démarrages, 4 « Programme quitté » | L'arrêt de Windows et la fermeture de session sont notés ; les exceptions non gérées l'étaient déjà (`Program.cs`) |

## Timing

- **2.5.1** : environ 45,04 clics fixes / 10 min mesurés pour 45,37 attendus, soit −0,7 %
  (≈ 0,4 s par cycle de 52,9 s). Le calcul est approximatif (le journal compte aussi les
  détections), mais la cadence moyenne paraît correcte. Pour supprimer cette dérive :
  `_nextClick += p.Delay` au lieu de `Now + p.Delay` (`src/Engine.cs:472`), avec rattrapage
  limité. La macro tourne dans la même boucle que les clics (`src/Engine.cs:486`) et les retarde.
- **Corrigé (2.6.2)** : échéance fixe `_nextClick += p.Delay` (rattrapage limité : au-delà d'1 s de retard,
  on repart de maintenant). La macro envoie une touche par tour de boucle (0,1 s entre deux) au lieu de
  bloquer la boucle pendant toute la séquence, et suit elle aussi une échéance fixe.
- **v1 (PowerShell)** :
  - les `Sleep` de la macro bloquent le minuteur de l'interface environ 450 ms toutes les
    10 s et 100 ms toutes les 3 s : clics en retard, F10 parfois ignoré ;
  - l'échéance est recalculée après l'action, donc chaque retard s'ajoute ;
  - le minuteur WinForms a une précision d'environ 16 ms ;
  - appui et relâchement sans délai, que certains jeux ne voient pas ;
  - aller-retour relatif de la souris soumis à l'accélération Windows.

## Sécurité

- **Corrigé (2.6.2)** : sujet ntfy tiré par le générateur cryptographique (80 bits au lieu de 32 avec `System.Random`) ;
  un sujet de moins de 12 caractères ou sans chiffre est refusé dans les paramètres et la télécommande ne l'écoute pas.
- Le nom de sujet ntfy doit être long et aléatoire : refuser les noms courts ou devinables
  quand les captures ou la télécommande sont activées.
- Ne jamais publier `boutons.json`, `captures/` ni `AutoClic.log` (voir `.gitignore`).
- Exe non signé : avertissement SmartScreen.

## Améliorations

1. Seuil par bouton : les notifications « a commencé à jouer à Fortnite » contiennent vraiment le mot (75 à 79 % de ressemblance). Pas de règle « mot entier » : le bouton principal est « REJOUER ».
2. Pause hors jeu activée par défaut (elle existe, désactivée dans la config observée).
3. **Fait (2.6.2)** : tests automatiques (`tests/AutoClic.Tests`) : texte, sujet ntfy, config, touches. Reste : les échéances du moteur.
4. **Fait (2.6.2)** : compilation et tests par GitHub Actions (`.github/workflows/build.yml`) ; l'édition client est téléchargeable dans *Actions*. Reste : la publication des versions.
5. **Déjà fait** : rotation du journal (1 Mo, un ancien fichier `.old.log` gardé).
