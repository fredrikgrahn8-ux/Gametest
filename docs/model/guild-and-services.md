# Gillet och stadens tjänster på papper

Prövning av avsnitt 10.6 (gillet) och av avsnitt 10.1 och 10.3 (stadens tjänster) i
[spelkonceptet](../spelkoncept.md). Modellen är [gillesmodell.py](gillesmodell.py), utdata
[utdata-gille.txt](utdata-gille.txt). Den tar sina grundtal ur [ekonomimodellen](ekonomi-och-skala.md),
[penningmängden](penningmangd.md) och [strukturmodellen](strukturer-och-hantverk.md).

**Allt här vilar på antagna tal. Inget är en mätning.** Det finns inget spel att mäta på. Prövningen söker fel i
reglernas form: lägen som inte går att ta sig ur, regler som går att kringgå och frågor texten inte svarar på.
Där räkningen inte avgör något är det resonemang, steg för steg.

## Svaren

| Del | Fråga | Utslag |
|---|---|---|
| Gillet (10.6) | Håller reglerna vid 5 medlemmar och vid 200? | **Delvis** |
| Stadens tjänster (10.1, 10.3) | Bär tjänsterna sig i en liten spelarstad på 5–20 spelare? | **Delvis** |

## Grundtalen

Talen kommer ur de tidigare modellerna där inget annat sägs.

- Ett konto spelar 1,5 timmar om dygnet (ekonomimodellen: 9 timmar och 6 konton per samtidig spelare).
- En spelad timme eldar 12 celler, och omsättningen är 1,3 gånger det som eldas (ekonomimodellen, penningmängden).
  **Ett hushåll spenderar alltså omkring 23 celler om dygnet, på allt.**
- Ström på byns elnät kostar en tredjedel av kassetter (10.3). En klinik drar 15 celler om dygnet, en terminal,
  en verkstad och ett landningsfält 10 var (strukturmodellen).
- En NPC-aktör förbrukar 40 celler om dygnet (ekonomimodellen). Det är golvet för en expedits lön om NPC:n ska
  kunna leva på den (3.5, 8.5).
- En årscykel är 56 dygn (4.4, penningmängden).

---

# Del 1. Gillet (avsnitt 10.6)

## Utslag: Delvis

Vid fem medlemmar håller reglerna: avgiften är låg, boken är en verklig kontroll, och en andra behörig kan
stoppa ett stort uttag. Vid tvåhundra kringgås den branta avgiften helt genom att dela gillet i små gillen med
kontrakt emellan, och ingen regel begränsar hur många städer, noder eller skördarplatser ett gille eller ett
block av gillen håller. Tre saker saknar en regel som avgör utgången: vad som händer när ledaren försvinner,
vad ett stort uttag är, och vad det kostar att förklara fejd med ett gille av extra konton.

## Vad texten säger

- Ett gille är ett registrerat bolag med egen kassa, egna kontrakt och eget rykte. Det kan hålla charter och äga
  det gemensamma i sin stad (10.6).
- Minst tre medlemmar, inget tak. Avgiften betalas löpande, växer per medlem och växer brantare ju större
  gillet är (10.6).
- En karaktär är med i ett gille åt gången men tar kontrakt åt vem som helst (10.6).
- Befogenheter i stället för grader: kassan, teckna kontrakt, bygga, anta och utesluta, förklara belägring eller
  fejd, sätta angreppsfönstret. Gillet väljer självt om en ledare, ett råd eller en omröstning styr (10.6).
- Boken visar varje uttag, kontrakt och beslut med namn och tid för alla medlemmar (10.6).
- Stora uttag dröjer ett dygn och kan stoppas av en annan behörig. Den som tömt en kassa bär det i sitt rykte
  för alltid (10.6).
- Mellan gillen finns ingen alliansmekanik, bara kontrakt med pant: gemensamt försvar, fri passage, delad tull
  (10.6).
- Fejd förklaras hos fraktionen mot en pant. Under fejden griper inga patruller in mellan de två i korridor och
  charterland, och striden kostar inget rykte. I stad gäller friden (10.6).
- En stad styrs av det gille som håller chartret (10.3). En belägring kostar en pant som är en andel av stadens
  inkomst under en årscykel. Vinner försvararen får staden panten, och ingen ny belägring får förklaras på två
  veckor (10.4).
- Varje spelare har 2–3 skördare. Konceptet vet att en person kan ha flera konton (5).

