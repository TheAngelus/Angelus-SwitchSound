# 🎧 Angelus SwitchSound

**Version 1.1.1 | Windows 10 / 11 | C# / .NET Framework 4.8**

Angelus SwitchSound est un utilitaire Windows léger permettant de créer et de gérer plusieurs profils audio, afin de changer simultanément de sortie audio et de microphone en un seul clic ou à l'aide d'un raccourci clavier.

Plus besoin d'ouvrir les paramètres audio de Windows pour passer de ses haut-parleurs à son casque ou à NVIDIA Broadcast !

## ✨ Fonctionnalités

- Gestion simultanée des sorties audio et des microphones.
- Création, modification et suppression des profils.
- Accès rapide depuis la zone de notification Windows.
- Détection automatique du profil actif.
- Raccourcis clavier personnalisables.
- Interface moderne avec thème sombre.
- 12 formes d'icônes disponibles.
- Couleurs personnalisables pour chaque profil.
- Notifications visuelles temporaires.
- Démarrage automatique avec Windows.
- Sauvegarde locale des paramètres au format JSON.
- Journal de diagnostic intégré.
- Fonctionnement sans Rainmeter ni PowerShell.

## 🎨 Personnalisation

Chaque profil audio peut disposer de ses propres paramètres :

- Nom du profil.
- Périphérique de sortie audio.
- Microphone.
- Forme de l'icône.
- Couleur de l'icône.
- Raccourci clavier.

L'icône présente dans la zone de notification évolue automatiquement selon le profil actif.

## 🔔 Notifications

Lors de l'activation d'un profil, une notification visuelle temporaire affiche son nom, son icône personnalisée ainsi que les périphériques audio sélectionnés.

Elle disparaît automatiquement après trois secondes et est conçue pour ne pas interrompre l'utilisation de l'application en cours.

## 📥 Installation

1. Télécharger la dernière version disponible.
2. Extraire l'archive dans le dossier de votre choix.
3. Exécuter `Lancer_SwitchSound.cmd`.
4. Le programme sera compilé localement et lancé automatiquement.
5. Retrouver Angelus SwitchSound dans la zone de notification Windows.

Une fois la compilation effectuée, l'application peut être lancée directement depuis `AngelusSwitchSound.exe`.

## 💻 Configuration requise

- Windows 10 ou Windows 11.
- Microsoft .NET Framework 4.8.
- Périphériques audio reconnus par Windows.

Aucun droit administrateur n'est normalement nécessaire.

## 🛠️ Technologies utilisées

- C#
- Windows Forms
- .NET Framework 4.8
- Windows Core Audio
- Interfaces COM
- Configuration JSON
- API Win32

La sélection des périphériques par défaut utilise notamment l'interface Windows PolicyConfig, dont la compatibilité peut évoluer avec les futures versions de Windows.

## 🔒 Confidentialité

Angelus SwitchSound fonctionne entièrement en local.

- Aucune collecte de données à distance.
- Aucune télémétrie.
- Aucun compte utilisateur nécessaire.
- Aucune connexion Internet requise pour son fonctionnement.

## 📋 Historique des versions

### Version 1.1.1
- Notifications visuelles indépendantes de la barre des tâches.
- Correction de l'affichage des boutons de raccourcis.
- Activation et désactivation des notifications.

### Version 1.1.0
- Refonte graphique avec thème sombre.
- Personnalisation des icônes et des couleurs.
- Raccourcis clavier personnalisables.
- Ajout d'une fenêtre À propos.

### Version 1.0.2
- Ajout du journal de diagnostic.

### Version 1.0.1
- Correction de la détection des périphériques audio.

### Version 1.0.0
- Première version du logiciel.

## 🚀 Évolutions futures

Le projet évoluera progressivement en fonction des besoins et des retours des utilisateurs.

## 👤 Auteur

**Angelus**

Développé avec l'assistance de ChatGPT.

⭐ Si ce projet vous est utile, n'hésitez pas à lui attribuer une étoile sur GitHub !
