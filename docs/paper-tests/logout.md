# Prövning på papper: utloggningen

Regeln om utloggning i [spelkonceptets](../spelkoncept.md) avsnitt 3.4 prövad mot sex fall. Avsnitt 15 räknar
den som inte prövad. Frågan är två: kan en spelare logga ut för att slippa en förlust som reglerna menar att
hen ska riskera, och straffas en ärlig spelare för en tappad anslutning?

**Det här är resonemang, inte en mätning.** Ingenting är spelat eller simulerat. Bara regler som står i
konceptet är använda, och varje påstående om texten har sitt avsnittsnummer. Där ett steg krävde något som inte
står där är det märkt **[lucka]**.

## Dom

**Delvis.**

Grundtanken håller: en tappad anslutning räknas som en utloggning, så det lönar sig inte att dra ur sladden,
och den som loggar ut i lugn och ro förlorar ingenting. Men texten säger inte vad som händer när de fem
minuterna tar slut med ett fordon som redan är utslaget, och läst ordagrant gör det att den som loggar ut mitt
i en förlorad strid förlorar mindre än den som stannar. Därtill gör utloggningen en spelare helt osynlig och
låter hen komma tillbaka på samma plats, vilket kringgår signaturregeln (3.1) vid bakhåll och belägring.

## Regeln som den står

- **3.4, Utloggning:** "Utanför stad försvinner karaktären, och fordonet hen sitter i, efter trettio sekunder
  i stillhet. Har någon låst hen, eller har hen stridit eller forcerat de senaste minuterna, står allt kvar i
  fem minuter och kan slås ut och tömmas. En tappad anslutning räknas likadant. Spelaren kommer tillbaka på
  samma plats. Ingen undkommer ett rån genom att logga ut, och ingen förlorar något på att logga ut i lugn och
  ro."
- **3.6:** "Du förlorar aldrig något för att du inte loggade in."
- **3.7:** att markera är att låsa. Låset har en kvalitet från 0 till 100 %. Hjälmen varnar först vid omkring
  50 % (enkel) eller 30 % (sensorhjälm).
- **7.6:** en utslagen spelare har tre minuter att räddas eller själv sända nödsignal. Död ger klinik, 10 %
  slitage på chippen, och ryggsäck, verktyg och datakärnor blir liggande.
- **8.7:** ett strömlöst eller utslaget fordon på fri mark sänder bärgningssignal efter 48 timmar.
- **16.3:** ankaret är en sak i världen. En spelare som kopplar ned är kvar som ankare så länge kroppen finns i
  världen (3.4 och 7.6). Ett utslaget fordon är kvar som ankare så länge vraket står.
- **16.9:** en cellserver som faller ersätts, och spelarna tappar några sekunder. **16.10:** vid ett
  annonserat stopp loggas spelarna ut enligt 3.4.

Ord som används nedan:

- **Stridsutloggning:** att logga ut mitt i en strid man håller på att förlora, för att rädda det man bär.
- **Utloggningsbakhåll:** att logga ut på en plats och logga in där senare. Emellan syns man inte alls,
  eftersom servern bara skickar det en klient kan uppfatta (16.4).
- **Fem-minutersläget / trettio-sekundersläget:** de två utfallen i 3.4.

---

## Fall 1: Ensam till fots i vildmarken

**Vad texten säger.** Hen står still i trettio sekunder och försvinner (3.4). Har någon låst hen, eller har hen
stridit eller forcerat, står kroppen kvar i fem minuter och kan slås ut och tömmas (3.4). Hen kommer tillbaka på
samma plats.

**Vad texten inte säger.**

- Vilket lås som räknas **[lucka]**. Att markera är att låsa (3.7), så varje markering är ett lås från 0 %.
  Räknas ett lås på 5 % från två kilometer?
- Hur många "de senaste minuterna" är **[lucka]**.
- Om ett lås från en NPC räknas, till exempel från en flock (12.4) **[lucka]**.
- Om ett lås som byggs *under* de trettio sekunderna byter till fem minuter **[lucka]**.
- Vad som händer med en kropp som slås ut under de fem minuterna **[lucka]**. Den kan inte själv sända
  nödsignal (7.6). Dör den efter tre minuter? Kommer spelaren då tillbaka på kliniken med 10 % slitage, eller
  "på samma plats" (3.4)? Försvinner en utslagen kropp efter fem minuter med ryggsäcken kvar på sig?