## Fallen

### Fall 1. Ett gille på fem

Fem vänner registrerar ett gille. Två av dem har befogenheten över kassan.

1. Avgiften är liten. Modellen sätter den till 1 % av vad en medlem spenderar, och resten av tabell D är räknad
   från det.
2. En av de två tar ut hela kassan. Uttaget dröjer ett dygn.
3. Den andra loggar in under dygnet i 30–80 % av fallen, beroende på hur ofta hen spelar (tabell E). Då stoppar
   hen uttaget, om hen får veta att det ligger där.
4. Stoppas det inte står det i boken, och den som tog bär det i sitt rykte.

Reglerna gör det de ska. Svagheten är att en enda annan behörig är en svag vakt: hälften av gångerna är hen
inte inne under dygnet.

### Fall 2. Ett gille på tvåhundra: avgiften

Avgiften per medlem, som andel av vad medlemmen spenderar (tabell D). k säger hur brant avgiften växer.

| k | 3 medlemmar | 5 | 20 | 50 | 200 |
|---|---|---|---|---|---|
| 1,0 (rak) | 1,0 % | 1,0 % | 1,0 % | 1,0 % | 1,0 % |
| 1,5 | 0,8 % | 1,0 % | 2,0 % | 3,2 % | 6,3 % |
| 2,0 | 0,6 % | 1,0 % | 4,0 % | 10,0 % | 40,0 % |

Samma tvåhundra spelare, organiserade på fyra sätt. Avgift i celler om dygnet:

| k | Ett gille på 200 | Tio på 20 | Fyrtio på 5 | Femtio på 4 |
|---|---|---|---|---|
| 1,5 | 296 | 94 | 47 | 42 |
| 2,0 | 1 872 | 187 | 47 | 37 |

- **Att dela sig lönar sig alltid när avgiften är brant.** Fyrtio gillen på fem betalar en sjättedel till en
  fyrtiondel av vad ett gille på tvåhundra betalar.
- Delningen kostar nästan inget. Kontrakt med pant ger gemensamt försvar, fri passage och delad tull (10.6). Det
  är allt ett stort gille behöver.
- **En stad behöver inte hållas av ett stort gille.** Staden kräver 25 hushåll (10.3), men hushållen behöver
  inte vara med i gillet. Ett gille på tre kan hålla chartret och ha tvåhundra försvarare under kontrakt.
- Den branta avgiften bromsar alltså inte storleken. Den bestämmer bara vilken form ett stort block har: många
  små gillen.

### Fall 3. Ett gille på tvåhundra: boken och märket

- **Boken.** Alla medlemmar läser alla kontrakt (10.6). Vid fem medlemmar känner alla varandra. Vid tvåhundra
  finns en spion med nästan säkerhet, och hen läser varje konvojkontrakt, varje uttag och varje beslut. Det som
  är en kontroll vid fem är en läcka vid tvåhundra.
- **Märket.** Det en medlem gör under gillets märke räknas på gillets rykte (10.6). Ett rivaliserande gille kan
  låta ett extra konto gå med, bryta kontrakt under märket och sänka gillets rykte hos fraktionerna. Uteslutning
  kommer efteråt. Vid fem är det svårt att komma in. Vid tvåhundra är det lätt.

### Fall 4. Monopol: navstad, tull och råvara

**Navstaden.** Inget tak finns för hur många städer ett gille håller (10.6 säger inget). En spelarstad som vuxit
sig stor nog och har charter blir navstad med egen tullstation (4.5). Den som håller den enda staden i en region
bestämmer arrende och tull där (10.3, Styret). Texten sätter ingen gräns för hur fort eller hur mycket rådet får
höja arrendet. Ett obetalt arrende stoppar strukturen, och efter en frist packas den ned (10.3). Med texten som
den står kan ett gille som erövrat en stad tvinga ut invånarna med arrendet, fast "deras privata lokaler och lager är deras
egna" (10.4).

**Belägringen gör små städer billiga.** Panten är en andel av den belägrade stadens inkomst (10.4). Tabell F
visar panten som dygn av vad angriparens medlemmar spenderar, i det värsta fallet för angriparen: hela
årsinkomsten, och all inkomst från invånarna.

| Stadens hushåll | Angripare | Om 10 % av invånarnas pengar är stadens inkomst | Om alla är det |
|---|---|---|---|
| 25 | 20 | 7 dygn | 70 dygn |
| 25 | 200 | 0,7 dygn | 7 dygn |
| 100 | 20 | 28 dygn | 280 dygn |
| 100 | 200 | 2,8 dygn | 28 dygn |

