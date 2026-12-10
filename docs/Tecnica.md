# Documentazione tecnica di Leia

## Architettura

L’applicazione usa C# e .NET Framework 4.8. WinForms gestisce message loop, finestra delle impostazioni e area di notifica. Il personaggio usa direttamente una finestra Win32 a livelli. La build x64 richiede il compilatore di sistema e gli asset già estratti. Impostazioni e metadati usano JSON. L’app non crea connessioni di rete.

| Componente | Responsabilità |
|---|---|
| `Program`, `PetApplication` | Avvio, istanza utente, coordinamento, pausa e timer adattivo. |
| `AnimationEngine` | Lettura dell’atlante, fotogrammi, durata, direzione, ancoraggio, cicli e transizioni consentite. |
| `SpriteRenderer`, `LayeredSprite` | Campionamento nearest-neighbor, flip, composizione premoltiplicata e overlay con alpha per pixel. La farfalla ha un proprio overlay click-through. |
| `BehaviorEngine` | Macchina a stati, pesi condizionati da profilo e umore, movimento, pause, reazioni ed eventi rari. |
| `TaskbarDetector`, `Native` | Barra primaria e barre secondarie, DPI, coordinate fisiche, auto-hide e rilevamento della finestra in primo piano a schermo intero. |
| `InteractionManager` | Click, doppio click, contatti ripetuti, trascinamento e osservazione del puntatore. |
| `SettingsManager` | Preferenze locali, scrittura tramite sostituzione del file, copia di recupero e avvio automatico per utente. |
| `SettingsWindow`, `SystemTrayManager` | Impostazioni, About e comandi di sessione. |
| `AudioManager` | Riproduzione di brevi WAV locali con controllo audio. |
| `Diagnostics`, `Benchmark` | Verifiche ripetibili con i comandi diagnostici indicati nel report. |

## Modello comportamentale

I pesi di partenza del profilo Balanced sono 25 riposo, 20 camminata, 20 sonno, 10 seduta, 8 pulizia, 6 gioco, 5 stretching, 3 corsa e 3 salti o agguati. Il modello normalizza il sorteggio dopo aver corretto i pesi con energia, curiosità, voglia di giocare, sonnolenza e attenzione. Le cinque variabili evolvono con il tempo e con le azioni. La sessione inizia con un breve riposo. Il sonno ordinario dura circa un minuto o più e viene seguito da risveglio, sbadiglio e stiramento.

Le pose da alzata, assestamento, risveglio, seduta, accovacciamento e atterraggio collegano gli stati. La velocità accelera e decelera prima del cambio di direzione. La frequenza delle animazioni di locomozione è circa 8–15 FPS di progetto. Le pose di riposo e sonno durano più a lungo. Il timer gira a circa 50 Hz in movimento e rallenta negli stati statici. A personaggio nascosto il motore smette di aggiornare gli sprite e continua a controllare le condizioni di ripresa.

## Integrazione con Windows

Le finestre `Shell_TrayWnd` e `Shell_SecondaryTrayWnd` individuano i bordi effettivi. Le API AppBar completano il rilevamento sull’auto-hide. Con una barra inferiore visibile i piedi sono ancorati al suo bordo superiore. Quando la barra rientra si usa un margine dal bordo inferiore per lasciare libera la zona di richiamo. Su un monitor privo di barra si usa il margine inferiore del desktop. Con barre in alto o laterali, dove manca un bordo superiore utilizzabile, Leia cammina appena sotto la barra in alto o sul bordo inferiore a fianco di quella laterale.

La finestra del personaggio usa `WS_EX_NOACTIVATE`, `WS_EX_TOOLWINDOW` e `UpdateLayeredWindow`. Windows lascia passare direttamente i messaggi del mouse nei pixel con alpha zero. Il drag inizia soltanto dopo una pressione sulla sagoma e una soglia di spostamento. L’app legge la posizione del cursore e lo stato del pulsante durante il drag. Il gioco a schermo intero viene rilevato dalla finestra in primo piano e dal suo ingombro DWM sul monitor scelto. Una finestra ordinaria con titolo massimizzata viene esclusa. Il rilevamento non usa iniezione, hook globali né classificazione del processo. [Finestre a livelli](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows) · [API AppBar](https://learn.microsoft.com/en-us/windows/win32/api/shellapi/nf-shellapi-shappbarmessage)

## Asset e manutenzione

- `art/leia-original.png` è il riferimento fornito.
- `art/frames` contiene 73 PNG RGBA. Le celle misurano 188 × 152, con appoggio nominale a (94, 135). Le pose in aria hanno uno scostamento verticale incorporato. Le sequenze hanno una direzione nativa, riflessa dal renderer quando necessario.
- `Assets/leia-atlas.png` contiene le stesse celle in un atlante. `Assets/animations.json` mappa i nomi delle celle sulle coordinate e descrive 26 clip, con durata di ciascun frame, ancoraggio, direzione, loop e transizioni.
- Lo script usa confini espliciti per ogni riga e cella. Isola il componente del gatto, recupera i dettagli chiari nel muso e uniforma la linea di appoggio. Sbadiglio, fastidio, impastamento e pancia in su usano sei variazioni pixel art derivate dai fotogrammi forniti. Ritratto, cappellino, farfalla, icona e suoni vengono salvati come file separati.

Per rigenerare, usa Python 3.10 e Pillow 10.3.0 con `python .\tools\prepare_assets.py` dalla radice sorgente. Per aggiungere una posa, aggiorna lo script con la nuova cella e modifica il clip corrispondente. Per aggiungere un comportamento autonomo, collega il nuovo clip a uno stato e alle relative transizioni.