**Den som vill fuska.** Hen ser en signatur på sina sensorer (3.1) innan någon har markerat hen. Hen stannar och
loggar ut. Efter trettio sekunder är hen borta med allt hen bär. Det fungerar mot varje rånare som inte har
hunnit markera. Det är inte fusk i textens mening, men det betyder att den som ser fienden först alltid kan
lämna spelet i stället för att fly.

**Den ärliga med dålig anslutning.**

- Tappar hen anslutningen i lugn och ro förlorar hen ingenting. Det håller.
- Tappar hen den mitt i en strid står hen stilla och försvarslös i fem minuter. Hen kan inte fly och inte sända
  nödsignal. Bara en gruppkamrat kan rädda hen.
- Hen kan inte veta vilket läge hen är i. Ett lås under hjälmens varningsnivå (3.7) ger fem minuter utan att
  hen har fått veta att någon låser. Löftet om "lugn och ro" (3.4) går då inte att lita på.

---

## Fall 2: En lastad crawler, och rånarna har sensorlås

**Vad texten säger.** Fordonet hen sitter i försvinner med hen (3.4). Är hen låst står allt kvar i fem minuter och
kan slås ut och tömmas (3.4). Ett utslaget fordon blir annars stående (3.4), sänder bärgningssignal efter 48
timmar (8.7) och är ankare så länge vraket står (16.3).

**Vad texten inte säger.**

- Om ett lås på **fordonet** räknas som att "någon låst hen" **[lucka]**. Rånarna markerar crawlern, inte
  föraren i hytten.
- Vad som händer när de fem minuterna är slut med ett fordon som redan är utslaget och halvtömt **[lucka]**.
  3.4 läst ordagrant: allt "står kvar i fem minuter", och sedan försvinner det med det som är kvar. 8.7 och
  16.3: ett utslaget fordon står kvar. Texten säger båda.
- Hur lång tid det tar att lyfta av en container **[lucka]**. Den tidigare prövningen saknade samma tal
  ([Rånare](ranare-veteraner-simulering-belagring.md), punkt 4).
- Om kyld last (6.3) och kontraktets tidsfrist tickar medan fordonet är borta ur världen **[lucka]**.

**Den som vill fuska, steg för steg.**

1. Rånarna låser crawlern. Striden går dåligt.
2. *Stannar hen kvar och förlorar:* hen slås ut, dör och vaknar på kliniken (7.6). Crawlern står utslagen
   (3.4). Rånarna tar så mycket som kran och bärighet räcker till, i lugn och ro (3.2).
3. *Loggar hen ut i stället:* crawlern står stilla i fem minuter. Rånarna slår ut den och börjar lyfta. Efter
   fem minuter försvinner crawlern med resten av lasten, om 3.4 läses ordagrant.
4. Följden: förlusten har ett tak, nämligen det som hinner lyftas av på fem minuter. **Den som loggar ut mitt i
   en förlorad strid förlorar mindre än den som stannar.** Det är precis det 3.4 säger ska vara omöjligt.
5. Om bara ett lås på personen räknas blir det värre. Då har föraren trettio sekunder, och en tung crawler
   hinner sällan slås ut på trettio sekunder av någon som låste den på håll.
6. Därtill: hen kommer tillbaka på samma plats och kan vänta tills rånarna har gått. Antalet konton per person
   står inte (2.5 säger bara en karaktär per konto), så ett andra konto kan titta efter innan hen loggar in
   **[lucka]**.

**Den ärliga med dålig anslutning.**

- I lugn och ro på en väg: crawlern stannar, eftersom det är klienten som flyttar den och servern inte kör någon
  fysik (16.6). Efter trettio sekunder är den borta och kommer tillbaka orörd. Det håller.
- Låst: crawlern står stilla i fem minuter och kan varken köra undan eller skjuta. Hen förlorar också strider
  som hen kunde ha kört ifrån.
- Med besättning ombord: står inte. Se fall 3.

---

## Fall 3: En i sällskapet är ankaret