- För ett gille på tvåhundra kostar panten för en stad på 25 mindre än vad medlemmarna spenderar på ett dygn, om
  stadens inkomst är en tiondel av invånarnas pengar. Även om panten vore hela årsinkomsten är den högst en vecka.
  Den förverkas bara om angriparen förlorar, och med tvåhundra mot tjugofem förlorar angriparen sällan.
- Tvåveckorsspärren gäller bara om försvararen vinner (10.4). Ett stort gille kan ta liten stad efter liten
  stad.
- Panten skrämmer alltså små angripare från stora städer, men inte stora angripare från små. Det är tvärtom mot
  vad en skyddsregel bör göra.

**Tullen.** Tullen begränsas av att det finns andra vägar: vildmarken fortsätter i timmar och är fri att bygga på
(4.5), och Sundgillet bygger vägar runt murarna (11.4, 9.2). Men NPC-åkare levererar till en spelarstads port
bara om den har Meridian-charter (10.2). Ett gille som håller alla charterstäder i en region håller alla platser
där NPC-leveranser kommer fram. Ingen regel hindrar det.

**Råvaran.** Skördartaket är 2–3 per spelare (5). Det begränsar en person, inte ett gille. Tabell G:

| Platser av ett knappt slag | Medlemmar som räcker till alla |
|---|---|
| Ekonomimodellens 150 platser för högrena isotoper | 50–75 |
| Ett område med 20 rika fickor | 7–10 |

Om spelare får bygga på de högrena isotopernas platser kan ett gille på femtio–sjuttiofem hålla alla, och därmed
råvaran bakom Meridians sigill (8.2). Konceptet säger inte vem som får bygga där. Kolvaktarna bevakar sådana
ådror (12.4), men inte alla.

### Fall 5. Ett gille av extra konton

En person har tre konton. Det räcker till ett gille (10.6: minst tre).

1. Gillet har egen kassa, eget rykte, kan teckna kontrakt med pant och förklara fejd.
2. Ryktet är engångs. Bryter gillet ett kontrakt förlorar det panten och sitt rykte (10.6). Personen registrerar
   ett nytt gille mot avgiften.
3. **Fejden är det farliga.** Gillet förklarar fejd mot ett gille på tvåhundra. Under fejden griper inga
   patruller in mellan dem i korridor och charterland (10.6). Personen kan nu angripa det stora gillets åkare på
   lederna utan att patrullen kommer, och utan rykteskostnad. Det kostar en pant och en avgift. Texten säger inte
   om målet måste gå med på fejden, hur lång den är eller hur stor panten är.
4. Omvänt: ett stort gille kan förklara fejd mot ett litet, gång på gång. Texten sätter ingen spärr mellan
   fejder.
5. Fem hushåll av en persons fem konton är en by. Strukturprövningen pekade på det (fynd 2). Beslutet blev att
   ett hushåll är en bostad som ägaren besökt den senaste månaden (10.3). Det stoppar inte en person med fem
   konton.

### Fall 6. Ledaren försvinner

Ett gille på tjugo styrs av en ledare som har alla befogenheter. Ledaren slutar spela.

1. Ingen annan har kassan. Kassan är låst.
2. Ingen kan teckna kontrakt, anta medlemmar eller förklara något. Angreppsfönstret står kvar där det står.
3. Texten nämner ingen befogenhet att dela ut befogenheter. Ingen regel säger att medlemmarna kan ta över.
4. Avgiften betalas löpande (10.6). Om den dras ur kassan går kassan till slut tom. Texten säger inte vad som
   händer med ett gille som inte betalar, eller med chartret och staden det håller.
5. Medlemmarna kan lämna och behålla sitt. Det gemensamma stannar hos gillet (10.6). Staden blir kvar hos ett
   gille som ingen styr.

Det strider mot andan i 3.6 ("Du förlorar aldrig något för att du inte loggade in"): här förlorar de andra på
att en person inte loggar in. Utvägar finns i texten bara om den tomma kassan räknas som konkurs, med auktion
(8.3), eller om någon belägrar staden.

### Fall 7. Stöld ur kassan

Tre vägar runt dygnets fördröjning, som texten inte stänger:

