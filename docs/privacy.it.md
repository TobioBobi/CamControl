Privacy di CamControl
Aggiornato: 22 novembre 2026
Editore: TobioBobi

Dati locali
L'indirizzo IP della telecamera, i nomi dei tasti, le assegnazioni dei preset e le posizioni all'avvio e all'uscita vengono salvati in %LOCALAPPDATA%\CamControl (settings.json, buttons.json, automatic-positions.json). Con MSIX, Windows può reindirizzare i file nell'area dati privata dell'app. Non sono presenti account utente, telemetria o pubblicità; nessun dato viene inviato all'editore.

Anche le preferenze di aspetto e lingua sono salvate localmente in questa cartella (appearance.json, language.json).

Controllo della telecamera
La ricerca delle telecamere invia richieste ONVIF sulla rete locale. Se salvi una telecamera rilevata, CamControl memorizza il suo ID dispositivo e l'ultimo indirizzo IP confermato in settings.json. La riconnessione automatica utilizza la stessa ricerca locale.

I comandi HTTP-CGI per movimento, zoom e preset vengono inviati tramite HTTP non cifrato alla telecamera configurata. CamControl non riceve né memorizza immagini, video o audio della telecamera. Le posizioni dei preset sono conservate dalla telecamera; il suo trattamento dei dati dipende dal dispositivo.

Demo
I comandi della demo non inviano comandi di rete. I nomi, le posizioni e le posizioni automatiche della demo rimangono solo in memoria e vengono eliminati alla chiusura dell'app. Le impostazioni della telecamera vengono conservate.

GitHub e assistenza
Il collegamento all'assistenza apre GitHub solo quando viene selezionato. Si applica l'informativa sulla privacy di GitHub. Le segnalazioni pubbliche sono visibili a tutti; non includere dati riservati.
Progetto e assistenza: https://github.com/TobioBobi/CamControl
Privacy di GitHub: https://docs.github.com/en/site-policy/privacy-policies/github-general-privacy-statement

Eliminazione dei dati
Con l'app chiusa, elimina %LOCALAPPDATA%\CamControl. Puoi ripristinare l'area dati privata di MSIX tramite le impostazioni delle app di Windows; elimina separatamente gli eventuali file presenti nella cartella indicata sopra. I preset salvati sulla telecamera vengono conservati.