**Vad texten säger.** Ankaret är i tur och ordning fordonet, jobbets plats, gruppens ledare och annars den som
varit längst i sällskapet (16.3). Den som kopplar ned är kvar som ankare så länge kroppen finns i världen, alltså
trettio sekunder eller fem minuter (3.4). Sedan går ankaret vidare i samma ordning, utan att sällskapet byter
server i onödan (16.3).

**Bedömning av ankaret självt.** Ankaret avgör bara vilken cellserver som äger sällskapet. Texten ger det ingen
verkan i spelet: bytet sker "som vid en vanlig överlämning", och "klienten märker ingenting" (16.3). Att logga
ut ankaret ger alltså ingen fördel som går att hitta i texten. Den delen håller.

**Vad texten inte säger.**

- **Vems utloggning som tar med fordonet** **[lucka]**. 3.4 säger "fordonet hen sitter i". En crawler med tre
  i besättningen (6.2): försvinner den när skytten loggar ut? När ägaren loggar ut och två sitter kvar? Står
  besättningen då kvar på marken i vildmarken?
- Samma motsägelse som i fall 2: 16.3 låter ett utslaget fordon vara ankare "så länge vraket står", medan 3.4
  kan låta det försvinna efter fem minuter **[lucka]**.

**Ett exempel: Park & Breach (9.9).** Tre går in i en ruin. Den fjärde sitter
kvar i crawlern som vakt. Fordonet är ankaret.

- *Den som vill fuska:* om vakten inte är ägaren, och vaktens utloggning tar med fordonet, kan en
  besättningsman få en annans fordon och last att lämna världen. Rånare som närmar sig kan inte ta något, men
  inte heller gruppen som är kvar i ruinen.
- *Den ärliga:* vaktens anslutning brister. Efter trettio sekunder är crawlern borta, med kranen och det som
  redan lastats. Gruppen kommer ut ur ruinen och har inget fordon. Tre spelare förlorar sin hemväg på grund av en
  fjärdes anslutning.

---

## Fall 4: En spelarstad under belägring

**Vad texten säger.** En spelarstad är charterland, inte stad (3.3), så trettio sekunder och fem minuter gäller
(3.4). Belägringen har en fas 1 när som helst och ett fönster på tre timmar som stadens ägare valt (10.4). Den
förklaras minst tre dygn före (10.4). Angriparen vinner genom att hålla en majoritet av noderna i tio minuter i
sträck (10.4). Under belägringen är chocken tre minuter, och den som dör kan vakna i valfri säker allierad stad
(7.6).

**Vad texten inte säger.**

- Om man får logga in inne i en fientlig stads charterland, eller intill en nod, under fönstret **[lucka]**.
- Om en utloggad kropp som står kvar i fem minuter räknas som att "hålla" en nod **[lucka]**.
- Om stadens "egna regler" (3.3) får ändra utloggningen **[lucka]**.

**Den som vill fuska: utloggningsbakhållet.**

1. Dagen före fönstret kör angriparna fram till en nod en lugn stund. Ingen har låst dem. De loggar ut, och efter
   trettio sekunder finns de inte.
2. En utloggad spelare skickas inte till någon klient (16.4). Försvararnas sensorer och vakter ser ingenting.
   Fas 1, där försvararen ska se angriparen komma, är överhoppad.
3. Fönstret öppnar. Angriparna loggar in vid noden, med fordon och ammunition.
4. Samma knep fungerar för en rånare: logga ut vid ett vadställe och logga in när en vän säger att konvojen
   kommer. Signaturregeln (3.1), som är spelets grund, gäller inte den som inte finns.

Försvararen kan göra likadant inne i staden, men vinner mindre på det: hen är redan där.

**Den ärliga med dålig anslutning.** En försvarare som tappar anslutningen i fönstret står kvar i fem minuter och
kan slås ut (3.4). Dör hen vaknar hen i en allierad stad med tre minuters chock (7.6, 10.4). Det är hårt men
rimligt, och lika för båda sidor.

---

## Fall 5: I megastaden