1. **Många små uttag.** "Stora uttag dröjer" (10.6). Texten säger inte om "stort" gäller varje uttag eller
   summan under ett dygn. Gäller det varje uttag töms kassan i små steg utan fördröjning.
2. **Uteslut först.** Den som har både kassan och rätten att utesluta utesluter de andra behöriga och tar sedan
   ut allt. Ingen finns kvar som kan stoppa. Texten säger inte om uteslutning dröjer.
3. **Bygget.** Den som har befogenheten att bygga kan kanske packa ned det gemensamma och sälja det. Texten säger
   inte om befogenheten omfattar det.

Ryktet "för alltid" (10.6) skrämmer den som bryr sig om sin karaktär. Det skrämmer inte ett extra konto som
byggt förtroende för att stjäla en gång.

## Vad texten lämnar osagt om gillet

1. Hur avgiften växer, i tal, och vad som händer när den inte betalas (10.6).
2. Vem som får dela ut och ta tillbaka befogenheter, och vad som händer när den som har dem inte loggar in
   (10.6).
3. Vad ett stort uttag är, om uteslutning dröjer och om befogenheten att bygga omfattar att packa ned det
   gemensamma (10.6).
4. Om ett gille får hålla flera städer, och om ett block av gillen räknas som ett (10.6, 10.3).
5. Om fejd kräver målets samtycke, hur lång den är, hur stor panten är och om fejder får följa på varandra
   (10.6).
6. Vem som får bygga på platser för högrena isotoper (8.2, 12.4).
7. Om rådet får höja arrende och tull hur mycket och hur fort som helst (10.3).
8. Om boken visar allt för alla medlemmar, också kontraktens rutter och tider (10.6).

## Förslag om gillet

| # | Fråga | Alternativ | Vad det kostar |
|---|---|---|---|
| G1 | Den branta avgiften kringgås genom delning | **a)** Gör avgiften rak per medlem och säg öppet att storleken inte bromsas av avgiften. Bromsa i stället det som hålls (G2). | Inget bromsar storleken som sådan. Regeln blir ärlig. |
| | | **b)** Räkna in medlemmarna i gillen man har försvarskontrakt med när avgiften räknas. | Gör kontrakt dyrare, fast 10.6 vill att allt går genom kontrakt. Svårt att förklara. |
| | | **c)** Låt avgiften växa med det gillet håller (städer, charter, noder), inte med medlemmarna. | Ett litet gille med en stad betalar som ett stort med en stad. |
| G2 | Inget tak för städer och tull | **a)** Ett charter per gille. | Ett block av gillen kan fortfarande hålla många, men varje stad har en egen kassa och bok som syns. |
| | | **b)** Chartrets skatt (13, punkt 2) växer med hur många städer gillet och dess kontraktsparter håller. | Meridian måste kunna se kontrakten. Mer att räkna. |
| | | **c)** Låt det vara och lita på geografin (4.5) och smugglingen (9.2). | Risken att ett block håller alla navstäder i en värld står kvar. |
| G3 | Panten gör små städer billiga | **a)** Panten växer med angriparens storlek. | Små gillen belägrar billigt, stora dyrt. Kräver en regel för block av gillen (G1). |
| | | **b)** Panten är en andel av stadens bokförda värde (8.3), med ett golv. | Ett fattigt gille kan inte belägra alls. |
| | | **c)** Tvåveckorsspärren gäller också när angriparen vinner, för angriparen: ett gille får inte förklara ny belägring på två veckor efter en seger. | Bromsar takten, inte storleken. |
| G4 | Ledaren försvinner | **a)** En befogenhet som inte använts på en årstid går till gillets omröstning. | Ett gille som valt ledarstyre är inte helt ledarstyrt. |
| | | **b)** Varje befogenhet måste finnas hos minst två. | Ett gille på tre måste lita på två. |
| | | **c)** En majoritet av medlemmarna kan alltid dela om befogenheterna. | En majoritet kan göra kupp mot ledaren. |
| G5 | Stöld i små steg och genom uteslutning | **a)** "Stort" räknas som summan under ett rullande dygn, och uteslutning av en behörig dröjer lika länge. | Gillets vanliga utgifter går långsammare. |
| | | **b)** Två nycklar: uttag över en dygnsgräns kräver en andra behörigs ja. | Med en frånvarande andra nyckel står kassan still (G4). |
| | | **c)** Låt det vara. Stöld är en del av spelet, och boken visar vem. | Extra konton stjäl utan kostnad. |
| G6 | Fejd från ett gille av extra konton | **a)** Fejd kräver att målet går med på den. | Fejd blir en duell, och den som vill tvinga fram strid måste belägra. |
| | | **b)** Panten växer med målets storlek, och den förverkas om det förklarande gillet upplöses under fejden. | Ett litet gille kan sällan förklara fejd mot ett stort. |
| | | **c)** Bara gillen som funnits en årscykel och har ett rykte får förklara fejd, och en spärr gäller mellan fejder mot samma mål. | Nya gillen kan inte fejda. |
| G7 | Boken och märket vid tvåhundra | **a)** Boken visar uttag för alla, men kontrakt bara för dem som får teckna kontrakt. | Mindre insyn. Stöld blir svårare att se för vanliga medlemmar. |
| | | **b)** Det en ny medlem gör under märket räknas på gillet först efter en årstid. | En infiltratör hinner mindre, men gillet kan dölja nya medlemmars brott en tid. |
| | | **c)** Låt det vara: spionage är redan ett brott i spelet (3.3). | Stora gillen har inga hemligheter. |

