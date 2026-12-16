<h1 align="center">CorbolImg</h1>

<p align="center"><sub>Prima si chiamava <b>AppImg</b> (fino alla versione 1.3.0): chi ha già installato la versione vecchia riceve CorbolImg con l'aggiornamento automatico, con impostazioni e dati.<br>Formerly <b>AppImg</b> (up to version 1.3.0): existing installations get CorbolImg through the automatic update, keeping settings and data.</sub></p>

<p align="center">
  Visualizzatore di immagini per Windows, leggero e veloce, con convertitore integrato.<br>
  Apre JPEG, PNG, HEIC, WebP, AVIF, TIFF, GIF animate, RAW e altri; salva in PNG, JPEG, WebP, HEIC, TIFF, BMP, GIF, JPEG XR, ICO o PDF.<br>
  <a href="#english">English below</a> · <a href="https://github.com/corbolma/CorbolImg/wiki">Wiki</a>
</p>

<p align="center">
  <b>🔍 Come la macchina Esper di <i>Blade Runner</i>:</b> <i>«Zooma su B3. Migliora. Spostati a destra. Migliora ancora. Dammi una copia.»</i><br>
  La <a href="#griglia-ia">Griglia IA</a> ingrandisce e ricostruisce i dettagli con l'IA, sul tuo PC, anche a voce.<br>
  <b>🔍 Like the Esper machine in <i>Blade Runner</i>:</b> <i>"Zoom into B3. Enhance. Track right. Enhance again. Give me a hard copy."</i><br>
  The <a href="#ai-grid">AI grid</a> zooms in and rebuilds details with AI, on your PC, by voice too.
</p>

<p align="center">
  <a href="https://github.com/corbolma/CorbolImg/releases/latest"><b>⬇ Scarica l'ultima versione</b></a> ·
  <a href="https://github.com/corbolma/CorbolImg/issues">Segnala un problema</a>
</p>

<p align="center">
  <img src="docs/visualizzatore.png" alt="CorbolImg: una foto con il pannello informazioni" width="720">
</p>
<p align="center"><sub>Il visualizzatore con il pannello informazioni (immagini di esempio)</sub></p>

---

## Italiano

### Visualizzatore
- **Apri un'immagine e scorri le altre** della stessa cartella con le frecce ← →, i tasti laterali del mouse o le frecce che compaiono ai lati della finestra.
- **Zoom** con la rotellina (attorno al punto indicato dal mouse), *Adatta alla finestra*, *Dimensioni reali*; trascina per spostarti nelle immagini grandi; doppio clic per passare da adattata a 100%.
- **Rotazione**, **schermo intero** (F11) e **presentazione** (F5).
- **Pannello informazioni** (I): formato, dimensioni, peso, data dello scatto, fotocamera, esposizione (diaframma, tempo, ISO, focale) e posizione GPS con link alla mappa.
- **GIF animate** riprodotte, **trasparenza** mostrata su sfondo a scacchi, **foto dritte** secondo l'orientamento EXIF del telefono.
- **Copia** (Ctrl+C) l'immagine per incollarla in un altro programma o il file in Esplora file; **Sposta nel Cestino** (Canc).
- **Stampa** (Ctrl+P): l'immagine mostrata, con le rotazioni non ancora salvate, centrata nella pagina orientata come l'immagine; alle dimensioni reali se ci sta, altrimenti ridotta per riempire la pagina. Si sceglie la stampante nella finestra di Windows (anche *Microsoft Print to PDF*).
- **Incolla** (Ctrl+V) un'immagine dagli appunti: file copiati in Esplora file, oppure un'immagine copiata da un altro programma (cattura dello schermo, browser, Paint...), che viene aperta come PNG temporaneo: per tenerla usa **Salva come** (Ctrl+S), altrimenti viene cancellata dopo 7 giorni. Funziona anche nel convertitore, per aggiungerla all'elenco; i file convertiti da un'immagine incollata vanno in *Immagini* se non scegli un'altra cartella.
- Le immagini vicine vengono preparate in anticipo, così il passaggio da una all'altra è immediato.