**Vad texten säger.** Gator, torg och startdistriktet är stad, utan öppet våld (3.3). Det inre av en anläggning
(ett valv, ett lager, tunnlarna i undersidan) följer ägarens vakter och regler, och där kan det bli strid
(3.3). Skytteln och väntsalen är stad, och tullen väntar vid ankomsten (6.6). 3.4 säger bara vad som gäller
*utanför* stad.

**Vad texten inte säger.**

- Vad som händer vid utloggning i stad **[lucka]**. Troligen försvinner man direkt, men det står inte.
- Om det inre av en anläggning räknas som stad i utloggningens mening **[lucka]**.
- Om fem-minutersläget ("forcerat") gäller inne i stad **[lucka]**. Forcering hör mest hemma just där (9.7).
- Var den kommer tillbaka som loggat ut inne i någon annans valv, eller ombord på skytteln mellan två planeter
  (16.11) **[lucka]**.

**Den som vill fuska.**

- *Tjuven i valvet (9.7):* hen blir upptäckt och loggar ut. Räknas valvet som stad är hen borta direkt, med
  datakärnan.
- *Tjuven som kommer tillbaka:* räknas valvet inte som stad, står hen kvar fem minuter. Hittar vakterna hen
  inte, loggar hen in nästa kväll inne i valvet ("på samma plats", 3.4). De steg som är klara behåller hen (3.8).
  Ett inbrott kan då göras en kväll i taget, utan att någon kan se hen däremellan.
- *Smugglaren på skytteln:* hen bär het last (6.3) och loggar ut under färden. Kommer hen tillbaka på
  ankomstsidan förbi tullen, har hen gått runt tullen (6.6).

**Den ärliga med dålig anslutning.** I stad förlorar hen ingenting. Det håller.

---

## Fall 6: Servern faller, inte klienten

**Vad texten säger.** En cellserver som faller ersätts, och entiteterna läses in från senast sparade läge.
Spelarna tappar några sekunder, inget av värde (16.9). Ett ägarbyte gäller först när det är bokfört, så
ingenting kan finnas två gånger (16.9). Gateway håller klientens anslutning (16.2), och det finns en gateway
(16.1, tabellen). Vid ett annonserat stopp loggas spelarna ut enligt 3.4 (16.10).

**Vad texten inte säger.**

- **Vad som händer när gateway faller** **[lucka]**. 16.9 nämner bara cellservern och världsservern. Faller
  den enda gatewayen tappar alla spelare anslutningen samtidigt, och enligt 3.4 räknas det som om var och en
  loggat ut. NPC:erna lever i cellservrarna (16.7) och fortsätter.
- Om klockorna för trettio sekunder och fem minuter sparas med läget **[lucka]**. Gör de inte det kan en kropp
  i fem-minutersläget försvinna direkt efter en omstart, eller stå kvar för länge.
- Hur det annonserade stoppet går ihop med fem minuter **[lucka]**. Är servern stoppad kan ingen slå ut någon.

**Den som vill fuska.**

- Hen lägger en förlorad strid nära det annonserade stoppet. Slutar fem-minutersläget när servern stängs, är
  hen räddad.
- Kan en klient få en cellserver att falla (överlast, ett fel), backas allt några sekunder (16.9). Vinsten är
  liten: ett lås som just byggts, några skott. Takt och storlek begränsas per klient i gateway (16.12).

**Den ärliga.**

- En cellserver som faller kostar båda sidor några sekunder. Det är rättvist.
- Faller gatewayen mitt i en strid mot ett NPC-rånarband står alla spelare stilla i fem minuter medan banden
  skjuter och lastar. Spelarna straffas för operatörens fel. Det går emot andan i 3.4 och 3.6.

---

## Övrigt: skydd "medan ägaren är offline"

Avsnitt 5 säger att skördarens reaktorkärna "är skyddad medan ägaren är offline". 10.3 säger att förråd,
verktyg och kärna i en fristående struktur "är skyddade medan ägaren är borta". Det står inte vad som gäller när
ägaren är inloggad någon annanstans **[lucka]**. Läst ordagrant är en inloggad ägare sämre skyddad än en
utloggad. Då blir utloggning en sköld: ägaren ser att skördaren angrips och loggar ut. Och den som spelar
förlorar mer än den som inte gör det, vilket är 3.6 bakvänt.

---

## Vad texten lämnar osagt