---

# Del 2. Stadens tjänster (avsnitt 10.1 och 10.3)

## Utslag: Delvis

Tjänster som en spelare sköter själv bär sig redan i en by på fem hushåll, eftersom strömmen på elnätet kostar
nästan inget. Tjänster som ska vara öppna dygnet runt med en NPC-expedit kräver med modellens tal 10–38
hushåll för en klinik och 37–150 för alla fyra tjänster, alltså en stor stad eller en stad med pengar utifrån.
Inget läge är för alltid, men en liten stad kommer inte ur ett läge med lönekostnader och tom kassa av egen
kraft, och en stad nära tröskeln fem eller tjugofem hushåll tappar sin status med en enda månads frånvaro.

## Vad texten säger att en stad erbjuder och kostar

**Erbjuder.**

- En by (minst fem hushåll, elnät med kraftverk, bystämma) ger elnät i stället för kassetter, neural terminal,
  klinik, torg med butiker, NPC-inflyttning och en punkt på kartan (10.3).
- En stad (minst 25 hushåll, mur, kontrollkärna, charter eller frihetsbrev) ger skyddszon med tvåfasskydd, tull,
  marknad, landningsfält, skyddade skördarzoner och NPC-leveranser till porten (10.3, 10.2).
- Tjänsterna med kunder är kirurgen, klinikläkaren, cantinavärden och mäklaren (10.1). "Vart och ett är en lokal
  som en spelare driver" (10.1).
- Butik, cantina, klinik, neural terminal och landningsplatta är öppna dygnet runt med NPC-expedit (10.3).
- Den som dör rekonstrueras vid sin registrerade klinik (7.6). Chip byts bara vid en fast neural terminal i en
  klinik, en verkstad eller en spelarstad (7.1).

**Inkomster.** En stad har fyra: hyra och marknadsavgift, tull, arrenden i charterlandet och betalning för
klinik, neural terminal, verkstad och landningsfält (10.3).

**Kostnader.**

- Det gemensamma står på platsens egna tomträtter, och de blir fler med fler hushåll (10.3).
- Kraftverket slits i takt med lasten och drar delar, och ett bränslekraftverk drar bränsle (10.3).
- NPC-invånare kan anställas mot lön, och "en by som inte kan föda och avlöna sina invånare tappar dem" (10.3).
- Meridian-charter kostar "hög skatt" (13, punkt 2). Gillet som håller chartret betalar sin avgift (10.6).
- Samtidigt säger 10.4: "Staden förbrukar inget av sig själv."

## Fallen

### Vad tjänsterna kostar mot vad invånarna kan betala

Fast kostnad om dygnet (tabell A1):

| Tjänst | Ström på elnätet | Med en NPC-expedit (lön 40) |
|---|---|---|
| Klinik | 5 | 45 |
| Neural terminal, verkstad, landningsfält | 3 var | 43 var |
| Alla fyra | 15 | 175 |

Hushåll som behövs för att bära kostnaden av egna pengar, om invånarna lägger en viss andel av allt de spenderar på
stadens tjänster (tabell A2). Besökare och tull är inte med.