### Convertitore
- **Salva come** (Ctrl+S): salva l'immagine aperta in un altro formato, con la rotazione applicata.
- **Converti** (Ctrl+E): una finestra per convertire **molte immagini insieme**: questa, tutte quelle della cartella, oppure file e cartelle trascinati dentro. Qualità regolabile (JPEG, JPEG XR, PDF), riduzione opzionale (lato lungo massimo, larghezza × altezza con o senza proporzioni bloccate, oppure percentuale; le immagini non vengono mai ingrandite), cartella di destinazione a scelta. Mentre cambi formato, qualità o riduzione, la colonna **Previsto** mostra il peso che avrà ogni file e in basso compare il **totale previsto** rispetto a quello attuale (es. *≈ 711 KB, ora 6,4 MB, −89%*): le immagini vengono codificate davvero in memoria, quindi la stima coincide con il risultato.
- Formati in uscita: PNG, JPEG, TIFF, BMP, GIF, JPEG XR, **ICO** (icona da 16 a 256 px) e **PDF** (una pagina per immagine). **WebP** e **HEIC** compaiono se sul PC è installato il relativo encoder.
- La trasparenza resta nei formati che la supportano; negli altri diventa bianca. L'originale non viene mai sovrascritto: se il file esiste viene creato `foto (1).png`, salvo scelta diversa.
- Da Esplora file: seleziona le immagini → tasto destro → **Invia a → CorbolImg** apre direttamente il convertitore.

<p align="center"><img src="docs/convertitore.png" alt="CorbolImg: sei immagini da convertire in JPEG, ridotte e con il peso previsto" width="620"></p>

### Griglia IA
> **Come in *Blade Runner*.** Deckard davanti alla macchina Esper: *«Zooma su B3. Migliora. Spostati a destra. Migliora ancora. Stop. Dammi una copia.»* Nella Griglia IA si può fare davvero, scrivendolo o dettandolo all'assistente: l'immagine si divide a scacchiera, si entra nei riquadri e l'IA ricostruisce i dettagli.