| # | Osagt | Avsnitt | Vad som hänger på det |
|---|---|---|---|
| 1 | Vad som händer efter fem minuter med ett fordon eller en kropp som redan är utslagen | 3.4 mot 8.7 och 16.3 | Om stridsutloggning lönar sig (fall 2) |
| 2 | Vilket lås som räknas: nivå, avstånd, NPC eller spelare | 3.4, 3.7 | Om man kan smita innan låset, eller låsas fast av vem som helst |
| 3 | Om ett lås på fordonet räknas som ett lås på den som sitter i det | 3.4, 3.7 | Trettio sekunder eller fem minuter för varje åkare |
| 4 | Hur många "de senaste minuterna" är | 3.4 | Hur länge efter en strid man är bunden |
| 5 | Om spelaren ser vilket läge hen är i innan hen loggar ut | 3.4, 3.7 | Om löftet om "lugn och ro" går att lita på |
| 6 | Vems utloggning som tar med fordonet när flera sitter i det | 3.4, 6.2, 16.3 | Besättningar, Park & Breach |
| 7 | Om en utloggad kropp kan dö, och var spelaren då kommer tillbaka | 3.4 mot 7.6 | Slitage på chippen, ryggsäckens öde |
| 8 | Om en kropp som återtar anslutningen inom de fem minuterna får tillbaka kontrollen | 3.4 | En kort störning i nätet |
| 9 | Hur lång tid det tar att lyfta av en container | 3.2, 6.2 | Om fem minuter räcker för ett rån |
| 10 | Vad som gäller vid inloggning: syns man direkt, får man agera direkt, i en annans stad eller valv | 3.4, 3.3, 10.4 | Utloggningsbakhållet (fall 4, 5) |
| 11 | Var man kommer tillbaka om platsen har ändrats: is som smält (4.4), en struktur som byggts (10.3), skytteln (16.11) | 3.4 | Både fusk och ärlig förlust |
| 12 | Utloggning i stad och i en anläggnings inre | 3.3, 3.4 | Tjuven i valvet |
| 13 | Om tiden går för kyld last och kontrakt medan fordonet är borta | 3.4, 6.3 | Om utloggning stoppar en klocka |
| 14 | Vad som gäller när gateway faller, och vid annonserat stopp | 16.9, 16.10 | Straff för operatörens fel, eller en flyktväg |
| 15 | Vad som är skyddat när ägaren är inloggad | 5, 10.3 | Om utloggning är en sköld för strukturer |
| 16 | Antal konton per person | 2.5 | En utkik som ingen kan se |

---

## Förslag

Varje förslag har alternativ som ägaren kan välja mellan. Kostnaden är vad spelaren förlorar, vad som måste
byggas eller vilken annan regel som blir svagare.

### 1. Slutet på de fem minuterna (lucka 1, 7)

- **A. Det som slagits ut stannar.** Ett fordon som slås ut under de fem minuterna blir ett vrak som vilket annat
  (8.7), och en kropp som dör vaknar på kliniken med slitage (7.6). Bara det som är oskatt efter fem minuter
  försvinner. *Kostnad:* den ärliga som tappar anslutningen förlorar lika mycket som den som förlorar striden.
  Enkelt, och stridsutloggning lönar sig aldrig.
- **B. Fönstret förlängs medan någon arbetar.** Pågår lyft eller strid mot kroppen löper tiden vidare, med ett
  tak, till exempel femton minuter. *Kostnad:* ett tak till att välja, och rånare kan hålla en kropp fast genom
  att låtsas arbeta.
- **C. Behåll fem minuter som tak.** *Kostnad:* stridsutloggning ger ett tak på förlusten. Då måste en containers
  lyfttid sättas så att en crawler hinner tömmas på fem minuter, och det binder ett tal som andra regler behöver.

### 2. Vilket lås som räknas, och att spelaren ser det (lucka 2–5)

- **A. Varje lås, av vem som helst, på personen eller fordonet hen sitter i.** *Kostnad:* en förbipasserande eller
  en flock kan binda vem som helst i fem minuter. Spelaren måste se läget innan hen loggar ut, och då får hen veta
  att någon låser också under hjälmens nivå. Hjälmens värde (3.7) blir mindre.