| | 5 % | 10 % | 20 % |
|---|---|---|---|
| Klinik utan expedit | 4 | 2 | 1 |
| Alla fyra utan expedit | 13 | 6 | 3 |
| Klinik med expedit, lön 20 | 21 | 11 | 5 |
| Klinik med expedit, lön 40 | 38 | 19 | 10 |
| Alla fyra med expedit, lön 40 | 150 | 75 | 37 |
| Alla fyra med expedit, lön 80 | 286 | 143 | 72 |

- **Det är expediten som kostar, inte strömmen.** Utan expedit bär en by på fem sina tjänster. Med expedit
  behöver en klinik ensam 10–38 hushåll vid lönen 40. Fem räcker bara om lönen halveras och invånarna lägger
  en femtedel av allt de spenderar på stadens tjänster.
- Tabell A3 visar samma sak från andra hållet. Med 10 % till tjänsterna kan en stad på 25 betala varje expedit
  11 celler om dygnet. Det är en fjärdedel av vad en NPC förbrukar. Först vid omkring 75 hushåll räcker det till
  40.
- **NPC-invånare räddar inte kalkylen.** En NPC förbrukar mer om dygnet (40 celler) än ett hushåll spenderar
  (23), men om
  staden betalar lönen är det stadens egna pengar som kommer tillbaka. Bara NPC:er med inkomst utifrån, som
  NPC-handlare (10.3), tillför något.
- **Pengar utifrån avgör.** En stad på en led med genomfart har tull och besökare. En stad långt ute har bara
  sina invånare.

### Fall: en by på åtta hushåll

1. Åtta hushåll spenderar omkring 190 celler om dygnet på allt.
2. Byn har klinik och neural terminal (10.3). Med expedit kostar de omkring 88 celler om dygnet. Det är nästan
   hälften av allt byn spenderar.
3. Utan expedit kostar de omkring 8. Det bär sig.
4. Men utan expedit är tjänsten öppen bara när den som sköter den är inne. Med en läkare som spelar 1,5 timmar i
   ett kvällsfönster på fem timmar är kliniken öppen när kunden kommer tre gånger av tio (tabell B).

| De som sköter tjänsten | Spelar 1,5 tim | Spelar 3 tim |
|---|---|---|
| 1 | 30 % | 60 % |
| 3 | 66 % | 94 % |
| 10 | 97 % | 100 % |

5. Två av stadens fyra betalda tjänster konkurrerar med det invånarna själva kan äga. Varje verkstad har en fast
   neural terminal (7.1), och en verkstad tar två tomträtter (10.3). Den som har egen verkstad byter chip
   gratis. Kvar som kunder är de som inte har det.
6. Megastadens kliniker är öppna dygnet runt med NPC-expedit (10.1). Den som bor i en liten by åker dit.

### Fall: en stad på 25 hushåll

1. 25 hushåll spenderar omkring 585 celler om dygnet. Med 10 % till tjänster är det 58.
2. Alla fyra tjänster med expedit kostar 175. Det räcker inte till en tredjedel.
3. De andra tre inkomsterna (10.3) får bära resten: hyra och marknadsavgift, tull och arrende. Tull och arrende
   kommer från trafik och omland, alltså från läget.
4. Staden betalar också chartrets skatt (13) och gillets avgift (10.6).
5. En stad på 25 med expedit i varje tjänst är alltså en stad på en led med genomfart. En stad långt ute bär det
   inte.

### Trösklarna fem och tjugofem

En bostad räknas som hushåll om ägaren varit där den senaste månaden (10.3). Tabell C visar sannolikheten att en
plats ligger kvar på tröskeln en viss månad, om varje hushåll med en viss sannolikhet inte kommer dit på en
månad. Ett uppehåll på en månad är vanligt i ett spel som lovar att ingen förlorar på att vara borta (3.6).

| Hushåll | Tröskel | 5 % borta | 10 % borta | 20 % borta |
|---|---|---|---|---|
| 5 | 5 | 77 % | 59 % | 33 % |
| 7 | 5 | 100 % | 97 % | 85 % |
| 25 | 25 | 28 % | 7 % | 0 % |
| 27 | 25 | 85 % | 48 % | 7 % |
| 30 | 25 | 100 % | 93 % | 43 % |

- En stad på 25–27 hushåll ligger under tröskeln mer än varannan månad, om var tionde är borta en månad.
- För att ligga kvar elva månader av tolv behövs 6–8 hushåll för en by och 28–35 för en stad.
- **Texten säger inte vad som händer under tröskeln.** Ingen utnämner en by, och en plats är det som står på den
  (10.3). Om staden är en by igen när den har 24 hushåll, försvinner skyddszonen, tullen, chartret och
  NPC-leveranserna? Och tomträtterna för det gemensamma blir färre när hushållen blir färre (10.3). Vad händer
  med en mur eller en klinik som inte längre ryms?