Il pulsante **Griglia IA** (tasto **G**) divide l'immagine come una scacchiera: colonne A, B, C... e righe 1, 2, 3..., quindi ogni riquadro ha un nome (A1 è in alto a sinistra). Scegli il numero di colonne e righe, clicca un riquadro e:
- **Migliora con IA**: lo ingrandisce ×2, ×3 o ×4 con [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN), una rete neurale che ricostruisce i dettagli invece di sfocare. Modelli *Foto*, *Disegni e grafica* e *Veloce*. Gira **sul PC** con la scheda video (vanno bene anche le grafiche integrate Intel/AMD con driver Vulkan): le immagini non escono dal computer.
- **Salva riquadro**: salva solo quel riquadro (la versione migliorata o ritoccata, se c'è), con un nome come `foto_F3_x4.png`.
- **Suddividi riquadro** (doppio clic o Invio): il riquadro diventa una nuova scacchiera da dividere di nuovo, e così via in profondità (`foto_F3-B2_x4.png`). **Indietro** (Backspace) torna al livello precedente.

**Assistente**: scrivi cosa vuoi fare e lo fa lui, comandando Real-ESRGAN: *«migliora F3 e salvalo in JPEG»*, *«dividi in 4×4 e zooma su B2»*, *«trova la targa e rendila leggibile»*. Vede la scacchiera (ridotta, con le etichette), sceglie i riquadri, li migliora, li apre, cambia griglia e salva accanto all'originale; nel riquadro di dialogo scrive cosa ha fatto. Servizi: **Claude Code** (abbonamento Claude, nessuna chiave: è quello predefinito), **Claude** (API Anthropic, con chiave) o un servizio **compatibile OpenAI** con un modello che vede le immagini (OpenAI, OpenRouter, Ollama, LM Studio...), oppure l'**assistente locale**: Ministral 3 8B o Qwen3.5 9B con llama.cpp sul PC, gratis e senza che i dati escano dal computer (si scaricano una volta sola dalle impostazioni, circa 6 GB, e servono almeno 16 GB di RAM; se CorbolPrompt li ha già scaricati si usano quelli). È più lento e meno preciso di Claude. Le chiavi sono cifrate con DPAPI di Windows. Sotto la richiesta, come in CorbolPrompt: **Detta** (dettatura vocale di Windows, Win+H), **Recenti** (le domande già fatte, anche con ↑/↓ nella casella), **Nuova chat** (l'assistente dimentica la conversazione) e **Chiedi**, che diventa **Ferma** mentre l'assistente lavora; sopra la casella compare *Sta scrivendo… 12 s* e poi *Sta lavorando…* mentre esegue le azioni.

**Comandi**: il link *Comandi* nel riquadro dell'assistente (o scrivere **?**) elenca cosa puoi chiedere per ingrandire e migliorare un riquadro. Si può anche fare **come in *Blade Runner*** (1982), quando Deckard esplora una foto con la macchina Esper dando ordini a voce: *«Zooma su B3. Migliora. Spostati a destra. Migliora ancora. Stop. Dammi una copia.»*, anche dettandolo.

**Ritocchi** (chiedendoli all'assistente): luminosità, contrasto, saturazione, colori più caldi o freddi, livelli automatici (foto spente o con una dominante), bianco e nero, seppia, nitidezza, riduzione del rumore, sfocatura, pixel grossi (per coprire targhe e volti), rotazione o raddrizzamento di pochi gradi e specchio. Per esempio *«schiarisci B2 e aumenta un po' il contrasto»*, *«copri la targa in D4»*, *«raddrizza l'orizzonte»*. Si fanno sul PC senza scaricare niente, anche solo su una zona del riquadro, e si possono annullare uno alla volta (*«annulla l'ultimo ritocco di B2»*) o tutti (*«riporta B2 all'originale»*). I riquadri ritoccati compaiono nella scacchiera con il segno **R**, entrano nel salvataggio dell'immagine intera (foto_mod.png) e, se li fai dentro un riquadro aperto, tornando indietro passano al riquadro di partenza. Per ritoccare tutta la foto l'assistente usa una griglia 1×1.

Real-ESRGAN non è incluso nell'installer: al primo miglioramento CorbolImg chiede il permesso e lo scarica dalla release ufficiale su GitHub (~45 MB, una sola volta), ne verifica lo SHA-256 e lo mette in `%LOCALAPPDATA%\CorbolImg\realesrgan` (la disinstallazione lo rimuove).

### Crea con l'IA
Il pulsante **Crea** (**Ctrl+N**, anche dal tasto destro o dalla finestra vuota) apre un pad per fare un'immagine **da zero** descrivendola all'assistente: *«un poster verticale con le montagne al tramonto e il titolo DOLOMITI»*, *«il logo di una gelateria, blu e bianco»*, *«un biglietto di auguri quadrato con la scritta Buon Natale»*. Poi la correggi a parole: *«sole più grande»*, *«sposta la barca a sinistra»*, *«testo in grassetto con un'ombra»*, *«annulla l'ultima modifica»*.
- L'assistente non produce pixel: **disegna** descrivendo la scena (forme, curve, sfumature, trasparenze, sfocature, ombre e testo con i font di Windows), che CorbolImg disegna sul PC e gli rimanda a ogni richiesta, così vede il risultato e lo corregge. Va bene per poster, loghi, icone, biglietti, copertine, sfondi e illustrazioni in stile piatto o a strati; le foto realistiche no.
- In alto: **Nuova**, **Annulla** e **Ripeti** (Ctrl+Z / Ctrl+Y; ogni risposta dell'assistente si annulla in un passo), dimensioni della **Tela** e **Formati** pronti (Full HD, storie, post quadrato, A4 a 300 dpi, 4K...).
- **Salva** in PNG, JPEG, WebP o **SVG** (vettoriale: si ingrandisce senza perdere qualità). L'assistente salva da solo nella cartella Immagini se glielo chiedi.
- **Griglia IA**: salva l'immagine e la apre nella Griglia IA, per migliorare o ritoccare i dettagli.
- L'ultima creazione viene ripresa alla prossima apertura. Stesso assistente e stesse impostazioni della Griglia IA, con gli stessi pulsanti (Detta, Recenti, Nuova chat, Chiedi) e comandi (**?**).

### Modifica con l'IA
Tasto destro su un'immagine aperta → **Modifica con l'IA...** (**Ctrl+M**, anche dalla freccia accanto a *Crea*): la foto si apre nel pad Crea e la modifichi a parole con l'assistente.
- **Ritocchi**: luminosità, contrasto, colori più caldi o freddi, livelli automatici, nitidezza, riduzione del rumore, bianco e nero, seppia, raddrizzamento e pixel grossi su una zona (*«copri la targa»*).
- **Sopra la foto**: titoli, didascalie, frecce, cerchi, evidenziazioni, cornici, angoli arrotondati, ombre, filigrane (*«aggiungi il titolo Estate 2026 in basso»*, *«una freccia rossa sul campanile»*).
- **Ritaglio** (*«ritaglia quadrato»*) e tela più grande per bordi e didascalie.
- L'**originale non viene toccato**: la copia si salva accanto, con un nome come `foto (modificata).jpg`. L'assistente non può cambiare quello che la foto mostra (togliere una persona, sostituire il cielo) e può usare solo le foto che hai aperto tu.

### Formati letti
CorbolImg usa i codec di Windows: legge BMP, PNG, JPEG, GIF, TIFF, ICO, JPEG XR e, con le estensioni gratuite del Microsoft Store, anche **HEIC/HEIF** (foto di iPhone), **WebP**, **AVIF**, **JPEG XL** e i **RAW** delle fotocamere (CR2, CR3, NEF, ARW, DNG, ORF, RW2...). Se un'immagine non si apre, installa l'estensione corrispondente: *Estensioni immagine HEIF* (con *Estensioni video HEVC*), *Estensioni immagine WebP*, *Estensione video AV1*, *Raw Image Extension*.

### Tasti
| Tasto | Azione | Tasto | Azione |
|---|---|---|---|
| ← → · PagSu PagGiù · Spazio | immagine precedente / successiva | Ctrl+O | apri |
| Home · Fine | prima / ultima | Ctrl+S | salva come |
| + − · rotellina | zoom | Ctrl+E | converti |
| 0 · 1 | adatta · dimensioni reali | Ctrl+C | copia |
| R · Shift+R | ruota a destra / sinistra | Canc | sposta nel Cestino |
| F11 · F · Esc | schermo intero | I | informazioni |
| F5 | presentazione | Ctrl+W | chiudi |
| G | griglia IA | Ctrl+V | incolla dagli appunti |
| Ctrl+N | crea con l'IA | Ctrl+M | modifica con l'IA |
| Ctrl+P | stampa | | |

### Installazione
1. Scarica `CorbolImg-Setup-X.Y.Z.exe` dalle [Releases](https://github.com/corbolma/CorbolImg/releases/latest).
2. Avvialo. **Non servono permessi di amministratore**: installa solo per l'utente corrente.
3. Se compare *"Windows ha protetto il PC"*, clicca **Ulteriori informazioni → Esegui comunque** (l'eseguibile non è firmato digitalmente).
4. Per aprire le immagini con CorbolImg con un doppio clic: al termine dell'installazione rispondi **Sì** e scegli CorbolImg in *Impostazioni → App predefinite* (Windows non permette ai programmi di farlo da soli). Si può fare anche dopo, dal menu **⋯ → Imposta come visualizzatore predefinito**, oppure con tasto destro su un'immagine → *Apri con* → *Scegli un'altra app* → CorbolImg → *Sempre*.

Installazione silenziosa (per l'IT): `CorbolImg-Setup-X.Y.Z.exe /silent` · Disinstallazione: Impostazioni → App, oppure `"%LOCALAPPDATA%\Programs\CorbolImg\Uninstall.exe" /uninstall /silent`.

Al primo avvio una breve **presentazione** (5 pagine: visualizzatore, convertitore, Griglia IA alla *Blade Runner*, Crea e Modifica con l'IA) mostra cosa fa CorbolImg; si riapre dal menu **⋯** → *Benvenuto...*, accanto a *Guida (wiki)*.

Dal menu **⋯**: lingua (italiano e inglese, segue quella di Windows; altre lingue si aggiungono con un file di testo, vedi [lang/README.md](lang/README.md)), **aggiornamenti** (*Controlla aggiornamenti* scarica l'installer dalle Releases e ne verifica lo SHA-256; il controllo automatico giornaliero è disattivato di default) e *Informazioni su CorbolImg*.

### Compilare dal sorgente
Non serve installare nulla: si usa il compilatore C# incluso in Windows (.NET Framework 4.x).

```bat
build.bat                      :: crea CorbolImg.exe
build-installer.bat            :: crea dist\CorbolImg-Setup-X.Y.Z.exe
build-installer.bat patch      :: incrementa la versione (1.0.0 -> 1.0.1) e crea l'installer
```

### Privacy

**Assistente IA e dati personali.** Verso i servizi in rete (Claude, Claude Code, OpenAI, Mistral...) nome del PC e dell'utente, email, telefoni, IBAN, codici fiscali e chiavi partono come segnaposti e tornano veri solo sul PC. Con **Stesse impostazioni in tutte le app Corbol** servizio, chiavi, modelli e dati personali sono in comune con le altre app (`%APPDATA%\Corbol\ai.txt`, chiavi cifrate); si possono scegliere anche da CorbolSuite, pulsante **Assistente IA**. L'interruttore **Memoria** è comune a tutte le app: per ora la memoria la usa CorbolPrompt.
CorbolImg non raccoglie dati e lavora solo sul tuo PC: le immagini non vengono mai inviate da nessuna parte. Le connessioni sono solo: il controllo degli aggiornamenti (`api.github.com`), quando lo chiedi o se attivi quello automatico; il download di Real-ESRGAN da GitHub, una volta e dopo la tua conferma; e, nella Griglia IA, le richieste all'**assistente** che hai scelto, che riceve il testo che scrivi e, se lo lasci attivo nelle impostazioni, la scacchiera ridotta (il miglioramento dei riquadri invece resta sul PC); allo stesso modo, nel pad **Crea**, l'assistente riceve il testo, la scena che sta disegnando e, se lo lasci attivo, l'immagine ridotta; il link della posizione GPS apre OpenStreetMap solo se ci clicchi. La dettatura (🎤) è quella di Windows: CorbolImg non accede al microfono, il riconoscimento vocale lo gestisce Windows secondo le sue impostazioni. I metadati (EXIF, posizione GPS...) **non** vengono copiati nei file convertiti.

---

## English

<p align="center"><img src="docs/viewer-en.png" alt="CorbolImg in English: a photo with the information panel" width="640"></p>

**CorbolImg** is a fast, lightweight image viewer for Windows 10/11 with a built-in converter. It opens JPEG, PNG, HEIC, WebP, AVIF, TIFF, animated GIF, RAW and more; it saves to PNG, JPEG, WebP, HEIC, TIFF, BMP, GIF, JPEG XR, ICO or PDF. Full documentation: [wiki (English)](https://github.com/corbolma/CorbolImg/wiki/English).

### Viewer
- **Open an image and browse the others** in the same folder with the ← → keys, the mouse side buttons or the arrows that appear at the sides of the window.
- **Zoom** with the mouse wheel (around the pointer), *Fit to window*, *Actual size*; drag to pan around large images; double-click to switch between fit and 100%.
- **Rotation**, **full screen** (F11) and **slideshow** (F5).
- **Information panel** (I): format, dimensions, file size, date taken, camera, exposure (aperture, shutter, ISO, focal length) and GPS location with a map link.
- **Animated GIFs** play, **transparency** is shown on a checkerboard, **phone photos are upright** according to their EXIF orientation.
- **Copy** (Ctrl+C) the image to paste it into another program, or the file into File Explorer; **Move to Recycle Bin** (Del).
- **Print** (Ctrl+P): the image shown, with unsaved rotations, centered on a page oriented like the image; at actual size if it fits, otherwise shrunk to fill the page. You choose the printer in the Windows dialog (also *Microsoft Print to PDF*).
- **Paste** (Ctrl+V) an image from the clipboard: files copied in File Explorer, or an image copied from another program (screenshot, browser, Paint...), which opens as a temporary PNG: to keep it use **Save as** (Ctrl+S), otherwise it is deleted after 7 days. It also works in the converter, to add it to the list; files converted from a pasted image go to *Pictures* unless you choose another folder.
- Nearby images are prepared in advance, so switching between them is instant.

### Converter
- **Save as** (Ctrl+S): saves the open image in another format, with the rotation applied.
- **Convert** (Ctrl+E): a window to convert **many images at once**: this one, all those in the folder, or files and folders dragged in. Adjustable quality (JPEG, JPEG XR, PDF), optional downscaling (maximum long side, width × height with or without locked aspect ratio, or percentage; images are never enlarged), destination folder of your choice. While you change format, quality or downscaling, the **Estimated** column shows how big each file will be and the bottom bar shows the **estimated total** against the current one (e.g. *≈ 711 KB, now 6.4 MB, −89%*): images are actually encoded in memory, so the estimate matches the result.
- Output formats: PNG, JPEG, TIFF, BMP, GIF, JPEG XR, **ICO** (icon from 16 to 256 px) and **PDF** (one page per image). **WebP** and **HEIC** appear if the matching encoder is installed on the PC.
- Transparency is kept in the formats that support it; in the others it becomes white. The original is never overwritten: if the file exists, `photo (1).png` is created, unless you choose otherwise.
- From File Explorer: select the images → right-click → **Send to → CorbolImg** opens the converter directly.

### AI grid
> **Like in *Blade Runner*.** Deckard at the Esper machine: *"Zoom into B3. Enhance. Track right. Enhance again. Stop. Give me a hard copy."* In the AI grid you can really do it, typing or dictating it to the assistant: the image is divided like a chessboard, you go into the tiles and AI rebuilds the details.

The **AI grid** button (**G** key) divides the image like a chessboard: columns A, B, C... and rows 1, 2, 3..., so every tile has a name (A1 is top left). Choose the number of columns and rows, click a tile and:
- **Enhance with AI**: enlarges it ×2, ×3 or ×4 with [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN), a neural network that reconstructs detail instead of blurring. Models *Photo*, *Drawings and graphics* and *Fast*. It runs **on your PC** on the graphics card (integrated Intel/AMD graphics with Vulkan drivers work too): images never leave the computer.
- **Save tile**: saves only that tile (the enhanced or edited version, if there is one), with a name like `photo_F3_x4.png`.
- **Subdivide tile** (double-click or Enter): the tile becomes a new chessboard to divide again, and so on, deeper and deeper (`photo_F3-B2_x4.png`). **Back** (Backspace) returns to the previous level.

**Assistant**: write what you want and it does it, driving Real-ESRGAN: *"enhance F3 and save it as JPEG"*, *"divide into 4×4 and zoom on B2"*, *"find the number plate and make it readable"*. It sees the chessboard (reduced, with labels), picks the tiles, enhances them, opens them, changes the grid and saves next to the original; the dialog panel shows what it did. Services: **Claude Code** (Claude subscription, no key: the default), **Claude** (Anthropic API, with key) or an **OpenAI-compatible** service with a model that can see images (OpenAI, OpenRouter, Ollama, LM Studio...), or the **local assistant**: Ministral 3 8B or Qwen3.5 9B with llama.cpp on the PC, free and with no data leaving the computer (downloaded once from the settings, about 6 GB, and it needs at least 16 GB of RAM; if CorbolPrompt already downloaded them, those are used). It is slower and less precise than Claude. Keys are encrypted with Windows DPAPI. Below the request, as in CorbolPrompt: **Dictate** (Windows voice typing, Win+H), **Recent** (the questions already asked, also with ↑/↓ in the box), **New chat** (the assistant forgets the conversation) and **Ask**, which becomes **Stop** while the assistant works; above the box *Writing… 12 s* appears, then *Working…* while the actions run.

**Commands**: the *Commands* link in the assistant panel (or typing **?**) lists what you can ask to zoom in and enhance a tile. You can also do it **like in *Blade Runner*** (1982), when Deckard explores a photo with the Esper machine by giving spoken orders: *"Zoom into B3. Enhance. Track right. Enhance again. Stop. Give me a hard copy."*, dictation included.

**Edits** (by asking the assistant): brightness, contrast, saturation, warmer or cooler colors, auto levels (dull or tinted photos), black and white, sepia, sharpness, noise reduction, blur, pixelate (to hide plates and faces), rotation or straightening by a few degrees, and flip. For example *"brighten B2 and add a little contrast"*, *"hide the plate in D4"*, *"straighten the horizon"*. They run on your PC with nothing to download, even on just part of a tile, and can be undone one at a time (*"undo the last edit of B2"*) or all together (*"put B2 back to the original"*). Edited tiles show an **E** mark on the board, are included when you save the whole image (photo_mod.png) and, if you make them inside an opened tile, they move to the parent tile when you go back. To edit the whole photo the assistant uses a 1×1 grid.

Real-ESRGAN is not included in the installer: on the first enhancement CorbolImg asks for permission and downloads it from the official GitHub release (~45 MB, once), verifies its SHA-256 and puts it in `%LOCALAPPDATA%\CorbolImg\realesrgan` (uninstalling removes it).

### Create with AI
The **Create** button (**Ctrl+N**, also from the right-click menu or the empty window) opens a pad to make an image **from scratch** by describing it to the assistant: *"a portrait poster with mountains at sunset and the title DOLOMITES"*, *"a logo for an ice cream shop, blue and white"*, *"a square greeting card that says Merry Christmas"*. Then you fix it in words: *"bigger sun"*, *"move the boat to the left"*, *"bold text with a shadow"*, *"undo the last change"*.
- The assistant does not output pixels: it **draws** by describing the scene (shapes, curves, gradients, transparency, blur, shadows and text in Windows fonts), which CorbolImg renders on your PC and sends back with every request, so it sees the result and fixes it. Good for posters, logos, icons, cards, covers, backgrounds and flat or layered illustrations; not for realistic photos.
- At the top: **New**, **Undo** and **Redo** (Ctrl+Z / Ctrl+Y; each assistant answer is undone in one step), **Canvas** size and ready-made **Sizes** (Full HD, stories, square post, A4 at 300 dpi, 4K...).
- **Save** as PNG, JPEG, WebP or **SVG** (vector: it scales up without losing quality). The assistant saves to the Pictures folder by itself if you ask.
- **AI grid**: saves the image and opens it in the AI grid, to enhance or retouch details.
- The last creation is picked up the next time you open it. Same assistant and settings as the AI grid, with the same buttons (Dictate, Recent, New chat, Ask) and commands (**?**).

### Edit with AI
Right-click an open image → **Edit with AI...** (**Ctrl+M**, also from the arrow next to *Create*): the photo opens in the Create pad and you edit it in words with the assistant.
- **Retouching**: brightness, contrast, warmer or cooler colors, auto levels, sharpening, noise reduction, black and white, sepia, straightening and pixelating an area (*"hide the plate"*).
- **On top of the photo**: titles, captions, arrows, circles, highlights, frames, rounded corners, shadows, watermarks (*"add the title Summer 2026 at the bottom"*, *"a red arrow on the bell tower"*).
- **Cropping** (*"crop it square"*) and a bigger canvas for borders and captions.
- The **original is not touched**: the copy is saved next to it, with a name like `photo (edited).jpg`. The assistant cannot change what the photo shows (remove a person, replace the sky) and can only use the photos you opened.

### Formats it reads
CorbolImg uses the Windows codecs: it reads BMP, PNG, JPEG, GIF, TIFF, ICO, JPEG XR and, with the free Microsoft Store extensions, also **HEIC/HEIF** (iPhone photos), **WebP**, **AVIF**, **JPEG XL** and camera **RAW** files (CR2, CR3, NEF, ARW, DNG, ORF, RW2...). If an image won't open, install the matching extension: *HEIF Image Extensions* (with *HEVC Video Extensions*), *WebP Image Extensions*, *AV1 Video Extension*, *Raw Image Extension*.

### Keys
| Key | Action | Key | Action |
|---|---|---|---|
| ← → · PgUp PgDn · Space | previous / next image | Ctrl+O | open |
| Home · End | first / last | Ctrl+S | save as |
| + − · wheel | zoom | Ctrl+E | convert |
| 0 · 1 | fit · actual size | Ctrl+C | copy |
| R · Shift+R | rotate right / left | Del | move to Recycle Bin |
| F11 · F · Esc | full screen | I | information |
| F5 | slideshow | Ctrl+W | close |
| G | AI grid | Ctrl+V | paste from the clipboard |
| Ctrl+N | create with AI | Ctrl+M | edit with AI |
| Ctrl+P | print | | |

### Installation
1. Download `CorbolImg-Setup-X.Y.Z.exe` from [Releases](https://github.com/corbolma/CorbolImg/releases/latest).
2. Run it. **No administrator rights needed**: it installs for the current user only.
3. If *"Windows protected your PC"* appears, click **More info → Run anyway** (the executable is not code-signed).
4. To open images with CorbolImg on double-click: at the end of setup answer **Yes** and choose CorbolImg in *Settings → Default apps* (Windows does not let programs do it themselves). You can also do it later from menu **⋯ → Set as default image viewer**, or right-click an image → *Open with* → *Choose another app* → CorbolImg → *Always*.

Silent install (for IT): `CorbolImg-Setup-X.Y.Z.exe /silent` · Uninstall: Settings → Apps, or `"%LOCALAPPDATA%\Programs\CorbolImg\Uninstall.exe" /uninstall /silent`.

On first start a short **welcome tour** (5 pages: viewer, converter, the *Blade Runner*-style AI grid, Create and Edit with AI) shows what CorbolImg does; reopen it from the **⋯** menu → *Welcome tour...*, next to *Guide (wiki)*.

From the **⋯** menu: language (English and Italian, following Windows; more languages can be added with a text file, see [lang/README.md](lang/README.md)), **updates** (*Check for updates* downloads the installer from Releases and verifies its SHA-256; the automatic daily check is off by default) and *About CorbolImg*.

### Building from source
Nothing to install: it uses the C# compiler that ships with Windows (.NET Framework 4.x).

```bat
build.bat                      :: builds CorbolImg.exe
build-installer.bat            :: builds dist\CorbolImg-Setup-X.Y.Z.exe
build-installer.bat patch      :: bumps the version (1.0.0 -> 1.0.1) and builds the installer
```

### Privacy

**AI assistant and personal data.** Towards online services (Claude, Claude Code, OpenAI, Mistral...) the PC and user name, emails, phone numbers, IBANs, tax codes and keys leave as placeholders and come back real only on this PC. With **Same settings in all Corbol apps** service, keys, models and personal data are shared with the other apps (`%APPDATA%\Corbol\ai.txt`, keys encrypted); they can also be chosen from CorbolSuite, **AI assistant** button. The **Memory** switch is shared by all the apps: for now the memory is used by CorbolPrompt.
CorbolImg collects no data and works only on your PC: images are never sent anywhere. The only connections are: the update check (`api.github.com`), when you ask for it or if you turn on the automatic one; the Real-ESRGAN download from GitHub, once and after you confirm; and, in the AI grid, the requests to the **assistant** you chose, which gets the text you write and, if you leave it on in the settings, the reduced chessboard (tile enhancement stays on your PC); likewise, in the **Create** pad, the assistant gets the text, the scene it is drawing and, if you leave it on, the reduced image; the GPS location link opens OpenStreetMap only if you click it. Dictation (🎤) is Windows' own: CorbolImg does not access the microphone, speech recognition is handled by Windows according to its settings. Metadata (EXIF, GPS location...) is **not** copied to converted files.

**Translations are welcome**: adding a language is just a text file, no coding required — see [lang/README.md](lang/README.md).

## App Corbol / Corbol apps
Le app Corbol installate sullo stesso PC lavorano insieme: si aprono l'una con l'altra file e testi e si mandano comandi ([come funziona](https://github.com/corbolma/CorbolImg/wiki/App-Corbol)).
The Corbol apps installed on the same PC work together: they open files and text in each other and exchange commands ([how it works](https://github.com/corbolma/CorbolImg/wiki/Corbol-apps)).

| App | Italiano | English |
|---|---|---|
| [CorbolIp](https://github.com/corbolma/CorbolIp) | Widget della rete: IP, DNS, velocità, Wi-Fi, VPN | Network widget: IP, DNS, speed, Wi-Fi, VPN |
| [CorbolMusic](https://github.com/corbolma/CorbolMusic) | Comporre musica con l'IA: spartito, ascolto, lezioni | Compose music with AI: score, playback, lessons |
| [CorbolPad](https://github.com/corbolma/CorbolPad) | Blocco note a schede, veloce anche con file grandi | Tabbed notepad, fast even with large files |
| [CorbolPrompt](https://github.com/corbolma/CorbolPrompt) | Terminale a schede con assistente IA e Lisp | Tabbed terminal with an AI assistant and Lisp |
| [CorbolSys](https://github.com/corbolma/CorbolSys) | Monitor del sistema: CPU, RAM, GPU, dischi, rete | System monitor: CPU, RAM, GPU, disks, network |

## License

[MIT](LICENSE) © 2026 Mauro Corboli

Third-party component, downloaded on first use and not bundled: [Real-ESRGAN ncnn-vulkan](https://github.com/xinntao/Real-ESRGAN) by Xintao Wang et al., BSD-3-Clause.