- **B. En fast nivå för alla, till exempel 30 %, och bara lås inom vapnens räckvidd.** Utloggningsknappen visar
  "30 s" eller "5 min". *Kostnad:* den som ser fienden först kan fortfarande smita innan låset når nivån.
- **C. Lås från en spelare eller en fientlig NPC, men inte från djur, och läget visas inte.** *Kostnad:* löftet
  om "lugn och ro" går inte att lita på, och en ärlig spelare kan förlora utan att ha vetat om risken.

### 3. Vems utloggning som tar med fordonet (lucka 6)

- **A. Bara ägarens, och bara när ingen annan spelare sitter i det.** *Kostnad:* en ägare som tappar
  anslutningen lämnar fordonet åt besättningen, som får skydda det. Det står kvar så länge någon är kvar.
- **B. Den siste som lämnar tar det med sig.** *Kostnad:* en besättningsman kan få ägarens fordon och last att
  lämna världen. Kräver en regel om ägarens samtycke.
- **C. Fordon försvinner aldrig, bara kroppar.** *Kostnad:* den som loggar ut i vildmarken med last lämnar den
  utsatt. Det bryter löftet i 3.4 att ingen förlorar något i lugn och ro.

### 4. Inloggningen (lucka 10–12)

- **A. Den som loggar in syns direkt med full signatur och kan inte strida eller forcera de första trettio
  sekunderna.** *Kostnad:* också den ärliga som kommer tillbaka är utsatt en stund, och en plats där rånare väntar
  blir farligare. Bakhållet med utloggning blir sämre men inte omöjligt.
- **B. Inloggning flyttas till närmaste tillåtna plats:** utanför en fientlig stads charterland under fönstret,
  ut ur en annans anläggning, till ankomsthallen före tullen, upp på fast mark. *Kostnad:* en regel per sorts
  plats, och servern måste kunna räkna ut "närmaste tillåtna".
- **C. Behåll "samma plats" utan villkor.** *Kostnad:* utloggningsbakhållet står kvar, och fas 1 i belägringen
  och signaturregeln (3.1) kan kringgås av den som planerar.

A och B går att kombinera.

### 5. Serverns egna fel (lucka 14)

- **A. Faller gateway fryses striderna.** Cellservern ser att alla klienter föll samtidigt och stoppar tiden för
  fem-minuterslägena och för NPC:er nära spelare, till ett tak. *Kostnad:* en sak till att bygga och prova, och
  en fråga om vad "samtidigt" är.
- **B. Ett massbortfall räknas som lugn och ro: alla försvinner direkt.** *Kostnad:* blir en flyktväg för den som
  kan få gateway att falla, till exempel genom överlast.
- **C. Som vanlig tappad anslutning.** *Kostnad:* spelarna straffas för operatörens fel.

För det annonserade stoppet i alla tre: inga nya strider de sista minuterna före, och fem-minuterslägena hinner
ta slut innan servern stängs.

### 6. Skydd medan ägaren är borta (lucka 15)

- **A. Kärnan, förrådet och verktygen är alltid skyddade, inloggad eller inte.** *Kostnad:* ingen. Texten blir
  bara tydligare.
- **B. Skyddet gäller bara utloggad, och slår till först efter en stund, till exempel en timme.** *Kostnad:* den
  som spelar förlorar mer än den som inte gör det, vilket går emot 3.6.

### 7. Tiden medan man är borta (lucka 13)

- **A. Världens tid går.** Kyld last blir sämre och kontraktets frist löper. *Kostnad:* den som tappar
  anslutningen med kyld last kan förlora den. Ingen klocka går att stoppa med en utloggning.
- **B. Lastens klocka står still, kontraktets frist går.** *Kostnad:* utloggning blir ett sätt att frysa kyld last
  och köra den långt. En regel till att förklara.

---

## Vad prövningen inte har gjort

- Inga tal är prövade: hur fort ett lås byggs, hur lång en lyft är och hur länge en crawler tål beskjutning står
  inte i texten. Fem minuter kan räcka eller inte räcka beroende på dem.
- Ingen strid är spelad. Domen bygger på hur texten läses, och där den kan läsas på två sätt står båda.