### Finns ett läge en liten stad inte kommer ur?

**Inget läge är för alltid.** Ingenting förstörs av frånvaro (3.4, 3.6, 10.3). En struktur som stannar packas
ned och kan ställas upp igen (10.3). Medlemmarna kan alltid skjuta till egna pengar.

**Men ett läge går inte att ta sig ur av egen inkomst.** Det är samma olikhet som megastaden hade (ekonomi och
skala, fynd 4): en stad kommer tillbaka av egen kraft bara om inkomster som inte beror på kunderna täcker de
fasta kostnaderna. Steg för steg, för en by på åtta med expedit i klinik och terminal:

1. En blockad (10.4) eller en stilla sommarmånad stoppar inkomsten.
2. Lönerna löper. Kassan tar slut.
3. Expediterna och NPC-invånarna går (10.3).
4. Kliniken och terminalen är stängda. Invånarna åker till megastaden (10.1).
5. Någon slutar besöka sin bostad. Byn faller under fem hushåll (tabell C).
6. Elnätet och det gemensamma står på platsens tomträtter, som nu är färre (10.3). Texten säger inte vad som
   händer.

Ut kommer byn bara med pengar utifrån: medlemmarnas sparade celler, en kontraktspart eller ett stort gille. Det
gör små städer beroende av en beskyddare, och det knyter an till del 1: ett stort gille som betalar en liten
stads löner äger den i praktiken utan belägring.

Konceptet säger själv samma sak om början: "En stad utan omland har inget att leva av, och en gård utan stad har
ingen som kommer" (10.3). Det gäller också en stad som krymper.

## Vad texten lämnar osagt om tjänsterna

1. **Vem som utför tjänsten när spelaren inte är inne.** 10.1 säger att en spelare driver varje tjänst. 10.3
   säger att klinik och terminal är öppna dygnet runt med NPC-expedit. Kan en NPC operera in chip?
2. **Vem som får betalningen.** Kliniken är gemensam och står på platsens tomträtter (10.3), och betalningen är
   stadens inkomst (10.3). Men en spelare driver den (10.1). Vad får spelaren?
3. **Vad en expedit kostar** (10.3, 8.5). 8.5 säger bara att NPC-arbetskraft är billig i en gles värld och en
   bristvara i en trång.
4. **Om staden förbrukar något av sig själv.** 10.4 säger nej. Löner till NPC-invånare (10.3) och chartrets skatt
   (13) är löpande kostnader.
5. **Vad som händer under tröskeln fem eller tjugofem**, och med det gemensamma när platsens tomträtter blir färre
   (10.3).
6. **Vilken zon en by ligger i.** Zonerna är stad, korridor, charterland och fri mark (3.3). Charterland är
   skyddszonen kring spelarstäder. En by är ingen stad, så den ligger på fri mark, där det enligt 10.3 inte finns
   något arrende. Men bystämman bestämmer arrende och tull (10.3, Styret), och tull är något bara staden ger
   (10.3, tabellen).
7. **Vem som tar arrende i charterland.** Tabellen över tomt säger Meridian (10.3, också 5). Listan över stadens
   inkomster säger staden (10.3).
8. **Om rekonstruktionen vid kliniken kostar något** (7.6). Den är den enda tjänst varje invånare säkert behöver.
9. **Vem som kalibrerar chip.** 7.6 säger en verkstad. 10.1 säger kirurgen och klinikläkaren.

## Förslag om tjänsterna

| # | Fråga | Alternativ | Vad det kostar |
|---|---|---|---|
| T1 | Vem utför tjänsten när spelaren är borta | **a)** NPC-expediten utför den dygnet runt, mot lön. | Bara stora städer och städer med genomfart har råd (tabell A2). Små byar har tjänster bara i namnet. |
| | | **b)** Tjänsten är öppen bara när spelaren är inne. Expediten säljer bara varor. | En by med en läkare har öppet tre gånger av tio. Kunderna åker till megastaden. |
| | | **c)** Kunden lägger en beställning, och spelaren utför den nästa gång hen är inne, som ett kontrakt. | Kunden väntar. Passar 3.6 och kontraktssystemet, men inte den som behöver ett chip nu. |
| T2 | Expeditens lön | **a)** Lönen följer tätheten (8.5): några celler om dygnet i en gles värld, så att en by kan ha en. | NPC:n måste leva på mindre än den förbrukar. Det kräver en förklaring enligt källor och slut (3.5). |
| | | **b)** En expedit sköter alla tjänster i ett hus eller på ett torg. | Färre NPC-jobb. Tjänsterna måste stå tillsammans. |
| | | **c)** Lönen står kvar. Tjänster dygnet runt är något stora städer har. | Den lilla byn är en plats för boende och elnät, inte för tjänster. Det bör stå i 10.3. |
| T3 | Trösklarna | **a)** Statusen faller först efter en hel årstid under tröskeln och kommer tillbaka direkt. | En stad som dör hänger kvar en årstid. |
| | | **b)** Ett hushåll räknas om ägaren varit där de senaste tre månaderna. | Övergivna bostäder räknas längre, också för den med flera konton. |
| | | **c)** Statusen faller aldrig av sig själv. Det som kräver tröskeln (nya gemensamma strukturer) kan bara inte byggas under den. | En död stad behåller mark och charter. Det kräver en annan väg ut, till exempel konkurs (8.3). |
| T4 | Det gemensamma när tomträtterna blir färre | **a)** Det står kvar men stannar, som vid obetalt arrende (10.3). | Staden kan starta igen när hushållen kommer tillbaka. |
| | | **b)** Det packas ned efter en frist och kan lösas ut (10.3). | Att komma tillbaka kostar avgiften och ett nytt bygge. |
| | | **c)** Det gemensamma räknas inte mot tomträtter alls, bara mot kraftverkets ström. | Tomträtterna slutar begränsa hur mycket en by bygger gemensamt. |
| T5 | Stadens fasta kostnader | **a)** Skriv i 10.4 att lönerna är den enda fasta kostnaden, och att en stad utan anställda inte förbrukar något. | Ärligt. Blockaden tömmer då städer med anställda. |
| | | **b)** Löner betalas bara när tjänsten används, som ett arvode per kund. | Expediten blir billig i en liten by och dyr i en stor. NPC:n har en ojämn inkomst. |
| | | **c)** Megastadens lösning: en grundinkomst som täcker de fasta kostnaderna, till exempel kraftverkets laddning av osigillerade celler (8.2). | Varje by med ett kraftverk har en egen penningkälla. Penningmängden måste räknas om. |

---

## Antaganden

Talen är satta för prövningen. Där det går visar tabellerna ett antagande vid halva och dubbla värdet.
Slutsatserna gäller mittvärdena, och där ett ytterläge ändrar dem står det vid tabellen.

| Antagande | Värde | Varifrån |
|---|---|---|
| Spelade timmar per hushåll och dygn | 1,5 | Ekonomimodellen |
| Spenderande per spelad timme | 15,6 celler | 12 celler eldas, omsättning 1,3 (ekonomimodellen, penningmängden) |
| Ström per tjänst | 10–15 celler om dygnet | Strukturmodellen |
| Nätström | En tredjedel av kassetter | Konceptet 10.3 |
| Expeditens lön | 20, 40, 80 celler om dygnet | 40 är vad en NPC-aktör förbrukar (ekonomimodellen) |
| Andel av spenderandet till stadens tjänster | 5, 10, 20 % | Mitt |
| Kvällsfönster för de flesta spelare | 5 timmar | Mitt |
| Sannolikhet att ett hushåll är borta en hel månad | 5, 10, 20 % | Mitt |
| Sannolikhet att en behörig loggar in ett visst dygn | 30, 50, 80 % | Mitt |
| Gillets avgift | a · n^k, k = 1, 1,5, 2; en medlem i ett gille på fem betalar 1 % | Mitt |
| Platser för högrena isotoper | 150 | Ekonomimodellen |

## Begränsningar

- Modellen räknar inte priser per tjänst. Den räknar vad tjänsterna kostar mot vad invånarna kan lägga på dem.
- Tull, besökare och arrende är inte räknade, eftersom de beror på läget. En stad på en led kan ha mycket.
- Utfallet av en strid mellan tvåhundra och tjugofem är inte räknat. Det är antaget att de många vinner.
- Hur ofta spelare dör och behöver kliniken är inte räknat. Ingen tidigare modell har ett tal för det.
- Gårdar, NPC-handlare, cantinan och mäklaren är inte prövade.
