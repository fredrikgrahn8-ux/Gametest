# Spelkoncept: Hård sci-fi-MMO utan levels

Det här är slutmålet i sin helhet. Avsnitt 1–14 säger vad spelet är och varför delarna hänger ihop. Avsnitt 15
listar vad konceptet måste bevisa och hur långt prövningen har kommit. Avsnitt 16–18 säger hur det byggs.
Ingenting här säger i vilken ordning.

**Vad som ligger fast.** Dokumentet är visionen som den första prototypen och allt efter den strävar mot. Det
innehåller två slags påståenden, och de ändras på olika villkor:

- **Regler ligger fast.** En regel säger hur spelet fungerar. De här ändras inte under utvecklingen:
  1. Allt som rör sig eller arbetar har en signatur, och den avgör vem som ser vem (3.1).
  2. Arbete tar tid, höjer signaturen och sker under exponering. Strid och fältarbete delar gränssnitt (3.2, 3.8).
  3. Ju sämre skyddat, desto mer värt. Spelaren ser alltid vilken zon hen är i (3.3).
  4. Du kan förlora det du bär och fraktar, aldrig över en natt det du har byggt (3.4).
  5. Varje kredit och varje gram har en källa och ett slut (3.5).
  6. Du förlorar aldrig något för att du inte loggade in (3.6).
  7. Striden är målbaserad med sensorlås. Ingen tar kontrollen från en spelare (3.7).
  8. Inga nivåer och inga poäng. Förmåga kommer ur chip, utrustning och kunskap (7).
  9. Ingen slump i utfallet av hantverk, fältarbete och utrustning. Priset för ett val visas i förväg (3.8, 7.7).
  10. Klasserna är balanserade sinsemellan. Inom en klass avgör tillverkaren och materialet (7.3).
  11. Spelare tillverkar allt. Varor teleporteras aldrig (7.3, 10.2).
  12. Kontraktet är verktyget för allt som två parter kommer överens om (9, 10.6).
  13. NPC:er och småfraktioner lyder under samma regler som spelare (8.5, 12).
  14. En plats är det som står på den. Ingen utnämner en by (10.3).
- **Antal som bär gränssnittet ligger fast:** åtta förmågor, fyra kortplatser för chip, sjutton platser för
  utrustning, tre viktklasser, fyra sorters skada, fyra maktfaktorer, fem planeter.
- **Alla andra tal är riktvärden.** Tider, avstånd, procent, kostnader, trösklar och tak (tio tomträtter, fem
  hushåll, trettio till nittio sekunders strid) säger vilken storleksordning som är avsedd och varför. De är
  antaganden, prövade på papper där avsnitt 15 säger det, och de ställs in när spelet går att spela. Att
  ändra ett riktvärde är inte att ändra visionen. Att ändra en regel är det.
- **Tekniken i avsnitt 16–18 är val, inte regler.** Ett tekniskt val ändras när en mätning visar att det inte
  håller. Reglerna ovan ändras inte för teknikens skull.

**Innehåll**

1. Världen och tonen
2. Vad spelaren gör
3. Grundreglerna
4. Platsen: megastad, vildmark och årstider
5. Skördare och gruvdrift
6. Fordon, last och tull
7. Progression utan levels
8. Ekonomin
9. Kontrakt, simulering och uppdrag
10. Spelarpåverkan: köpa, bygga och erövra
11. De fyra maktfaktorerna
12. Småfraktioner i vildmarken
13. Fyra konfliktytor
14. Klustret och världsgenereringen
15. Vad konceptet måste bevisa
16. Tekniken: nätverket
17. Tekniken: procedurell generering
18. Tekniken: risker och mätningar

---

## 1. Världen och tonen

När finansieringen och underhållslinjerna från kärnvärldarna kollapsade lämnades ett kluster av koloniala
planeter åt sitt öde. Utan domedagsmaskiner eller apokalyptiska ödelandskap har samhället i stället glidit in i
en jordnära, korporativ feodalism (Andor möter The Expanse): en monumental rymdhamnsmegastad omgiven av
regionala hamn- och gruvstäder, styrda av bolagskonglomerat, fackliga syndikat och tullbyråkrati. Allt är
slitet, tungt, dyrt och rationerat.

Kontrasten ligger utanför murarna. Planeterna är inga dödsfällor och spelet är inget överlevnadsspel. Bortom
städernas rök och betong finns en vidsträckt, vacker och ofta stillsam vildmark: dimhöljda skärgårdar, djupa
barrskogsliknande alien-skogar under en ringprydd gasjätte, vindpinade högslätter och klara bergssjöar.

**Dystopin sitter i människans system och i knappheten. Naturen erbjuder frihet, skönhet och råvaror**, men
också konkreta faror: territoriella rovdjur, kvarlämnade försvarssystem, laglösa band och stridande
fraktionspatruller.

**En planet är en spelvärld, och klustret har fem.** Tre är utvecklade, med var sin megastad och sina
navstäder. Två är outvecklade, med bara en mindre utpost. Varje planet har en egen huvudbiom med underbiomer,
eget väder och eget byggspråk (avsnitt 14). Planeterna förbinds genom rymdhamnarnas frakttrafik: det som en
värld säljer är det som landar i en annan, och spelare kan resa och frakta mellan dem. Avsnitt 4 till 10
beskriver hur en utvecklad planet fungerar, med Fjordvärlden som exempel.

**Spelet ska fungera vid alla spelarantal**, från femtio till flera tusen i en värld. Det som skiftar är de
persistenta NPC:ernas roll: i en tunn värld bär de ekonomin, i en tät är de kunder, arbetsgivare, vittnen och
besättning (avsnitt 8 och 9). **Det finns inget tak.** En värld växer med sin befolkning: megastaden bygger ut,
nya navstäder uppstår längre ut, och vildmarken är djup nog att ta emot dem (avsnitt 4.5).

## 2. Vad spelaren gör

### 2.1 Expeditionen

Alla roller i spelet gör i grunden samma sak: en expedition i sex led.

1. **Läs läget.** Vad saknas, vad betalas det för, vad har hänt? Kontrakt, inköpsordrar, nyhetsblad, rykten.
2. **Rusta.** Välj chip, utrustningsprofil, fordon, moduler och besättning. Valet är bindande tills du är hemma
   igen, eftersom chip bara byts vid en fast terminal.
3. **Ut.** Resan dit. Du är lätt, snabb och svår att se.
4. **Arbetet.** Strid, fältarbete eller båda (avsnitt 3.2).
5. **Hem med bytet.** Resan tillbaka. Du är tung, långsam och värd att råna. Här ligger spänningen.
6. **Omsätt.** Sälj, tillverka, reparera, betala, bygg rykte. Det du gjorde ändrar läget för nästa spelare.

### 2.2 Tre tidsskalor

- **Trettio sekunder:** ett beslut om fart, väg och synlighet, eller ett moment av strid, forcering eller
  lastning.
- **En halvtimme till en kväll:** en hel expedition, led 1 till 6.
- **Trettio dagar:** årstiden växlar, fyndigheter sinar, en nod byter ägare, din verkstad får stamkunder, ditt
  gille reser en mur.

### 2.3 Samma loop i varje roll

| Roll | Rusta | Arbetet | Hem med |
|---|---|---|---|
| Prospektör, skördarägare | Seismiskt chip, sonder, kassetter | Kartlägga, placera, tömma silor | Malm |
| Åkare | Fordon efter last och väglag, eskort | Lasta, köra, passera tullen | Betalning för leverans |
| Smugglare | Skärmat utrymme, sensorchip, störsändare | Ta sig runt eller igenom osedd | Otullat gods |
| Jägare | Ballistiskt chip, kylcontainer | Spåra, fälla, ta vävnad intakt | Kyld vävnad, pansarplåt |
| Bärgare | Lastkran, skärbrännare, strålskydd | Hinna först, skära loss, lyfta | Vrak, moduler, svarta lådor |
| Fältläkare, mekaniker | Kirurgiskt eller mekaniskt chip, fältkit | Hålla gruppen och fordonet vid liv | Andel, räddningsarvoden |
| Infiltratör | Krypteringschip, passerkort | Ta sig in, forcera, ta sig ut | Datakärnor, underrättelser |
| Prisjägare | Spårutrustning, snabbt fordon | Följa spår, hinna ikapp, gripa | Skottpengar |
| Hantverkare, butiksägare | Material, ritningar | Tillverka, prissätta, beställa | Kunder (loopen går genom andras expeditioner) |
| Fribyggare, gille | Byggmaterial, vakter, charter | Bygga, försörja, försvara | En punkt på kartan |

### 2.4 Vem spelet är till för

| | Vad hen gör | Vad som får hen att stanna |
|---|---|---|
| **Ensam, en timme då och då** | Expeditioner, ett par skördare, lär sig rutterna | Årstiderna, nyhetsbladet, en egen crawler, en depå |
| **Tre vänner på kvällarna** | Flerbesättning, smuggling, bärgning, ruiner | En by, ett rykte, ett fordon för varje årstid |
| **Ett gille** | Stad, charter, noder, konvojer, belägringar | Makt över en tullsats, ett namn på kartan |

### 2.5 Karaktären, kameran och sambandet

- **En karaktär per konto.** En karaktär, en neural registrering, ett rykte. Rollen byts genom att byta chip
  och utrustning, inte karaktär. Svek och rykte betyder något, eftersom ingen kan byta ansikte.
- **Skapandet bestämmer bara utseende och namn.** Karaktärerna är människor. Utseendet är fritt och påverkar
  ingenting i spelet. Allt karaktären kan kommer ur chip, utrustning och kunskap, och lärlingskontraktet
  (avsnitt 7.5) ger den första rollen. Inget val vid skapandet går att ångra sig om.
- **Tredje person, fri kamera.** Kameran ligger bakom karaktären med fri vridning och zoom, till fots och i
  fordon. Den visar dräkt och utrustning och ger överblick över skydd och flank.
- **Tangentbord och mus, och handkontroll, på lika villkor.** Åtta förmågor, målbyte och arbete i steg ryms
  på en handkontroll, och gränssnittet byggs för båda från början.
- **Prat är fritt, data sänder.** Samtal i närheten, i gruppen och i gillet kostar ingenting. Det som sänder
  och syns är det spelet delar åt gruppen: delat lås, markeringar, sensorbild och position på kartan.
  Radiotystnad är ett val, och gruppen ser då bara vad var och en själv ser.

## 3. Grundreglerna

Sju regler gäller överallt. Allt annat i dokumentet är tillämpningar av dem.

### 3.1 Signatur

**Allt som rör sig eller arbetar har en signatur**: värme, ljud, vibration, radio, ljus och identitet. Den avgör om tullens
sensorbojar ser dig, om rånarbandet väljer dig, om flocken kommer närmare i skymningen och om en rival hittar
din skördare. Samma regel gäller en människa till fots i en kloaktunnel och en crawler på högslätten.

Under färd väger spelaren tre saker mot varandra:

| | Vad | Påverkas av |
|---|---|---|
| **Tid** | Tidsfrister, lastens hållbarhet, tullens och attackfönstrens klockslag | Vägval, fart, underlag |
| **Signatur** | Vem som märker dig | Fart, motorlast, väder, terräng, last, tid på dygnet |
| **Slitage och energi** | Vad resan kostar i celler och delar | Underlag, vikt, fart |

Fort betyder varm motor och stor signatur. Tyst betyder långsamt. Genvägen sparar tid men sliter. Dimma, regn
och snöfall sänker allas signatur, en klar natt på öppen slätt gör tvärtom.

Det här är inget straff och ingen mätare som tömmer sig. Spelet har inga överlevnadsmätare, inget passivt
väderslitage och inga konstlade navigationsstraff. Signaturen är ett läge att läsa, och det finns ingen väg som
alltid är rätt. Den är också det som fyller resorna: en kvart mellan två städer är en kvart av beslut.

**Spelaren ser en bedömning, inte fem mätare.** Skärmen visar ett sammanvägt läge och vem som märker dig:
"flocken hör dig", "bojen ser dig inte". Kanalerna finns ett knapptryck bort för den som vill finslipa.

**Identiteten är den sjätte kanalen.** Vem du utger dig för att vara är något du sänder: transponder,
fraktsedel, passerkort, deklaration och svarskod. En kontroll läser identiteten som en sensor läser värme.
Frågan "får du vara här" är därmed samma fråga som "vad ser de". Falska papper och lånade koder är forcering
som görs i förväg, och de håller tills någon läser noggrannare än de var gjorda för.

**Signaturen lämnar spår.** Allt som har haft hög signatur lämnar spår som bleknar med tid och väder: värme i
marken, hjulspår, loggar i en relämast, en transponder som svarade. Alla kan läsa färska spår, och chip och
verktyg läser äldre. Att spåra någon är att läsa signatur bakåt i tiden.

### 3.2 Strid och fältarbete, en princip

Alla konflikter och jobb bygger på två gemensamma, polerade kärnmekaniker utan spretiga minispel. De delar en
princip: **tid under exponering.** Arbetet tar tid, arbetet höjer signaturen, och signaturen avgör vem som
hinner dit.

- **Taktisk strid.** Målbaserad, med sensorlås (avsnitt 3.7). Position går före reflexer, och fel läge
  straffas hårt. Målet är att slå ut och ta, inte att utplåna. Vardagsstrid är billig, att trappa upp är dyrt.
  Samma skademodell gäller person och fordon: skyddet tar skadan först, sedan följer stegen skadad, nödlagad
  och utslagen.
- **Fältarbete.** Arbete i steg (avsnitt 3.8), i fyra slag med samma gränssnitt:
  - *Forcering:* säkerhetsvalv, slussar i ruiner, en skördares malmsilo, en tullsensor, en relämast, ett
    DRM-låst chip.
  - *Bärgning och lastning:* vikt, volym, kran och fästpunkter. Skära loss en reaktorkärna och lyfta den ombord.
  - *Lagning och vård:* en hjulaxel, en skördare, en skadad kamrat.
  - *Mätning:* sonder i mönster, ett svar att läsa, en ådra att ringa in.

**Arbetet använder samma åtta platser som striden** (avsnitt 3.7). Verktyget i handen ger två förmågor på
samma sätt som vapnet, och chippen ger sina. Det finns ett gränssnitt att lära sig, inte flera.

Varje uppdragsform i avsnitt 9 är en kombination av strid och fältarbete plus en resa.

### 3.3 Säkerhetsgradienten

**Ju sämre skyddat, desto mer värt.** Världen har fyra zoner och spelaren ser alltid vilken hen är i.

| Zon | Var | Vad som gäller |
|---|---|---|
| **Stad** | Megastadens startdistrikt, navstädernas kärnor | Inget öppet våld. Brotten är stöld, förfalskning och spionage. Trygg för nya spelare. |
| **Korridor** | Maglev, huvudleder, farleder, tullstationer | Patrullerat men inte helt säkert. Patrullen kommer, men inte direkt, och hög signatur drar till sig överfall även här. Kollektivtrafiken kan inte kapas. Grips rånaren lämnas lasten tillbaka, annars får den rånade en liten andel ur tullkassan. |
| **Charterland** | Skyddszonen kring spelarstäder | Stadens egna vakter och regler. Tvåfasskyddet mot erövring gäller. |
| **Fri mark** | Allt annat | Ingen kommer. Här finns de rikaste fyndigheterna, de kortaste smuggelvägarna och ruinerna. |

**I megastaden är gatorna fredade, inte byggnaderna.** Gator, torg och startdistriktet är stad. Det inre av en
anläggning (ett valv, ett lager, tunnlarna i undersidan) följer ägarens vakter och regler, och där kan det bli
strid mot den som har tagit sig in.

### 3.4 Förlustregeln

**Du kan förlora det du bär och det du fraktar. Du förlorar aldrig över en natt det du har byggt.**

- Last, ryggsäck, verktyg och datakärnor kan tas.
- En spelares fordon och skördare kan slås ut, tömmas och stängas av, men aldrig tas eller skrotas av andra.
  Ägaren kan alltid beställa bärgning hem mot avgift, och bärgningen är ett uppdrag som andra spelare kan ta.
  NPC:ers fordon kan tas.
- Städer, kolonier och kontrollnoder kan blockeras när som helst men bara erövras i ett fönster som försvararen
  valt.
- Det som verkligen är övergivet återgår till världen som skrot.

**Utloggning.** Utanför stad försvinner karaktären efter trettio sekunder i stillhet. En tappad anslutning
räknas likadant. Ingen undkommer ett rån genom att logga ut, och ingen förlorar något på att logga ut i lugn
och ro.

- **Under hot tar det fem minuter.** Hot är ett sensorlås över 30 % inom vapnens räckvidd, på spelaren eller
  på fordonet hen sitter i, eller att hen har stridit eller forcerat de senaste minuterna. Under de fem
  minuterna står allt kvar och kan slås ut och tömmas.
- **Knappen visar tiden.** Utloggningsknappen visar "30 s" eller "5 min", så spelaren vet vilket som gäller.
- **Det som slagits ut blir kvar.** En kropp eller ett fordon som slagits ut under de fem minuterna stannar i
  världen som en vanlig död eller ett vanligt vrak. Det som inte slagits ut försvinner med spelaren.
- **Fordonet följer bara ägaren, och bara tomt.** Sitter någon annan kvar står fordonet kvar i världen. En
  passagerare som loggar ut tar bara med sin kropp.
- **Inloggning.** Spelaren kommer tillbaka på samma plats, syns direkt med full signatur (3.1) och kan inte
  skjuta eller arbeta de första trettio sekunderna.
- **Klockorna går.** Kyld last blir dålig och ett kontrakts frist löper medan spelaren är utloggad.
- **Skydd hänger aldrig på om ägaren är inne.** Det som är skyddat är skyddat lika för en inloggad ägare som
  för en utloggad.
- **När felet är serverns fryser världen.** Faller gateway stannar cellservrarna simuleringen tills den är
  tillbaka (16.9).

### 3.5 Källor och slut

**Varje kredit och varje gram har en namngiven källa i världen och ett slut. Ingenting uppstår i en butik, ett
kontrakt eller en mall.** Regeln gäller varor, pengar, NPC:er och hot lika (avsnitt 8).

### 3.6 Ingen närvaroplikt

**Du förlorar aldrig något för att du inte loggade in. Du tjänar bara mindre.** En full silo eller en tom
kassett stannar skördaren. En butik utan varor står tom. Ingenting förfaller av frånvaro annat än det som kostar
löpande hyra.

### 3.7 Striden: sensorlås

Striden är målbaserad. Spelaren markerar en fiende och använder förmågor mot hen, utan att sikta för hand.
Det håller striden lugn i händerna, fungerar med hög fördröjning och bär hundratals spelare på samma plats.
Det som gör den krävande är att **låset måste förtjänas, och att platsen avgör mer än knapparna.**

**Låset.** Vapnens målföljare låser på signatur: värme, ljud, vibration, radio och ljus.

- **Låset börjar byggas i samma stund som en fiende markeras.** Det finns ingen särskild knapp för att låsa.
  Att markera är att låsa.
- **Låset har en kvalitet från 0 till 100 %.** Den växer fort mot ett mål med hög signatur och långsamt mot
  ett kallt, tyst och stilla mål. Det går att skjuta på ett halvt lås, men träffbilden följer kvaliteten.
- **Signaturen sätter låsets tak.** Ett svalt, tyst mål på långt håll går aldrig att låsa fullt så länge det
  inte skjuter. Lätt dräkt och tysta vapen är därför ett skydd under hela striden, inte bara före den.
- **Den som blir träffad tappar lås.** Att ta eld sänker det egna låset, så den som sköt först behåller
  övertaget en stund.
- **Låset bryts** av skydd, rök, dimma, storm och av att målet släcker sin signatur. Utan signatur finns
  inget att markera.
- **Hjälmen avgör när den som blir låst får veta det.** Varje hjälm varnar vid en viss låsnivå: en enkel
  vid omkring 50 %, en sensorhjälm vid omkring 30 %. Den enkla hjälmen säger bara att någon låser.
  Sensorhjälmen visar riktning, avstånd och hur långt låset har kommit. Sensorhjälmen sänder, och den som bär
  den blir själv låst märkbart fortare. Bakhållet fungerar mot den oförberedde.
- **Att byta mål kostar.** Låset på det gamla målet sjunker undan på några sekunder, och det nya byggs från
  noll.
- **På nära håll går allt att låsa.** Ingen kan vara osynlig inom några tiotal meter, och varje sätt att
  dölja sig har en motåtgärd.

**Platsen.** Skydd, höjd, avstånd och flank ändrar utfallet mer än valet av förmåga. Varje vapen har ett
avstånd där det är bäst. Skydd räknas bara från det håll det står mot, så den som kommer från sidan möter ett
oskyddat mål.

- **Skydd tas utan knapptryck.** Den som står stilla intill något som skyddar är i skydd. En båge kring
  karaktären visar åt vilka håll skyddet gäller, och på ett markerat mål syns om det är skyddat från ditt
  håll.
- **Öppen mark under eld kostar.** Den som rör sig i det öppna mot någon som har fullt lås tar extra skada.
  Den som vill nära använder skydd, rök eller flank.
- **Varje vapen äger sitt avstånd.** Korta vapen gör ingen skada utanför sitt avstånd, och långa vapen
  vinner med marginal på långt håll.
- **Närstrid är trång och tyst.** Den hör hemma där striden börjar på noll avstånd (tunnlar, ruiner, ombord
  på fordon) och före striden: en *Tyst nedläggning* slår ut ett mål som inte har upptäckt dig. Klingan gör
  en egen sorts skada, där en liten del går förbi dräkten (avsnitt 7.3), och den som bär rätt skydd står emot.
  Lätt dräkt vinner nära genom att inte bli sedd och genom första slaget, inte genom att stå kvar.

**Att skjuta syns.** Varje skott höjer den egna signaturen, och den som just har skjutit är lätt att låsa.
**Varje skott och varje rusning värmer också dräkten.** Värmen är signatur, och ju varmare dräkten är, desto
sämre blir träffbilden. Inget vapen slutar gå: spelaren väljer själv när det är värt att skjuta vidare och när
det är dags att svalna. Tunga vapen värmer mest och tung dräkt svalnar långsammast, så ihållande eld har ett
pris i striden. Första salvan är därför värd mest, och den tillhör den som valde plats och väntade på fullt lås:
**skott mot ett mål som inte har låst tillbaka gör extra skada.** Striden avgörs till stor del före första
skottet.

**Skadan.** En strid till fots varar i regel 30 till 90 sekunder. Dräkten tar skadan först, och den går
att laga i fält. När dräkten är slut går kroppen genom stegen skadad och utslagen (avsnitt 7.6). Måttet är
en medeldräkt: i skydd tål den 50 till 60 sekunder välriktad eld, i det öppna omkring tjugo. Den som står fel
går ner fort. Den som står rätt hinner använda sina förmågor.

**Fordon** är ett mål med ett skydd. Fordonet låses som en person, pansaret tar skadan först, och när det är
slut är fordonet utslaget men inte förstört (avsnitt 3.4).

**Åtta förmågor.** Spelaren har åtta förmågor i taget, och inga fler går att ha framme:

| Källa | Antal | Exempel |
|---|---|---|
| Vapnet eller verktyget i handen | 2 | *Riktat skott* (hög skada på fullt lås, lång nedkylning), *Nedhållande eld* (sänker målets låskvalitet) |
| Dräktens två moduler | 2 | *Rök* (bryter alla lås genom molnet), *Kylpuls* (tömmer dräktens värme och sänker din värmesignatur en stund) |
| De fyra chippen | 4, en per chip | *Sensorpuls* (lås genom rök i fem sekunder, röjer dig för alla i närheten), *Störning* (bryter ett lås på dig), *Eldledning* (delar ditt lås med gruppen), *Res upp* (en utslagen kommer tillbaka) |

Vapen, moduler och chip finns i avsnitt 7.1 och 7.3. Djupet kommer ur kombinationen. Ett chip som inte är gjort
för strid ger också en förmåga som går att använda i en: prospektörens *Seismiska tolkning* hör steg genom en
vägg, och forcerarens chip kan låsa en dörr bakom gruppen. Rollvalet inför en expedition (avsnitt 7.1) är därmed
också ett val av hur gruppen slåss, och ingen är utan uppgift när det smäller.

**Ingen tar styrningen från en spelare.** Förmågor som styr eller bedövar har full verkan mot spelets
egna fiender. Mot spelare försvårar de bara: *Dra eld* gör dig lättast att låsa och sänker låsen på dina
kamrater, och en sövpil sänker fart och låskvalitet. Ingen spelare förlorar kontrollen över sin karaktär.

**Samma regler för alla, egen taktik.** Fordon, vapentorn, tullens bojar och småfraktionerna följer samma
lås, skydd och signatur som spelarna. Småfraktionernas sinnen (avsnitt 12.1) är deras lås: flocken följer
värme och ljud, maskinerna vibration och radio. Hur de slåss följer av deras sinnen och drivkraft. Flocken
ringar in, prövar och drar sig undan. Maskinerna håller linje och kallar på förstärkning. Fredlösa tar lasten
och flyr, och ett kompani håller sin post tills det blir för dyrt. Den som vet vad en fiende ser och vill vet
hur hen ska gå, och den kunskapen gäller i varje möte med samma slag.

**Stora slag.** Reglerna är desamma med tre mot tre och med trehundra mot trehundra. Fyra saker håller
tillbaka klungan:

- **En stor grupp har en stor signatur.** Många på samma plats syns och hörs på långt håll och är lätta att
  låsa. Den som sprider ut sig är svårare att hitta.
- **Ett delat lås blir sämre ju fler som delar det.** Fem skyttar delar ett lås utan förlust. Tjugo får ett
  dåligt lås.
- **Ytvapen straffar täthet, och skadar alla.** Granatkastare, spärreld och robotar gör mest skada där många
  står nära varandra, och de skadar även de egna. Riktade skott går bara mot det låsta målet. Ytvapen har
  lång omladdning och dyr ammunition, så de bryter upp en klunga utan att utplåna den.
- **Flera mål ska hållas samtidigt.** En belägring har tre till fem noder (avsnitt 10.4), så en enda klunga
  kan inte vinna genom att stå på ett ställe.

### 3.8 Fältarbetet: arbete i steg

Ett jobb är ett antal steg, oftast tre till sju. Spelaren ser stegen innan hen börjar: vad som ska göras, hur
lång tid det tar och vad det kommer att höras.

- **Tre sätt i varje steg.** *Fort* är kort och hörs. *Tyst* tar flera gånger längre. *Säkert* ligger
  däremellan och skonar det man arbetar med. En *Brytladdning* öppnar valvet på sekunder och hörs över hela
  dalen, en *Tyst kringgång* tar fyra minuter, en *Dubbel fästpunkt* gör lyftet säkert men långsamt.
- **Fort har ett bestämt pris, visat i förväg.** Det hörs och syns, sliter verktyget och skadar det man
  arbetar med: lägre värde på bytet, ett sämre lagat fordon, ett larm som går. Ingen slump avgör.
- **Störningar.** Under ett steg kan något hända: trycket stiger, ett larm vaknar, patienten blöder, en vajer
  börjar glida. Spelaren svarar med en av sina åtta förmågor eller tar följden. Störningarna hör till saken
  själv och till det valda sättet, inte till en tärning. Ett bättre chip visar fler av dem i förväg.
- **Håll för att arbeta, släpp för att se dig om.** Arbetet går medan spelaren håller arbetsknappen. Den som
  släpper kan titta upp, lyssna eller dra vapen, och steget står kvar där det var.
- **Varje steg är en hållpunkt, och framsteget ligger i saken.** Klara steg hör till saken. Vem som helst kan
  fortsätta där arbetet slutade, också den som drev bort arbetarna. Ett steg som lämnas halvgjort görs om.
- **Gör allt säkert.** När ingen kan höra och ingen klocka går kan spelaren välja *gör allt säkert*. Arbetet
  går då av sig självt tills något stör.
- **Sorten ger stegen, saken ger störningarna.** Varje sorts sak har sina steg. Den enskilda sakens egna tal
  ur receptet (17.1), som slitage, material och ålder, avgör vilka störningar som kommer. Chippet visar att en
  störning kommer, inte vilken.
- **Verktygen svarar på störningarna.** Verktyget i handen ger två namngivna förmågor (3.2), och spelaren
  byter verktyg ur ryggsäcken på några sekunder. Vad som packas är ett val före jobbet. Tabellen över
  verktygens förmågor är inte skriven.
- **Stora saker lagas i steg, små på femton sekunder.** Fordon, skördare och strukturer lagas som fältarbete.
  Dräkt och handverktyg nödlagas enligt 7.6.
- **Mätningens svar ritas på kartan.** När sonderna står ritar chippet fyndigheten på kartan, skarpare ju
  bättre de står. Skickligheten ligger i var sonderna sätts.
- **Kunskap kortar jobbet.** Rätt koder ur en stulen datakärna, en medhjälpare inne i systemet eller en
  ritning över vraket tar bort steg.
- **Flera händer.** Ett jobb har steg som olika personer kan göra samtidigt, och några som kräver två: lyfta,
  eller hålla och skära. En ensam spelare kan låta fordonets kran eller en drönare ta den andra platsen,
  långsammare än en människa. Den som inte arbetar håller vakt eller sköter sensorn. Fler händer kortar tiden under
  exponering, men inte till noll.

**Ett exempel: en silo i en övergiven skördare, två personer.**

1. *Läget.* Silon har fyra steg: bryta höljet, kringgå låset, lossa kärlet, lyfta ombord. Helt tyst tar det
   elva minuter. Helt fort tar det två och hörs tre kilometer.
2. *Höljet.* Mekanikern väljer *tyst* med skärbrännaren, tre minuter. Kamraten sköter sensorn.
3. *Låset.* Infiltratören tar över, och mekanikern förbereder lyftet samtidigt. En störning: låset börjar
   räkna ned mot ett larm. Infiltratören svarar med *Frys räknaren*, en av forceringsverktygets två förmågor. Utan den hade larmet gått.
4. *Sensorn.* En crawler syns på åsen, fyra minuter bort. De byter till *fort* för de två sista stegen.
5. *Kärlet.* Fort: kärlet skärs loss på tjugo sekunder, och en tiondel av malmen går förlorad. Priset stod
   på skärmen innan valet.
6. *Lyftet* kräver två. Fort betyder en fästpunkt i stället för två, och lasten får inte köras hårt på
   vägen hem.
7. *Hem.* De kör med full silo och en signatur som alla i dalen har hört, med fyra minuters försprång.

## 4. Platsen: megastad, vildmark och årstider

Världen byggs kring en monumental huvudmegastad omgiven av tre mindre hamn- och gruvstäder på 10–15 minuters
reseavstånd i olika biomer, förbundna med maglev-linjer, färjerutter och huvudleder. Det samlar spelarna längs
gemensamma pulsådror.

Så är varje utvecklad planet uppbyggd. Platserna nedan är Fjordvärldens. De andra planeterna har samma
uppbyggnad men annan huvudbiom, annat väder, annan stad och annat byggspråk (avsnitt 14).

### 4.1 Megastaden

Staden växer fram kring en naturlig djuphamn, ett floddelta och ett landningsfält för omloppsskyttlar.
Brutalistisk betong, borstat stål, tunga hamnkranar, höghastighets-maglev, trånga basargator, industrihamnar
och korporativa administrationskomplex. Du ser fraktskepp landa i hamnbassängerna och godståg rulla in från
vildmarken.

- **Rymdhamnen & tullringen (Meridian-konsortiet).** Landningsbassänger i armerad betong, inflygningsfyrar,
  tullkontroller och skyttlar till omloppsbana.
- **Industrihamnen & gjuterierna (Järnfacket).** Rå stålkonstruktion, traverskranar, smältverk, varv och täta
  bostadsblock i terrasser.
- **Basar- & handelsstråken (neutral, blandad).** Väderskyddade torg, gångbroar, spelarbutiker med
  NPC-expediter, kliniker, cantinor och lokala mäklarterminaler.
- **Kloak-, kaj- & tunnelsektorn (Sundgillet i skymundan).** Gamla dräneringskanaler, godstunnlar under hamnen
  och dolda båthus för smuggling och svartabörshandel.
- **Utmarkstorget & råvarubörsen (Utmarksförbundet).** Vid stadsporten, där fribyggarna säljer, rekryterar och
  får sina nyheter. Här möter stadsborna vildmarken.

### 4.2 Vildmarken

Vildmarken genereras med realistisk topografi, klimat och årstider. Långa sträckor är lugna och storslagna.
Fjordvärldens huvudbiom är tempererad kust och barrskog, med fyra underbiomer:

- **Kustskärgård & fjordar.** Dimmiga granitöar, mörkt vatten, tallklädda skär under gasjättens ringar.
  Sällsynta havssalter, biokemiska alger och sedimentära metaller.
- **Tempererad urskog.** Höga barr- och svampträd, mossbeklädda raviner och klara älvar. Högvärdigt virke,
  medicinska svampkulturer och ytlig järn- och kopparmalm.
- **Vindpinade högslätter.** Vidsträckta grässtäpper, röda klippor och sällsynta jordartsmetaller i
  nedslagskratrar.
- **Tektoniska bergskedjor.** Snötäckta kammar, glaciärsjöar och geotermiska sprickor rika på tunga
  legeringsmetaller (titan, volfram) och fusionsisotoper.

### 4.3 Hoten har ett ursprung

Hoten i vildmarken är konkreta, och de lyder under regeln om källor.

- **Rovdjur** är populationer med revir och föda: flockjagande arter i skymningen, underjordiska varelser som
  lockas av skördarnas vibrationer. Deras vävnader och pansarplåtar är värdefulla hantverksråvaror. Jagas de
  hårt blir de sällsynta och vävnaden dyr. Lämnas de i fred breder de ut sig mot lederna.
- **Förkoloniala vaktdrönare och försvarstorn** vaktar övergivna ruiner och master-ritningar. De är ändliga: en
  ruin som röjts är röjd.
- **Rånarband** är småfraktioner och persistenta NPC:er med egen kassa. Ett band som rånar framgångsrikt växer.
  Ett som jagas bort upplöses, och dess medlemmar söker annat arbete.
- **Fraktionspatruller och lokala småfraktioner** rör sig efter sina egna intressen och budgetar.

De farligaste hoten är småfraktioner i egen rätt, med hemvist, livsnerv och ett hjärta som går att nå: laglösa
kompanier, självgående maskinverk, bon och flockar som lär sig (avsnitt 12).

### 4.4 Årstiderna

En årscykel tar **åtta veckor i verklig tid**, två veckor per årstid. Årstiderna ändrar vilka vägar som finns.
Årscykeln är gemensam för klustret, men varje planet har sitt eget väder (avsnitt 14.4). Så här ser
Fjordvärldens år ut:

- **Vinter:** fjordarna fryser. Pråmarna ligger still, men isen bär crawlers över vattnet förbi tullbojarna.
  Bergspassen snöar igen.
- **Vår:** vårflod. Vadställen försvinner, isen är förrädisk, skred blottlägger nya ådror och ruiner. Dyrast
  tid att frakta, högst priser i staden.
- **Sommar:** dimsäsong i skärgården. Sensorräckvidden krymper. Smugglarnas högtid och tullens värsta tid.
- **Höst:** stormar håller VTOL på marken. Flockarna vandrar över högslätten. Sista chansen att fylla lagren.

Ingenting töms och ingen bestraffas för att vara ute. Kartan är bara inte densamma i februari som i juli. Den
som kan året har ett försprång som inte är en siffra, ekonomin får en puls, och en spelare som är borta en
vecka missar ingen årstid helt.

**Ett dygn är fyra timmar.** En spelkväll rymmer både dag och natt, och ingen möter samma ljus varje kväll.
Vädret slår om ungefär en gång i timmen. Dygnet är gemensamt för klustret, som årscykeln.

### 4.5 En värld som växer

En megastad och tre navstäder är där en värld börjar, inte dess gräns. En kvart är avståndet mellan två
grannar i nätet av städer, inte världens storlek.

- **Vildmarken är djup.** Bortom navstäderna fortsätter den i timmar. Ju längre ut, desto mer fri mark, rikare
  fyndigheter och färre patruller.
- **Nya navstäder uppstår.** En spelarstad som vuxit sig stor nog och har charter får en maglev-station och
  blir en navstad med egen tullstation, egna korridorer och eget omland. Där trafiken tränger kan också en
  fraktion grunda en ny hamn- eller gruvstad. Gränslandet flyttar utåt, och den som bosatte sig där först bor
  till slut mitt i världen.
- **Megastaden bygger ut.** Nya reaktorer, kranar, distrikt och leder är projekt som betalas ur riktiga kassor
  och förbrukar bulk, delar och arbete. De blir kontrakt. Kapaciteten följer världen med fördröjning, och
  fördröjningen är spel: under en energibrist är det spelarkraftverkens osigillerade celler som håller världen
  igång, och Meridian vet det.
- **Patruller, hot och fyndigheter följer med.** Patrullerna betalas med en andel av tullen (avsnitt 9.2),
  hoten följer aktiviteten (avsnitt 12.5), och fyndigheter och ruiner följer ytan.
- **En värld kan också krympa.** En navstad vars handel sinar förlorar sin station och blir en by igen. Dess
  tillgångar går till den som köper dem (avsnitt 8.3).

**Ett nytt reaktorsteg byggs efter det som eldas och det som sparas.** Megastaden räknar både de celler som
förbrukas som bränsle och de som laddas för att spelarna sparar. Det som laddas för att fylla Meridians lager
efter en kris (8.2) räknas inte. Utan regeln faller prisnivån till 0,78 när 5 000 spelare sparar en tredjedel
av inkomsten; med den till 0,98 ([Penningmängd](modell/penningmangd.md)).

**Megastaden bygger ett steg i taget, och spelare kan skynda på.** Växer befolkningen fortare än megastaden
hinner bygga blir energin dyr, och den som har ett kraftverk tjänar på det tills megastaden är ikapp. Bristen
får finnas. Spelare och fraktioner kan korta den genom att leverera material och arbete till bygget, mot
betalning och rykte.

## 5. Skördare och gruvdrift

Inget manuellt stenknackande. Gruvdrift bygger på aktiv prospektering följd av automatiserade skördarstationer
som arbetar utan tillsyn, efter Star Wars Galaxies modell.

- Spelare med wetware-chippet *Seismisk spektraltolkning* kartlägger fyndigheter med sonder, placerar ut mobila
  fältskördare eller tunga industriskördare, laddar dem med 10-cells kWh-kassetter och underhållsdelar och
  återvänder med fraktfordon för att tömma malmsilorna.
- Skördarens vibrationer och värmesignatur kan locka underjordiska rovdjur och syns på rivalers
  långdistanssensorer.
- När en fyndighet sinar monteras skördaren ner och flyttas.
- **Kassetterna sätter gränsen.** En skördare går så länge dess kassetter räcker, ett till två dygn, och står
  sedan still tills någon laddar om den. Utvinningen följer alltså hur ofta skördaren får besök, inte hur många
  som äger en. Det håller malmen värd att frakta.
- En full silo stannar också skördaren. Ingenting rinner över och ingenting går förlorat.

**Skydd.** Fristående skördare i vildmarken kan plundras eller saboteras om de lämnas obevakade. Reaktorkärnan
är alltid skyddad, men pirater kan hacka och tömma malmsilon och tillfälligt stänga av
driften. Det belönar räder och regelbunden tömning utan att utplåna investeringen över natten. Skördare inom en
spelarstads skyddszon täcks av stadens tvåfasskydd.

**Tak.** Varje spelare har ett hårt tak på 2–3 aktiva skördare, kopplat till personlig neural registrering, för
att förhindra monopolisering. Skördarna räknas inom spelarens tio tomträtter (avsnitt 10.3). Två saker gör att
den som skaffar flera konton får mer arbete i samma takt som
mer malm, och inget därutöver:

- **Skötsel.** Varje skördare behöver kassetter, delar och besök.
- **Arrende.** Marken hyrs av den som har rätten till den: Meridian i charterland, en småfraktion i dess
  område, ingen på fri mark (där priset i stället är risken).

**Skötseln är ett yrke.** Att hålla skördare i gång med kassetter och hämta hem malmen tar tid. Ägaren kan
sköta rundan själv eller lägga ett kontrakt som andra spelare eller NPC-åkare tar: kassetter ut och malm hem,
mot betalning.

## 6. Fordon, last och tull

Eftersom inga varor kan teleporteras krävs fordon. De byggs efter praktiska logistikparametrar (lastvolym,
bärighet, bränsleförbrukning, skydd, hastighet och signatur), inte komplex offroad-simulering, och utan
AI-följesläp.

### 6.1 Modulära fordon

Både NPC-trafik och spelarbyggda fordon sätts ihop av moduler. Spelare kan bygga stora tungtransportörer
(10×10-crawlers, skärgårdspråmar och frakt-VTOL:er).

- **Chassi & lastkapacitet.** Bestämmer maxlast, antal fästpunkter, containerfästen och strukturell tålighet.
- **Framdrivning.** Hjulaxlar (snabba på väg och led), bandaggregat (framkomlighet i brant och tät terräng,
  tysta men långsamma), svävkjolar (vatten, is och skärgård, bullriga) samt VTOL-turbiner och reaktionsmotorer
  (luft- och omloppsfrakt, syns på långt håll).
- **Kraftkälla & kylning.** Drivs av standardiserade 10-cells kWh-kassetter och kyls av radiatorer vid hög
  belastning. Radiatorerna lyser i värmebild när motorn går hårt.
- **Uppdragsmoduler.** Seismiska markskannrar, utbytbara fraktcontainrar, lastkranar, besättningsstationer,
  strålningsskärmade smuggelutrymmen och vapentorn.

Fordonsbygget är alltså ett val mellan last, fart och synlighet, och smugglarens båt ser inte ut som tullens.

### 6.2 Besättning

Varje plats har löpande beslut, så att ingen sitter och väntar.

- **Sensoroperatören** läser signaturbilden, väljer väg och sköter störsändare. Det är rallyts kartläsare, och
  på en smuggelkörning den viktigaste platsen.
- **Skytten** sköter vapentorn och, mellan striderna, närsensorer och utkik.
- **Kranoperatören** är avgörande under tidspress: bärgningskapplöpningar, lossning av en enskild container vid
  en bordning, hemlastning efter en ruinexpedition. Under färd sköter samma plats lastens tillstånd (kylning,
  skärmning, surrning).

**Varje fordon går att köra ensam**, med sämre förmåga på de obemannade platserna. Persistenta NPC:er kan hyras
till platserna mot lön och andel, och de minns hur de behandlades.

**Besättningsanslag.** I cantinornas och terminalernas lokala kontraktsnätverk kan kaptener och konvojledare
publicera direkta annonser ("Söker: 1 skytt, 1 fältmekaniker. Avgång om 5 min, 25 % vinstandel"). Spelare i
staden ansluter med ett klick och får en vägvisare till lastkajen. Vinstandelen är ett bindande avtal som delas
ut automatiskt vid leverans, och brutna avtal syns i kaptenens rykte, så att främlingar vågar åka med varandra.

### 6.3 Lasten

Varje last har en eller två av fem egenskaper:

- **Tung:** kräver bärighet, utesluter mjuk mark, svaga broar och tunn is.
- **Kyld:** en klocka tickar.
- **Ömtålig:** tål inte fart i terräng.
- **Het:** otullad eller stulen. Syns i tullens skanner om den inte ligger skärmad.
- **Strålande:** stor signatur om den inte skärmas.

Två jobb som båda är "container från A till B" blir då olika spel.

### 6.4 Container-logistik och maglev

Standardiserade containrar kan lyftas av med kran vid maglev-stationer och hamnkajer för tidtabellsstyrd
kollektiv godsfrakt in till megastaden. De kollektiva maglev-tågen är tungt bepansrade och skyddade mot
kapning, så att spelarlogistiken förblir pålitlig. Meridians tullstationer vid lastkajerna skannar och
tullbelägger allt kollektivt gods före lastning. Otullat eller hett smuggelgods måste därför alltid fraktas
manuellt genom vildmarken eller skärgården.

**Maglev kostar och har ett tak.** Linjen tar betalt per container, har begränsat utrymme och går på
tidtabell. Den som kör själv tjänar mellanskillnaden och slipper vänta. Den lagliga resan i korridor får vara
lugn: den är vilan mellan expeditionerna och nybörjarens trygga start.

### 6.5 Tullen

Vid porten deklarerar du, betalar och blir kanske inspekterad. Du kan deklarera fel, ha förfalskade
fraktsedlar, gömma en het låda bland tjugo lagliga eller känna inspektören, som är en persistent NPC med minne.
Den lagliga vägen har egna gråzoner, och även den som aldrig smugglar har något att göra där.

### 6.6 Resan mellan planeter

- **Personer reser med linjeskyttel** från rymdhamnen, mot biljett, med det de bär. Skytteln går enligt
  tidtabell, och väntan ska kännas: omkring tio minuter mellan avgångarna. Färden tar omkring fem minuter och
  har ingen laddskärm. Passagerarna går runt ombord, handlar, pratar och ser planeten närma sig. Skytteln och
  väntsalen är stad i säkerhetsgradientens mening, och tullen väntar vid ankomsten.
- **Last och fordon reser som containrar**, med Skytteldagens skepp (avsnitt 8.4) eller med ett chartrat
  fraktskepp. Det tar längre tid och kostar, och lasten kan råka ut för tull och kapning.
- **Till utposterna går ingen linje.** Dit reser man med de fraktskepp som spelare och fraktioner chartrar.

## 7. Progression utan levels

Karaktärer har inga XP-mätare, inga nivåer och inga låsta färdighetsträd. Skillnaden mellan nybörjare och
veteran finns, och den ligger på tre axlar:

| Axel | Vad | Hur det kan förloras |
|---|---|---|
| **Äga** | Fordon, verktyg, wetware, skördare, lokaler, kapital | Rån, slitage, utmätning |
| **Veta** | Ritningar, koordinater, rutter, isdjup, vem som går att muta | Världen ändras, andra får veta |
| **Vara känd** | Rykte hos fraktioner och enskilda NPC:er, licenser, charter, ditt märke på det du tillverkat | Svek, brott, val av sida |

**Maktkurvan är flack.** En veterans bästa utrustning ger ett tydligt men begränsat övertag i en konfrontation:
som mest omkring hälften bättre än ett standardbygge, och bara för den som har råd att riskera det (avsnitt 7.3).
Veteranens verkliga fördel är bredd: fler fordon för fler årstider, fler vägar, fler kontakter. Därför kan en
nybörjare sitta som skytt i en veterans crawler från första dagen.

**Den som har nått taken för eget ägande har fyra saker kvar att sträva efter:**

- **Andelar i andras verk.** Kapital kan lånas ut eller sättas i andras skördare, konvojer, verkstäder och
  stadsbyggen mot ränta eller andel.
- **Mästarexemplar.** Ett fåtal föremål kan byggas om och förfinas under lång tid mot taket på 50 %
  (avsnitt 7.3), med material som bara finns på utposterna och i ruinernas djup.
- **Kartan och arkivet.** En egen karta över ådror, rutter, ruiner och småfraktioners vanor på fem planeter,
  som går att sälja, låna ut och lämna vidare.
- **En egen gård.** En bosättning på fri mark, större än en depå och mindre än en stad, med plats för
  verkstad, odling och några anställda NPC:er.

### 7.1 Fyra neurala kortplatser (wetware)

Varje karaktär har ett neuralt gränssnitt med exakt 4 fysiska platser. Byte av chip kräver en fysisk neural
terminal i en fast anläggning (klinik, verkstad eller spelarstad). Det går inte i fordon eller via bärbara
fältkonsoler. Rollvalet inför en expedition är ett verkligt åtagande och skapar behov av samarbete och
spelarägda kliniker.

**Ett chip ger en förmåga, inte en procentsats.** *Seismisk spektraltolkning* låter dig se fyndigheter.
*Krypteringsforcering* låter dig öppna lås. *Ballistisk eldledning*, *Metallurgisk syntes*, *Fältkirurgi* och
*Sensortolkning* (tullens täckning som en karta) fungerar på samma sätt. Varje chip har en grundfunktion och
ett par avancerade funktioner, till exempel att se fyndighetens djup och egenskaper och inte bara att den finns.

**Varje chip ger också en av spelarens åtta förmågor i strid** (avsnitt 3.7). De fyra platserna avgör alltså
både vad du kan arbeta med och hur du slåss.

**Chippen i tre grupper.** Varje chip har en grundfunktion som alltid är på och ger en förmåga i strid. De
fyra platserna räcker aldrig till allt, och det är meningen.

*Stridschip.* De ger ingenting utanför strid, och den som fyller alla fyra platser med dem kan inget annat.

| Chip | Spelstil | Grundfunktion | Förmåga |
|---|---|---|---|
| *Ballistisk eldledning* | Prickskytt | Du ser låsets kvalitet i siffror och vapnets bästa avstånd i terrängen | *Beräknad bana*: nästa skott håller låset genom ett kort avbrott |
| *Stormreflex* | Anfallare | Du tar och lämnar skydd fortare | *Rusning*: förflyttning till nästa skydd medan lås på dig står stilla. Avbryts av nedhållande eld. |
| *Bålverksdoktrin* | Försvarare | Du ser vem som låser vem i din grupp | *Dra eld*: din signatur höjs kraftigt, och målföljare i närheten väljer dig |
| *Skuggprotokoll* | Infiltratör | Du ser din egen signatur så som fienden ser den | *Släck*: din signatur går mot noll i några sekunder och lås på dig bryts |
| *Jägarsinne* | Spårare | Du ser spår efter värme och rörelse en stund efter att någon gått förbi | *Märk*: målet kan inte släcka sin signatur på en halv minut |
| *Elektronisk krigföring* | Störare | Du ser fiendens sensorer och deras räckvidd | *Störning*: bryter ett lås på dig eller en kamrat |
| *Taktisk länk* | Gruppledare | Gruppen ser vad du har markerat | *Eldledning*: delar ditt lås med gruppen |
| *Sprängteknik* | Sappör | Du ser vad ett skydd tål | *Riktad laddning*: tar bort ett skydd, en dörr eller en fordonsaxel |
| *Adrenalstyrning* | Närstridare | Du behåller full fart som skadad | *Andra andningen*: du slåss vidare en kort stund efter att du borde ha gått ner |

*Stödchip.* De är lika användbara i strid som utanför.

| Chip | Roll | Grundfunktion | Förmåga |
|---|---|---|---|
| *Fältkirurgi* | Sjukvårdare | Återställer skadade i fält | *Res upp*: en utslagen kamrat kommer tillbaka i strid |
| *Sensortolkning* | Spanare | Tullens och andras sensortäckning som en karta | *Sensorpuls*: lås genom rök och dimma i fem sekunder, röjer dig |
| *Drönarstyrning* | Tekniker | Styr drönare och torn på distans | *Vaktdrönare*: ställer ut en drönare som låser och skjuter själv |
| *Fältmekanik* | Mekaniker | Lagar fordon och dräkter i fält | *Nödlagning*: en utslagen dräkt, drönare eller fordonsdel fungerar igen |

*Yrkeschip.* De är gjorda för arbete, men ingen är utan uppgift när det smäller.

| Chip | Grundfunktion | Förmåga |
|---|---|---|
| *Seismisk spektraltolkning* | Ser fyndigheter | *Lyssna i marken*: steg och fordon syns genom väggar och berg |
| *Krypteringsforcering* | Öppnar lås | *Regla*: låser en dörr eller sluss, eller vänder ett fientligt torn |
| *Metallurgisk syntes* | Tillverkar och bedömer material | *Svag punkt*: gruppens skott mot ett pansrat mål gör mer |
| *Biokemisk syntes* | Odlar och blandar kulturer | *Stimulans*: en kamrats nedkylningar går fortare en stund |
| *Lastmästare* | Lastar, säkrar och bärgar fortare | *Bär ut*: du drar en utslagen eller en låda i full fart |

Listan är en grund och ska växa. Regeln för nya chip är att grundfunktionen ger något att se eller kunna,
aldrig en procentsats, och att varje förmåga som döljer har en förmåga som röjer: *Släck* möter *Märk*, rök
möter *Sensorpuls*, *Dra eld* möter *Störning*.

**Åtta spelstilar som exempel:**

| Spelstil | Dräkt | Vapen | Chip |
|---|---|---|---|
| Prickskytt | Lätt, kappa | Precisionsgevär, pistol | Eldledning, Skuggprotokoll, Jägarsinne, Sensortolkning |
| Anfallare | Medel | Kulsprutepistol, hagelgevär | Stormreflex, Adrenalstyrning, Sprängteknik, Fältmekanik |
| Bålverk | Tung, sluten | Kulspruta, kraftverktyg | Bålverksdoktrin, Adrenalstyrning, Taktisk länk, Fältmekanik |
| Skugga | Lätt | Pilgevär, klinga | Skuggprotokoll, Krypteringsforcering, Elektronisk krigföring, Sensortolkning |
| Störare | Medel | Pulsvapen, pistol | Elektronisk krigföring, Drönarstyrning, Sensortolkning, Krypteringsforcering |
| Sjukvårdare | Medel | Karbin | Fältkirurgi, Biokemisk syntes, Stormreflex, Lastmästare |
| Pansarjägare | Medel | Robotvapen, karbin | Ballistisk eldledning, Sprängteknik, Metallurgisk syntes, Taktisk länk |
| Prospektör i fält | Medel, sluten | Karbin, skärbrännare | Seismisk spektraltolkning, Metallurgisk syntes, Lastmästare, Fältmekanik |

**Var chippet kommer ifrån är valet:**

- **Licensierat** (Meridian): dyrt, löpande licensavgift, pålitligt, och du står i ett register.
- **Piratkopierat** (Sundgillet): billigt, ingen avgift, och kan upptäckas i en tullskanning. Det är synligt
  sämre och aldrig slumpmässigt: förmågan har längre nedkylning, och de avancerade funktionerna saknas.

### 7.2 Utrustningsskåp

I bostäder, kliniker och verkstäder finns fysiska skåp där spelare med ett knapptryck växlar mellan sparade
profiler (Gruvdrift, Smuggling, Strid) och automatiskt byter skyddsdräkt, verktyg och laddade battericeller,
samt wetware-chip om skåpet är kopplat till en fast neural terminal.

### 7.3 Utrustning och hantverk

Din kapacitet som prospektör, mekaniker, kirurg eller prisjägare styrs av de fysiska verktyg, skördare, dräkter
och vapen du äger och underhåller. Varje tillverkat föremål bär tillverkarens märke och materialets ursprung
("stål från Kolvaktarnas norra ådra, smitt av X"), så att en skicklig hantverkare blir ett känt namn.

**Klasserna är balanserade sinsemellan.** Ingen vapentyp, viktklass eller dräktdel är bara bättre än en
annan. Den är bättre på något och sämre på något annat. Mer skydd väger mer, och vikt hörs. En kraftfull
sensor sänder, och den som sänder syns. Valet av utrustning är ett val av hur du tänker bli sedd och vad du
tänker tåla.

**Inom en klass avgör tillverkaren.** Material flyttar föremålet längs dess avvägningar (lättare men skörare,
tåligare men varmare), och en skicklig tillverkare med de bästa materialen och en originalritning kan bygga
ett föremål som är upp till omkring 50 % bättre än standardbygget av samma slag. Det är hantverkarens och
prospektörens stora mål, och skälet att ett känt märke är värt pengar. Ett sådant föremål slits som allt
annat, kostar därefter att underhålla och går inte att köpa i en butik.

#### Sjutton platser

En karaktär har sjutton platser för utrustning: åtta rustningsdelar, fyra lager och bärdon, två moduler och
tre platser i händerna.

| Plats | Del | Vad den avgör utöver skydd |
|---|---|---|
| **Rustning** | Hjälm | Sensorerna: hur fort du låser, på vilket avstånd, på vilken sorts signatur, och vid vilken låsnivå du varnas när någon låser dig |
| | Axelskydd | Stöd för tunga vapen och hur mycket du orkar bära |
| | Bröstplåt | Det mesta av skyddet, och plats för dräktens kraftcell |
| | Armskydd | Handledsdator: forcering, karta, fjärrstyrning av skördare och drönare |
| | Handskar | Handlag: omladdning, vapenbyte, klättring, fart i forcering och bärgning |
| | Benskydd | Rörlighet och hur fort du tar och lämnar skydd |
| | Stövlar | Ljud och vibration, och fäste på is, sand, lera och lava |
| | Bälte | Snabbåtkomst: fältkit, granater och celler som går att nå mitt i en strid |
| **Lager och bärdon** | Underställ | Klimat och värmesignatur: hur mycket kroppsvärme som läcker ut |
| | Kappa | Kamouflage mot ljus och värme, och skydd mot väder. Planetens väder avgör vilken. |
| | Sele | Ammunition och hur många förbrukningsvaror du har med |
| | Ryggsäck | Lastvolym, eller ett kraftpack för energivapen och tung dräkt |
| **Moduler** | Dräktmodul 1 och 2 | Var och en ger en av dina åtta förmågor (avsnitt 3.7): *Rök*, *Kylpuls*, *Lockbete*, *Gripkrok*, *Sköldplåt* |
| **Händerna** | Huvudvapen | Två förmågor medan det är i handen |
| | Sidovapen | Två förmågor medan det är i handen. Att byta tar ett par sekunder. |
| | Verktyg | Borr, skärbrännare, forceringsdosa, kirurgkit, skanner. Två förmågor medan det är i handen. |

**Fyra sorters skada** möter fyra sorters skydd: *kinetisk* (kulor, splitter, slag), *termisk* (strålvapen, eld,
lava), *elektrisk* (pulsvapen, som slår hårdast mot maskiner, fordon och elektronik) och *skärande* (klinga och
kraftverktyg). En liten del av skärande skada (omkring en tiondel) går förbi dräktens plåt, och den möts av
underställ och tätt slutna fogar. Ingen dräkt är bäst mot alla fyra.

**Tre viktklasser:**

| Klass | Skydd | Rörlighet och signatur | Hör hemma hos |
|---|---|---|---|
| **Lätt** | Tål en träff eller två | Snabb, tyst, sval | Spanare, smugglare, jägare |
| **Medel** | Tål en eldstrid | Varken eller. Flest platser för tillbehör. | De flesta, och alla som arbetar i fält |
| **Tung** | Tål mycket, med kraftram som bär vikten | Långsam, hörs i marken och drar celler | Bålverk, belägringar, bärgare som lyfter |

Delar ur olika klasser går att blanda fritt. **En hel dräkt i samma klass sluter tätt.** En sluten dräkt står
emot gas, rök, strålning, sträng kyla och hetta, och den krävs för att röra sig fritt på Isvärlden och
Askvärlden och i ruinernas djup. Det är skälet att samla en hel uppsättning, och det är ett skäl som finns i
världen.

**Utseendet berättar.** Det du bär syns, och den som möter dig kan läsa din klass, ditt vapen och ungefär
vad du tål innan första skottet. Utseendet följer tillverkarens fraktion och planetens byggspråk (avsnitt
14.6), och färg, märken och ytskikt är spelarens egna. Meridians dräkter är släta och fulla av sensorer.
Järnfackets är svetsade och tunga. Utmarksförbundets är lätta och kamouflerade. Sundgillets ser ut som
vanliga kläder.

**Förlust och slitage.** Det du har på dig sitter kvar när du dör, men sliter. Innehållet i ryggsäck och sele
blir liggande, enligt förlustregeln.

#### Vapen

Varje vapentyp har ett avstånd där den är bäst, ett sätt att förhålla sig till låset och en signatur när
den avfyras. Vapnet i handen ger två förmågor.

| Familj | Vapentyp | Bäst på | Särart | Exempel på förmågor |
|---|---|---|---|---|
| **Närstrid** | Klinga | 0–3 m | Tyst. Kräver inget lås. För trånga platser och för mål som inte har upptäckt dig. | *Tyst nedläggning*, *Parad* |
| | Kraftverktyg (slägga, skärbrännare) | 0–3 m | I första hand ett verktyg. Bryter skydd och pansar. | *Bräck*, *Skär upp* |
| **Korta kulvapen** | Pistol | 5–30 m | Sidovapnet. Dras fortast. | *Snabbdrag*, *Dubbelskott* |
| | Kulsprutepistol | 5–50 m | Låser fort på nära håll | *Svepande eld*, *Skjut i rörelse* |
| | Hagelgevär | 0–20 m | Träffar även på dåligt lås | *Stoppskott*, *Dörröppnare* |
| **Långa kulvapen** | Karbin | 50–200 m | Duger till allt, bäst på inget | *Kontrollerad skur*, *Täckande eld* |
| | Precisionsgevär | 150–600 m | Kräver nästan fullt lås. Första skottet avgör. | *Riktat skott*, *Genomslag* |
| | Kulspruta | 50–300 m | Tung. Bäst från stöd. Nedhållande eld stoppar en rusning. | *Nedhållande eld*, *Spärreld* |
| **Tunga vapen** | Granatkastare | 30–150 m | Yta i stället för mål. Driver ut ur skydd. | *Splitter*, *Rökgranat* |
| | Robotvapen | 100–800 m | Kräver fullt lås. Mot fordon, torn och skördare. | *Målsökande robot*, *Toppattack* |
| **Energivapen** | Strålkarbin | 50–250 m | Termisk. Nästan ljudlös men syns och värmer. Drar celler i stället för ammunition. | *Bränn igenom*, *Blända sensor* |
| | Pulsvapen | 10–80 m | Elektrisk. Slår ut maskiner och elektronik. | *Överbelasta*, *Släck målföljare* |
| **Tysta vapen** | Pilgevär | 10–60 m | Nästan ingen signatur. Bedövar i stället för att skada. | *Sövpil*, *Spårsändare* |

- **Billig vardag, dyr spets.** Standardammunition och lätt slitage kostar lite, så en vanlig eldstrid är
  värd att ta. Robotar, specialammunition, energivapen och tung dräkt kostar på riktigt: ett strålvapen
  bränner valuta, och en robot kostar som en veckas arrende. Strid är ingen lyx, men att trappa upp är det.
- **Tillbehör:** sikte, pipa eller dämpare, magasin och ammunitionssort. En dämpare sänker ljudet och
  räckvidden. Pansarbrytande ammunition går igenom plåt men gör mindre mot oskyddade mål.
- **Bedöva eller döda.** Pilgevär, pulsvapen och stoppskott slår ut utan att förstöra. Det är vad prisjägaren
  som ska leverera levande, jägaren som vill ha intakt vävnad och rånaren som vill ha hel last behöver.

#### Vem som gör vad

Spelare tillverkar allt, av material vars egenskaper avgör resultatet (avsnitt 8.6). Hur ett föremål blir
till står i avsnitt 7.7. Fraktionerna har var sin
styrka, och deras ritningar är värda att få tag i:

| Fraktion | Bäst på |
|---|---|
| **Meridian** | Sensorer, hjälmar, energivapen, licensierade chip |
| **Järnfacket** | Tung rustning, kraftramar, kulsprutor, tunga vapen, kraftverktyg |
| **Utmarksförbundet** | Lätt rustning, kappor, stövlar, precisionsgevär, pilgevär |
| **Sundgillet** | Dämpare, störsändare, dolda vapen, piratkopierade chip |

Varje planet ger dessutom sina material och sina behov: isdubbar och värmeställ på Fjordvärlden, kylställ
och sandfilter på Kanjonvärlden, täta sömmar och flytdon på Tidvattensvärlden.

### 7.4 Kunskap som data

Avancerade tillverkningsritningar och prospekteringskoordinater till rika fyndigheter lagras som fysiska
datakärnor som kan handlas, kopieras eller stjälas.

- Ett **original** (en master-ritning ur en ruin, eller framforskad) kan användas obegränsat.
- En **kopia** räcker till ett begränsat antal tillverkningar. En kopia av en kopia räcker till färre.
- En **licensierad kopia** bär en signatur som går att spåra till säljaren. En knäckt kopia gör det inte.

Spelare forskar fram nya ritningar i en spelarägd verkstad, och forskningen förbrukar material med rätt
egenskaper och komponenter ur ruiner och nedfall. Koordinater åldras av sig själva, eftersom fyndigheten sinar.
Underrättelser (ett sensorfönster vid en gränsport, en konvojs avgångstid) är datakärnor som alla andra: de kan
säljas, kopieras, stjälas och bli gamla.

### 7.5 Nybörjarstart

Alla nya karaktärer börjar i Fjordvärldens megastad, i säkerhetsgradientens stadszon.

- **Lärlingskontrakt.** Spelaren väljer ett lärlingskontrakt hos en av fraktionerna och får en hel lånad
  uppsättning för en roll: dräkt, vapen, verktyg och fyra chip. Ingen behöver förstå sjutton platser första
  kvällen. Rollen går att byta genom att byta kontrakt.
- **En mästare och tre expeditioner.** Kontraktet har en namngiven mästare, en NPC i fraktionen, som ger de
  tre första expeditionerna i stigande svårighet: en i korridor, en i charterland och en på fri mark i
  sällskap. Varje expedition lär ut några få begrepp. Lärlingstiden är slut när lånet är betalt.
- **Lånat är lånat.** Utrustningen är spårsändarförsedd, kommer ur fraktionens faktiska depålager och betalas
  av med arbete, på samma sätt som en utslagen NPC-åkares leasingfordon (avsnitt 8).
- **Egna val kommer bit för bit.** Varje lånedel kan bytas mot en egen när spelaren har råd och vet vad hen
  vill ha. Den som byter ut den sista delen är inte längre lärling.
- **Besättningsplats.** Den som hellre vill det kan från första dagen bemanna en plats i en veterans
  storfordon.

### 7.6 Skada och död

- **Självstabilisering ("limp home").** Med ett enkelt fältkit kan vem som helst göra en 15-sekunders
  nödreparation (stoppa blödning eller låsa en skadad hjulaxel) och ta sig hem i 70 % hastighet, med kraftigt
  nedsatt strids- och arbetskapacitet. En fältläkare eller mekaniker med rätt wetware återställer 95 %
  kapacitet direkt i fält, vilket gör supportroller avgörande på expeditioner.
- **Utslagen.** Utslagna spelare har 3 minuter på sig att räddas av en fältläkare eller aktivera en nödsignal.
  Signalen skapar ett lokalt räddningsuppdrag med betalning, eller hämtning med räddningsdrönare mot avgift.
- **Död.** Karaktären rekonstrueras vid sin registrerade klinik, eller i valfri säker allierad stad under en
  pågående belägring för att motverka spawn-camping. De 4 inopererade chippen sitter kvar men tar 10 %
  strukturellt slitage. Ryggsäck, verktyg och datakärnor ligger kvar på dödsplatsen.
- **Neural chock** i 10 minuter förhindrar självmordsteleportering hem. Den drabbade kan gå, handla och prata
  men inte strida, forcera eller operera. Därefter gäller 30 minuters immunitet mot upprepat dödsslitage.
  Under en belägring är chocken tre minuter (avsnitt 10.4).
- **Felsäkert läge.** Wetware-chip förstörs aldrig helt. Vid 0 % integritet behåller chippet grundfunktionen
  och tappar de avancerade tills det kalibreras i en verkstad.

### 7.7 Hantverket: prototyp, mall och serie

```
material → komponent → prototyp → mall → serie → butik
(ådra, gård, skrot)   (för hand i verkstad)   (fabrik, utan tillsyn)
```

Hantverkaren är aktiv i prototypen och passiv i serien, efter Star Wars Galaxies modell. Det som tar tid går av
sig självt, och det som kräver omdöme görs för hand.

**Ritningen** (en datakärna, avsnitt 7.4) säger vilka platser föremålet har och vad varje plats vill ha:

> **Karbin, standard.** Pipa: metall, väger draghållfasthet och värmeledning. Låda: metall eller komposit, väger
> densitet. Kolv: fiber eller polymer, väger formbarhet. Mekanism: komponent. Sikte: komponent.

Ritningen är densamma för alla. Det som skiljer två karbiner är vad som lades i platserna.

**Prototypen: ingen slump, bara val.**

- **Materialen avgör grunden.** Verkstaden visar utfallet innan något byggs. Samma material ger alltid samma
  föremål.
- **Hantverkaren fördelar en toleransbudget.** Varje föremål har avvägningar: lättare eller tåligare, svalare
  eller hårdare slag. Budgeten är hur långt föremålet får flyttas längs dem. Den kommer ur yrkeschippet,
  verkstadens verktyg och ritningens slag (original, kopia, knäckt kopia).
- **Prototypen provas.** Ett vapen skjuts in, en dräkt bärs, en motor körs. Först ett provat föremål kan bli
  en mall.
- **Skickligheten är kunskap.** Den som vet vilken ådra som ger svalast pipa, och vem som odlar fibern, bygger
  bäst. Hantverket ger inga poäng och ingen nivå, och ingen blir bättre av att bygga hundra likadana.

Så når en skicklig tillverkare de omkring 50 % över standardbygget (avsnitt 7.3): bästa material, original,
full verkstad och rätt val.

**Mallen** är en provad prototyp. Den är låst till de material prototypen byggdes av, inom ett toleransband
som hantverkaren väljer:

- **Smalt band:** varje exemplar blir som prototypen. Bara nästan samma material duger, och när ådran sinar är
  mallen död.
- **Brett band:** fabriken tar det som finns. Exemplaren blir jämna men sämre.

**Serien.** En fabrik laddas med mall, material, komponenter och kraft, och går sedan utan tillsyn i timmar
eller dygn.

- Den går så länge kraft och material räcker och utlastningen har plats. Full utlastning stannar linjen, och
  ingenting går förlorat. Samma regler som för skördaren.
- **Linjens verktyg slits.** Efter ett antal exemplar behöver linjen nya verktygsdelar, och de är själva en
  tillverkad vara. Slitaget är en marknad och ett yrke, inte en broms. Det som begränsar en linje är om någon
  köper: linjer står stilla när ingen beställer, vardagsvaror blir billiga, och tillverkare tävlar om kvalitet,
  läge och order.
- Varje exemplar får tillverkarens märke, materialens ursprung, serie och löpnummer.
- En fabrik syns. Värmen och strömmen går inte att dölja, och en stor fabrik behöver ett elnät.

Vardagsvaror (ammunition, celler, delar, verktyg, standardvapen) görs i breda band och långa serier. Spetsen
görs i smala band och korta serier, eller för hand ett exemplar i taget.

**Komponenter.** Två led, inte fler: material blir komponent, komponent blir föremål. Pipor, mekanismer,
sikten, kraftceller, plåtar, sömmar och kretsar är handelsvaror med egna egenskaper och eget märke. Den som
bara gör pipor och gör dem bäst har en plats.

**Det som är spelets eget:**

- **Tre roller som kan vara tre personer.** Den som äger mallen, den som äger fabriken och den som har
  materialet behöver inte vara samma spelare. En formgivare hyr linjetid (legotillverkning), en fabriksägare
  tar betalt per exemplar, en prospektör säljer hela ådrans uttag på kontrakt.
- **Beställning i stället för hylla.** En köpare lägger en order i stadens handelsnät: tjugo karbiner, minst
  den här träffbilden, högst det här priset. Tillverkare svarar. Gillen, städer och NPC-aktörer med egna
  kostnader (avsnitt 8.5) beställer så, och en hantverkare kan leva på order utan att äga en butik.
- **Ingen mall är för evigt.** Egenskaperna skiftar genom en ådra: det mesta är vanligt, och bara en liten
  ficka på några tiotal ton håller toppvärden. Prospektören letar fickan, och den räcker till hundratals
  föremål i ett smalt band, inte tiotusentals. Ådror sinar och jorden tröttnar. Den bästa karbinen i år går inte att bygga
  nästa år. Hantverkaren får hitta nytt material och prova om, och ett exemplar ur en känd serie blir värt
  mer när serien är slut.
- **Återvinning sluter kretsen.** Nedsmält utrustning (avsnitt 8.7) blir återvunnet material med jämna,
  medelmåttiga egenskaper. Det räcker till vardagsvaror. Spetsen kräver färskt material ur en bra ådra.
- **Isärtagning.** Ett föremål kan tas isär i en verkstad. Det förstörs, och ger en begränsad kopia av
  ritningen och besked om vilka material som satt i det. Så sprids kunskap, och så avslöjas en förfalskning.
- **Serier har rykte.** Märke, serie och löpnummer följer föremålet genom alla ägare. Tillverkaren kan välja
  att lämna garanti: en pant i celler som köparen får ut om föremålet inte håller sina tal.
- **Signaturen gäller också verkstaden.** Licensierat arbete görs öppet. Knäckta ritningar, piratchip och dolda
  vapen görs där ingen ser strömmen: i megastadens undersida, eller i en ensam verkstad på fri mark som går
  på kassetter.
- **Regional handel håller många vid liv.** Varor teleporteras inte (avsnitt 10.2), så varje stad och varje
  planet behöver sina egna tillverkare.

**Forskning.** Nya ritningar forskas fram i en verkstad eller ett laboratorium (avsnitt 7.4). Forskningen
förbrukar material och komponenter ur ruiner, och tar tid utan tillsyn. Fraktionernas ritningar fås genom
anseende och kontrakt, ruinernas genom expeditioner.

**En by i gång.** Prospektören hittar en ådra, och bonden har en skörd med bra fiber. Skördare och odling går
på byns elnät. Hantverkaren bygger en prototyp, provar den och gör en mall. Fabriken kör serien över natten.
Butiken på torget säljer exemplaren, och en order från ett gille i grannstaden tar resten. En åkare fraktar
ordern, och byn tar avgift på försäljningen och arrende för tomterna. Fabriken och trafiken höjer byns
signatur, och stämman bygger ett torn. Varje led är en spelare eller ett kontrakt, och varje led går att råna,
blockera eller konkurrera ut.

## 8. Ekonomin

Ekonomin styrs av en enda obönhörlig regel: **varje kredit och varje gram har en namngiven källa i världen och
ett slut.** Inga luftpengar, inga varor ur tomma intet.

### 8.1 Källor och slut

**Källor**, och det finns inga andra:

1. **Geologin och ekologin:** ådror, skog och djur, i den takt världsgenereringen ger. Rika fyndigheter sinar
   när de bryts ut och nya blottläggs över tid.
2. **Nedfallet:** den övergivna koloniala infrastrukturen i omloppsbana faller sönder. Satelliter, moduler och
   sonder slår ner. Det är den förnybara källan till högteknologi, den har en plats på kartan, och varje
   nedslag startar en kapplöpning.
3. **Ruinerna:** ändliga var för sig. Nya blottläggs av skred, vårflod och glaciärer som drar sig tillbaka.
4. **Rymdhamnen:** det som kommer från klustrets andra världar.

**Slut:** förbrukning (energi, ammunition, delar), slitage ner till skrot som smälts om, och export.

### 8.2 Valutan: kWh-celler

Valutan är uppbackad av standardiserade, uppladdningsbara fusions- och isotopceller: 1-cellspack för
handverktyg och dräkter, 10-cellskassetter för fordon, skördare och ugnar.

- **Laddningen är värdet.** Höljet är en vara som Järnfacket tillverkar av bulk. Att ladda kräver isotoper och
  ett kraftverk, så varje ny kilowattimme har kostat arbete. Pengar som används som bränsle försvinner. Finns
  det för mycket pengar blir de energi, och det ankrar prisnivån.
- **Sigillet är Meridians monopol.** En cell laddad och förseglad i Meridians reaktorer är lagligt
  betalningsmedel och kan sättas in på konto.
- **Spelarstäders kraftverk kan ladda celler, osigillerade.** De driver motorer lika bra och gäller som
  kontanter i vildmarken, men kan inte sättas in på konto. Energi utanför sigillet är en front i tullkriget.

Pengar finns därmed i två former:

- **Kontokrediter** hos Meridians bank: säkra, spårbara, kan frysas. Så betalar staden.
- **Laddade celler:** fysiska, ospårbara, kan rånas. Så betalar vildmarken och svarta börsen.

**En kontokredit är en cell i valvet.** Varje kredit motsvaras av en sigillerad cell som ligger kvar hos banken.
Banken lånar inte ut insatta celler, så ett uttag går alltid.

**Meridian laddar för att hålla prisnivån stilla.** Faller priserna laddar Meridian mer. Stiger de laddar
Meridian mindre och köper celler till lagret. Meridian håller också ett lager laddade celler som räcker omkring tio dygns förbrukning och
släpper det när världen eldar mer än reaktorerna kan ladda, som under en belägring eller en blockad. Lagret
är en plats i världen och kan blockeras och anfallas. Utan regeln och lagret faller priserna 29–42 % på två
veckor i en sådan kris ([Penningmängd](modell/penningmangd.md)).

**Ett gott år ger låga priser, och det är avsett.** En dubbel skörd sänker priserna lika mycket, eftersom det är
varorna som blir fler. Ingen regel håller emot. Den som har lager eller silo tjänar på att vänta.

Att växla mellan dem kostar och lämnar spår. En smugglare med en container kontanter har ett problem som en
laglig åkare aldrig har.

**Energin är spridd.** Låggradiga bränsleisotoper och energiråvaror finns i alla fyra biomer (tungt vatten i
skärgården, biokemiska bränsleföreningar i urskogen) så att inget enskilt gille kan strypa världens basenergi.
Högrena fusionsisotoper för tunga reaktorer är koncentrerade till bergskedjorna.

### 8.3 Riktiga balansräkningar

Varje stadsdel, bolag, NPC-syndikat och småfraktion har en riktig balansräkning. Om en hamnstad tappar sina
handelsintäkter kan den inte längre betala ut höga belöningar för kontrakt.

**Megastadens grundlast bär dess egen drift.** Geotermin och reaktorreserven räcker till patruller och
grundindustri även utan handel. Megastaden kan trängas och bli fattig, men den kan inte svältas ut, och den
kommer tillbaka av egen kraft efter en blockad.

**Konkurs är ett maktskifte.** När någon inte kan betala auktioneras tillgångarna ut, och en annan aktör tar
över distriktet, depån eller noden. Tullsatser, patruller och kontrakt ändras. Världen blir annorlunda, aldrig
tom.

**Rederiet är köpare i sista hand.** Det som ingen i världen bjuder på tas över av rederiet bakom Skytteldagens
fraktskepp, som driver det tills någon köper det. Klustret har därmed en synlig hand i världen, och den som vill
ha ett distrikt billigt vet vem hen ska tala med.

**Rederiet har en balansräkning som alla andra.** Det köper med det som klustrets världar har tjänat på handeln
med den här världen, och det står i huvudboken. Rederiets kassa kan ta slut. Då bjuder det inte, och tillgången
ligger kvar på auktion till lägre pris.

### 8.4 Skytteldagen

Varje vecka landar ett fraktskepp från klustrets andra världar i rymdhamnen.

- Det **köper** det världen har i överskott och **säljer** det som inte går att tillverka lokalt.
- Priserna lutar mot obalansen, så att en bristvara blir dyr men finns.
- Det är en **händelse**: priserna rör sig dagarna innan, konvojer strömmar mot megastaden, tullen är
  överbelastad och rånarna vet det.

Skeppet är ventilen som hindrar en fattig megastad från att dra med sig hela världen i en spiral nedåt, och det
är en källa med namn, plats och tidtabell. När flera världar finns är skeppets last det som de andra världarna
faktiskt har sålt.

**Rederiets skepp tar bulk, spelarna tar resten.** Skytteldagens skepp fraktar bulkvaror till fast taxa och
har begränsat utrymme som bokas i förväg. Det som är brådskande, ömtåligt, värdefullt eller olagligt går med
chartrade skepp som spelare bekostar. Prisskillnaderna mellan planeterna finns därför kvar att tjäna på.

### 8.5 Persistenta NPC-aktörer med verkliga kostnader

Inga NPC-konvojer spawnas ur en mall. Världen befolkas av ett fast antal persistenta, namngivna
NPC-prospektörer, åkare, jägare och legosoldater med egna fysiska fordon, skördare, konton och ett bokfört
startkapital vid världens start.

- **Spelare går först till kontrakten.** En NPC tar ett kontrakt först när det legat otaget en stund. NPC:n
  måste då betala för egna bränsleceller, driva sin skördare, betala tull och leverera lasten.
- **NPC:er har egna arrenden.** NPC-prospektörer bryter fyndigheter som spelare inte kan ta över, och
  megastadens grundbehov är dimensionerat efter dem. De trängs alltså inte ut ur sitt yrke av att spelarna blir
  många.
- **De som blir över byter yrke.** En NPC utan arbete blir besättning, butiksexpedit, vakt eller bärgare, på
  lön som spelare betalar. I en gles värld är NPC-arbetskraft billig. I en trång värld är den en bristvara.
- **Leasingdepåer.** Om en NPC-konvoj kapas och förlorar sitt fordon tecknar NPC:n ett tidsbegränsat
  tjänstekontrakt med sin fraktion: den får ett basfordon ur fraktionens faktiska depålager och kör 10
  subventionerade uppdrag (med betalt bränsle och 30 % grundlön), varefter skulden avskrivs och basfordonet
  friköps. Ingen fastnar i en permanent skuldfälla.
- **Riskminne.** Utsatta rutter undviks tills ett betalt eskortkontrakt publiceras.
- **Utmätning.** Obetalda privata lager i staden utmäts efter en tidsfrist och auktioneras ut vid hamnkajen, så
  att tillgångar aldrig fryser inne.

### 8.6 Materiekemi, bulk och geologisk utmattning

Varje malmådra, timmerbestånd och organism genereras med unika fysikaliska egenskaper: densitet, värmeledning,
draghållfasthet, formbarhet, ledningsförmåga och kemisk renhet. Egenskaperna styr utrustningens och vapnens
prestandaprofil med motstående avvägningar: maximal termisk tröghet för tunga vapen och reaktorer mot minimal
densitet för VTOL, hög ledningsförmåga för elektronik.

Låggradig malm bryts i stor skala och säljs som billigt bulk-tonnage efter vikt till Järnfackets gjuterier för
stadsmurar, vägbyggen, fordonschassin, ammunitionshylsor och cellhöljen. Bulken är ryggraden i fraktjobben och
gör att även en nybörjare med en lånad crawler gör nytta.

### 8.7 Slitage och återvinning

Slitage uppstår enbart vid aktiv mekanisk, termisk och kemisk belastning: körning och rörelse, strid, aktiv
skördardrift, stormar eller beskjutning. Aldrig passivt av att vistas i vildmarken. Reparationer återställer
funktionen men sänker maxhållbarheten tills föremålet smälts ner till återvunnet skrot.

**Övergivet blir skrot.** Fordon, skördare och utrustningslådor som stått **strömlösa eller utslagna** på fri
mark i över 48 timmar sänder ut en bärgningssignal. Spelare och persistenta NPC-bärgare kan då släpa in vraket
till Järnfackets smältverk och få betalt i kWh-celler för skrotvärdet. En skördare i drift, ett fordon i en
betald depå och en låda i charterland är inte övergivna. En skördare som bara väntar på nya kassetter har en
längre frist, två veckor, och ingen frist alls så länge arrendet är betalt.

En spelares fordon skrotas inte av andra (avsnitt 3.4). Efter 48 timmar släpar bärgaren det till närmaste depå
i stället för till smältverket, och ägaren löser ut det mot bärgningsavgiften. Först ett fordon som ingen har
löst ut på en hel årscykel räknas som övergivet.

## 9. Kontrakt, simulering och uppdrag

Det finns inga statiska uppdrag med utropstecken. Alla konflikter och jobb uppstår ur brister, byråkrati och
maktkamper i simuleringen.

### 9.1 Försörjningskedjor

Om ett varv i megastaden får slut på högledande kopparlegeringar skapas automatiskt inköpsordrar. Priset stiger,
prospektörer och skördarägare (spelare eller persistenta NPC:er) utvinner malmen, åkare tar transport- och
eskortkontrakt för att få in containrarna genom stadens tullar, och rivaliserande smugglare försöker kapa
lasten eller smita förbi tullstationerna.

### 9.2 Dynamisk balans i tullkriget

Om smuggling genom skärgården sänker Meridians tullintäkter omdirigerar konsortiet fler tullbåtar och
sensorbojar dit och sänker tullsatsen vid stadsportarna. Om tullen blir för hård höjer Sundgillet
svartabörsersättningarna och släpper nya störsändare.

**Patrullerna betalas med en andel av tullen.** Mer smuggling ger mindre tull, färre patruller och fler
fredlösa, tills åkarna flyr tillbaka till de skyddade lederna. Trycket på lederna är därför ungefär detsamma i
en gles värld som i en trång.

### 9.3 NPC:er med episodiskt minne

Varje persistent NPC (åkare, prospektör, tulltjänsteman, kirurg, mekaniker, fixare) lagrar sina senaste 10–15
konkreta upplevelser med tidsstämpel, plats, inblandade aktörer och källstatus (egen upplevelse eller hört på
krogen). När NPC:er besöker cantinor, kliniker eller verkstäder sprids upplevelserna socialt till bartendrar,
läkare och andra aktörer. Det genererar personliga kontrakt: hämnduppdrag från en rånad åkare, koordinater till
en farlig ruin från en skrämd prospektör, internutredningar från en tullchef.

Håller du dina avtal får du tillgång till säkrare zoner, licenser och lukrativa kontrakt. Sviker du dem fryser
de dina tillgångar eller sätter ett pris på ditt huvud.

NPC:er går att lära känna och anställa: inspektören som tittar bort, åkaren som tipsar om isen, skytten som
följer med för en fjärdedel av vinsten. De minns hur du behandlade dem och berättar det.

### 9.4 Simuleringen syns

En simulering som spelaren inte ser är inte bättre än slump.

- **Därför-raden.** Varje kontrakt säger varför det finns: "Varvet saknar kopparlegering sedan konvojen från
  högslätten kapades i förrgår." Spelaren kan följa tråden bakåt, och hittar ibland sig själv i den.
- **Hamnbladet.** Ett nyhetsblad i varje stad, skrivet av simuleringen: kapade konvojer, prisrörelser, noder
  som bytt ägare, konkurser, strejker, vad som väntas på Skytteldagen, gårdagens priser i de andra städerna.
  Spelares bedrifter står där med namn.
- **Rykten visar sin källa.** Spelaren ser om en uppgift är "såg det själv" eller "hörde på krogen" och hur
  gammal den är.

**Därför-raden säger vad som hände, inte vem.** Varje händelse har en därför-rad, inte bara kontrakt, och den
går att följa bakåt steg för steg. Den säger det som är allmänt känt ("konvojen kom aldrig fram"). Vem som låg
bakom får man reda på genom vittnen, spår och köpta uppgifter.

**Fraktkontraktet säger vem som bär risken.** Antingen ägaren, mot lägre fraktpris, eller åkaren, mot högre
pris och pant. Ett rån som går att visa upp, med vittne eller svart låda, skadar inte åkarens rykte.

### 9.5 Brott är en karriär med kostnader

Den som rånar får pris på sitt huvud, nekas i lagliga hamnar och blir ihågkommen av varje vittne som överlevde.
Men Sundgillets omlastningsplatser och fri marks utposter står öppna, med egna kliniker, verkstäder och köpare.
Den laglöse har ett liv att leva, och det kostar.

### 9.6 Strejken

Järnfacket kan lamslå megastaden på en timme. När fackets kassa eller relation till Meridian når en gräns
stängs kranarna, maglev-godset står still, och allt måste fraktas för hand tills konflikten är löst. Spelare
tar kontrakt som strejkbrytare eller blockadvakter. Tågen kan fortfarande inte kapas.

### 9.7 Fem uppdragsformer i stad, ruin och transit

Utöver fordonsburen godsfrakt genererar simuleringen fem distinkta uppdragstyper. Smygande till fots lyder
under samma signaturregel som fordonen, och forcering och strid är samma system som ute i terrängen.

- **Urban infiltration, industrispionage & datastöld.** Fotburna uppdrag genom megastadens basarer,
  kloaktunnlar och bolagsvåningar med passerkort, taktisk förflyttning och *Krypteringsforcering* för att öppna
  säkerhetsvalv och stjäla fysiska datakärnor.
- **Spårning av svarta lådor, energispår & prisjakt.** Lokalisera utslagna konvojers svarta lådor, följ färska
  sändarping och färdvägar i terrängen utifrån NPC-vittnens realtidsobservationer och jaga ner efterlysta mål,
  utan utdragna menyförhör i staden.
- **Förkoloniala ruiner & underjordiska anläggningar.** Fotburna expeditioner in i rasade gruvschakt, övergivna
  forskningsbunkrar och kraschade omloppsmoduler där ficklampor, skärbrännare, hackade slussar och kvarlämnade
  vaktdrönare vaktar master-ritningar. En röjd ruin är röjd, och ritningen finns sedan hos den som tog den.
- **Bordningsräder mot fraktionskonvojer, fängelsetransporter & smuggelbåtar.** Kapa eller försvara särskilda
  fraktionskonvojer, tullkryssare och smuggelbåtar i skärgården (utan att störa den kollektiva maglev-trafiken)
  för att frikoppla specifika lastcontainrar eller frita fångar.
- **Extraktion & undsättning av kraschade expeditioner.** Hitta och undsätt nödställda NPC-expeditioner eller
  fångar med grundläggande fältkit (eller kirurgiskt wetware för snabbare evakuering och högre
  överlevnadsbonus) och eskortera dem till fordon eller säker zon.

### 9.8 Fem vildmarksuppdrag

- **Biokemisk vävnads- & råvarujakt.** Spåra och nedlägg specifika rovdjur eller pansrade arter i rätt biom på
  beställning av kliniker eller rustningssmedjor: taktisk strid, skörd av intakta vävnader och pansarplåtar,
  och kyld transport tillbaka till staden.
- **Sensor-, relä- & avlyssningsnätverk.** Transportera och montera relämaster, sensorbojar och 10-cells
  kWh-kassetter på bergskammar eller skär, eller hacka befintliga master för att plantera dolda
  avlyssningssändare. Nätet avgör vad som syns på kartan för den som äger eller hyr det: en spelarstad med
  master ser vad som rör sig i dess omland, och en smugglare med en planterad sändare ser vad tullen ser.
- **Tung bärgning av nedslagna satelliter och vrak.** Kapplöpning med multi-crew-fordon utrustade med lastkran,
  skärbrännare och strålningsskydd för att bärga svarta lådor, reaktorkärnor och moduler innan rovdjur eller
  konkurrerande bärgarband hinner dit.
- **Seismisk triangulering av dolda anomalier.** Placera ut 3–4 sonder i en triangel i terrängen och aktivera
  synkroniserade resonanspulser för att lokalisera djupa mineralådror eller begravda anläggningar, medan
  gruppen försvarar mätpunkterna mot underjordiska rovdjur.
- **Reparation och försvar av fjärrinfrastruktur.** Ryck ut med reservdelar och kylmatriser för att reparera
  och försvara havererade eller saboterade geotermiska pumpstationer, maglev-växlar och kustfyrar.

### 9.9 Kommunicerande kärl

Stadens uppdrag, ruinexpeditioner och fordonsburen frakt matar varandra kontinuerligt.

- **Underrättelseförsprång (stad → väg).** Urbana spion- och hackningsuppdrag ger tidsbegränsade fönster där en
  gränsport har nedsatt sensorövervakning, eller avslöjar exakt avgångstid och rutt för en värdetransport.
  Eftersom underrättelsen är en datakärna behöver infiltratören och åkaren inte vara samma person.
- **Komponentflaskhalsar.** Avancerade fordonsmoduler kräver master-ritningar och högteknologiska komponenter
  från förkoloniala ruiner och nedfall.
- **"Park & Breach"-expeditioner.** Tunga fordon fungerar som mobila basläger vid rasade gruvschakt eller
  trånga grottor och parkeras med aktiverade närsensorer och automattorn kopplade till gruppens HUD. Hela
  gruppen går in i ruinen tillsammans och rusar tillbaka ut om fordonets larm löser ut, varefter lastkran och
  containrar används för att frakta hem tunga fynd.
- **Spår & underrättelser (väg → stad).** Konvojöverfall med överlevande NPC:er, svarta lådor och aktiva
  nödsändare matar direkt in i NPC-minnen och fraktionsnätverk, vilket föder prisjakter, utpressning och
  internutredningar i staden.

## 10. Spelarpåverkan: köpa, bygga och erövra

Precis som i Star Wars Galaxies kan spelare forma den fysiska spelvärlden, både inne i stadens vimmel och ute i
den öppna vildmarken.

### 10.1 Lokaler i megastaden

Spelare kan köpa eller leasa fysiska lokaler: en vapensmedja i industridistriktet, en klinik, ett lagerhus i
hamnen eller en cantina längs en livlig gata. I megastaden byggs inget nytt: lokalerna är färdiga, räknas mot
samma tomträtter som strukturer i vildmarken (avsnitt 10.3) och har alltid ström ur stadens nät. Stora fabriker
får bara plats i industridistriktet, till högt pris, eller ute i en spelarstad. Lokalen har fysiska montrar och
en NPC-expedit som säljer varor dygnet runt, betalar skatt till stadsdelen och drar nytta av förbipasserande
spelar- och NPC-trafik.

**Tjänster med kunder.** Staden har yrken som inte är expedition, strid eller tillverkning, och vart och ett
är en lokal som en spelare driver. Är spelaren borta lägger kunden en beställning, och spelaren utför den som
ett kontrakt nästa gång hen är inne. Expediten säljer varor men utför inga tjänster. En expedit kan sköta alla
diskar i ett hus eller på ett torg, och de som har disk där delar på lönen.

- *Kirurgen* opererar in och kalibrerar chip.
- *Klinikläkaren* kortar neural chock och lagar chipslitage (avsnitt 7.6).
- *Cantinavärden* förmedlar besättningar, kontrakt och rykten mot avgift.
- *Mäklaren* köper och säljer underrättelser och datakärnor.

Ingen tjänst ger en tillfällig bonus att hämta inför varje tur. Kunden kommer för att hen behöver tjänsten.

### 10.2 Regional handel

Spelare kan söka i det lokala handelsnätverket för den stad eller region de befinner sig i och se var varor
finns i lager och i vilken fysisk butik de säljs, men inte globalt över hela planeten. Varor teleporteras
aldrig. Köparen åker till butiken, och regionala inköpsordrar kräver att spelare eller persistenta NPC-åkare
fysiskt fraktar varorna till köparens lokal.

Samma vara kostar därför olika i de fyra städerna. Hamnbladet visar gårdagens priser på andra håll, så att
handelsresande är ett yrke och färsk prisinformation är värd något.

**Chartergaranterad leverans.** För att förhindra bakhåll med falska inköpsordrar levererar NPC-åkare direkt
till en spelarstads port bara om staden har en aktiv Meridian-charter, där ett överfall på en konvoj omedelbart
fryser stadsrådets banktillgångar och gör gillet fredlöst. För oregistrerade utposter sker NPC-leveranser
endast till närmaste säkrade tullstation eller maglev-terminal.

### 10.3 Strukturer och bosättningar

#### En struktur är alltid samma fyra saker

Från ett tält till ett kraftverk gäller samma regler:

| | Vad det är |
|---|---|
| **Tomt** | Marken strukturen står på. Den arrenderas av den som har rätten till marken: Meridian i charterland, en småfraktion i dess område, en spelarstad i dess zon. På fri mark finns inget arrende och inget skydd. |
| **Kraft** | Varje struktur drar ström. Den kommer ur kassetter som någon bär dit, eller ur ett elnät. |
| **Signatur** | Varje struktur värmer, låter och sänder. Fler strukturer på samma plats syns längre och drar till sig mer (avsnitt 3.1 och 12.3). |
| **Skötsel** | Delar och besök. Det som inte sköts stannar. Ingenting förstörs av att stå stilla. |

**Tio tomträtter.** En spelare har tio tomträtter, knutna till den neurala registreringen. Ett hus tar en, en
verkstad två, en fabrik tre, en skördare eller en odling en. Taket för skördare (avsnitt 5) gäller inom de tio.
Ingen äger en by ensam. Det gemensamma i en by eller stad (kraftverk, klinik, terminal, mur, torn) står på
platsens egna tomträtter, som blir fler ju fler hushåll som bor där. Ingen invånare offrar sina egna, och det
gemensamma följer inte med den som flyttar.

**Bygg fritt, utom där det är spärrat.** I vildmarken får man bygga överallt där marken bär och ingen annan har
rätten: vid en fjord, på högslätten, vid en rik ådra. Spärrat är marken nära megastäder, leder, ruiner och
utposter. I en by eller stad bestämmer stämman eller rådet var.

#### Strukturerna

| Slag | Strukturer | Vad de gör |
|---|---|---|
| **Bo** | Bostad, depå | Förråd, utrustningsskåp, garage, laddstation. En bostad räknas som ett hushåll så länge ägaren har varit i den under den senaste månaden. |
| **Utvinna** | Skördare, odling, djurhållning, vattenverk | Ger material utan tillsyn så länge kraft och utrymme räcker. |
| **Tillverka** | Verkstad, fabrik, laboratorium | Verkstaden är för hand: prototyper, reparation, forskning. Fabriken kör serier. Laboratoriet gör kemi, medicin och chip (avsnitt 7.7). |
| **Sälja och tjäna** | Butik, cantina, klinik, neural terminal, landningsplatta | Varor säljs dygnet runt av en NPC-expedit. Tjänster utförs av spelaren, på plats eller på beställning (10.1). |
| **Bära** | Kraftverk, elnät, lager, silo, väg, relämast | Det de andra strukturerna behöver. |
| **Skydda** | Mur, port, torn, sensormast | Hör till by och stad. |

Inredning är tillverkade föremål som ställs fritt i huset. Möbler, montrar och skyltar är en egen marknad.

#### Gården

En gård är en bostad med odling eller djurhållning omkring sig. Den är skördarens motsvarighet för allt som
växer, och bonden är ett yrke i nivå med prospektören.

- **Det som odlas har egenskaper** på samma sätt som malm (avsnitt 8.6): fiberstyrka, oljehalt, renhet,
  näringsvärde. De kommer ur jordmånen, årstiden och utsädet. Fiber blir underställ och kappor, olja blir
  smörjmedel och bränsle, vävnad och örter blir medicin, mat blir det NPC-invånare och expeditioner förbrukar.
- **Årstiderna styr.** Sådd och skörd har fönster (avsnitt 4.4). Ett växthus med kraft odlar året om men syns.
- **Utsäde och avelsdjur förädlas.** Den som väljer ut det bästa ur varje skörd flyttar egenskaperna en bit per
  årscykel. Ett bra utsäde är en handelsvara och ett skäl att stanna på samma mark.
- **Gården går utan tillsyn** mellan sådd och skörd. Den behöver vatten, kraft och skydd mot det som äter grödan.
- **Jorden tröttnar** om samma gröda odlas år efter år, som en ådra sinar. Växelbruk eller ny mark.

#### Från gård till stad

Ingen utnämner en by. En plats är det som faktiskt står på den.

| Steg | Vad som finns | Vad det ger |
|---|---|---|
| **Gård eller depå** | En spelares tomter intill varandra | Kassetter, egen risk |
| **By** | Minst fem hushåll, ett gemensamt elnät med kraftverk och en bystämma | Elnät i stället för kassetter, neural terminal, klinik, torg med butiker, NPC-inflyttning, en punkt på kartan |
| **Stad** | Minst tjugofem hushåll, mur och kontrollkärna, och ett charter (Meridian) eller frihetsbrev (en fraktion) | Skyddszon med tvåfasskydd (avsnitt 10.4), tull, marknad, landningsfält, skyddade skördarzoner, NPC-leveranser till porten |

**Trösklarna är tröga.** En by eller stad förlorar sin status först när den legat under sin tröskel en hel
årstid, och får den tillbaka direkt när den är över. Räcker tomträtterna inte längre för det gemensamma står
det kvar men stannar, som vid obetalt arrende, och startar igen när hushållen är tillbaka.

Tre saker binder ihop stegen:

- **Elnätet är skälet att bo nära varandra.** Ström ur ett gemensamt kraftverk kostar omkring en tredjedel
  av kassetter och behöver inga rundor. Nätet når en viss sträcka från kraftverket, och det som ligger inom
  den sträckan är byn.
- **Kraftverket byggs efter platsen:** geotermi, vind, tidvatten, sol eller bränsle, olika på varje planet
  och i varje biom. Platsen avgör hur mycket ström en by kan få, och en bra kraftplats är värd att slåss om.
  Varje kraftverk slits i takt med lasten och drar delar, och ett bränslekraftverk drar bränsle som ska
  brytas och fraktas dit. Byn är billigast att tillverka i, men megastaden och fri mark går att tillverka på.
- **Omlandet.** Gårdar och skördare utanför muren men inom nätets räckvidd är stadens omland. De betalar
  arrende till staden, får dess patruller och står under dess skydd i fas 2. I fas 1 är de det angriparen
  kommer åt. En stad utan omland har inget att leva av, och en gård utan stad har ingen som kommer.
- **Signaturen växer med platsen.** En ensam gård syns knappt. En by syns på långt håll och drar till sig
  småfraktioner, rovdjur och rånare i takt med sin storlek. Därför behöver byn mur och vakt, och därför bor
  den som vill vara i fred ensam.

**NPC:erna flyttar in.** När en by har klinik, mat och arbete flyttar persistenta NPC-invånare dit, och en
välskött stad lockar NPC-handlare. Invånarna handlar i butikerna och äter det gårdarna odlar. De kan anställas
mot lön för att fylla på och tömma fabriker, butiker och gårdar, så att ägaren slipper besöken. Skördarens silo
töms bara av en spelare eller en åkare på kontrakt (avsnitt 5), så att utvinningen fortsätter att följa besöken,
också på ett elnät. Ingen struktur kräver arbetare för att gå. En by som inte kan föda och avlöna sina invånare
tappar dem.

**Styret.** En by har en bystämma där varje hushåll har en röst. En stad styrs av det gille som håller chartret,
med ett råd. Stämman eller rådet bestämmer arrende, tull, vem som får bygga var och angreppsfönstret.

#### När skötseln uteblir

- **Obetalt arrende eller slut på kraft:** strukturen stannar. Innehållet ligger kvar och är låst.
- **Efter en frist** packas strukturen ned till en container i närmaste depå, med allt innehåll. Ägaren löser
  ut den mot en avgift och kan ställa upp den igen. Tomten blir ledig.
- **Ingenting som en spelare äger förstörs av frånvaro** (avsnitt 3.4 och 3.6). Det som går förlorat är platsen.

**Fri mark.** En fristående struktur på fri mark kan plundras på det som står i silor och utlastning, och
driften kan stängas av en stund, som för skördare (avsnitt 5). Förråd, verkstadens verktyg och kärnan är
skyddade medan ägaren är borta. Strukturen kan inte förstöras.

**En stad har fyra inkomster**, och de är vad staden är värd:

- hyra för lokaler och en avgift på det som säljs på stadens marknad,
- tull på gods som passerar skyddszonen,
- arrenden för skördare och kraftverk i charterlandet,
- betalning för stadens tjänster: klinik, neural terminal, verkstad och landningsfält.

### 10.4 Erövring i två faser

Kontrollen över spelarstäder, gruvkolonier och omstridda kontrollnoder erövras genom fysisk logistik, utan
nattliga offline-raids.

- **Fas 1: fysisk blockad & infrastrukturangrepp (när som helst).** Angripare kan sabotera yttre infrastruktur
  (oskärmade skördare, kraftledningar, relämaster) och kapa inkommande konvojer. Stadens enda fasta kostnad är
  löner. En stad utan anställda förbrukar inget, och blockaden tömmer den inte. En stad med anställda töms i
  den takt lönerna löper. Blockaden stoppar påfyllning och inkomst: staden tjänar inget och går in i fönstret
  med det den har kvar.
- **Fas 2: schemalagt angreppsfönster (prime time).** Kontrollkärnan och huvudportarna skyddas av ett
  termiskt-magnetiskt säkerhetslås med en regelbunden kyl- och omkalibreringscykel under ett 3-timmarsfönster
  valt av stadens ägare. Resultatet av blockaden i fas 1 avgör hur mycket ström, ammunition och sensorstöd
  försvararna har när striden bryter ut.

**Noderna.** En stad har tre till fem noder beroende på storlek, till exempel kraftstation, sluss och
relämast. Angriparen vinner genom att hålla en majoritet av dem i tio minuter i sträck. Under en belägring är
den neurala chocken (avsnitt 7.6) tre minuter i stället för tio, för båda sidor.

**Angriparen satsar också något.** En belägring förklaras hos den som utfärdat stadens charter eller
frihetsbrev, minst tre dygn före fönstret, mot en pant i celler som förverkas om angriparen uteblir eller
förlorar. Panten är en andel av inkomsten under en årscykel, räknad på den som är störst av staden och angriparen. Vinner försvararen får staden panten, och
ingen kan förklara en ny belägring på två veckor. En blockad utan
förklaring är vanligt rån med vanliga följder.

**Efter erövringen** byter kontrollkärnan, charter och skyddszon ägare. Invånarnas privata lokaler och lager är
fortfarande deras egna. Den nya ägaren får en stad med hyresgäster att vinna över, inte en tom mur.

### 10.5 Rörliga gränsnoder

Runt megastaden och längs huvudlederna finns 6–8 strategiska kontrollnoder (tullportar, maglev-växlar,
pumpstationer och kustfyrar) vars kontroll kan skifta mellan de fyra fraktionerna genom spelardrivna kontrakt
och stridsfönster. Det ändrar direkt tullsatser, patruller och tillgång till smuggelrutter.

### 10.6 Gillet

Ett gille är ett registrerat bolag. Det registreras hos en av de fyra fraktionerna mot en avgift och är sedan
en part på samma sätt som en person: det har egen kassa, tecknar kontrakt, håller charter eller frihetsbrev,
äger det gemensamma i sin stad och har ett eget rykte. Att registrera ett gille hos en fraktion är inte att gå
med i den. Allt ett gille gör går genom samma kontrakt som resten av spelet.

- **Storlek.** Minst tre medlemmar och inget tak. Registreringsavgiften betalas löpande och är lika per
  medlem. Avgiften bromsar inte storleken; det gör taket för vad ett gille håller.
- **Ett charter per gille.** Ett gille håller högst en stad med charter eller frihetsbrev. Flera gillen kan
  hålla var sin stad och binda sig med kontrakt, men varje stad har då egen kassa, egen bok och egen ledning.
- **Ett gille åt gången, fria kontrakt.** En karaktär är medlem i ett gille men kan ta kontrakt åt vem som helst.
- **Befogenheter, inga grader.** Gillet delar ut namngivna befogenheter: kassan, teckna kontrakt, bygga, anta
  och utesluta medlemmar, förklara belägring eller fejd, sätta angreppsfönstret. Gillet väljer själv om det
  styrs av en ledare, ett råd eller omröstning. En befogenhet som ingen har använt på en årstid går till
  medlemmarnas omröstning.
- **Gillets bok.** Varje uttag, kontrakt och beslut står i boken med namn och tid, och alla medlemmar kan läsa
  den.
- **Den som lämnar behåller sitt.** Medlemmens egna strukturer, lokaler och lager är hens, i gillet och efter
  det. Det gemensamma stannar hos gillet.

**Svek går, men syns och dröjer.** Den som har befogenheten kan ta ur kassan. Stora uttag dröjer ett dygn och
kan stoppas av en annan behörig. Stort räknas som summan under ett rullande dygn, och att utesluta en behörig
dröjer lika länge. Den som har tömt en kassa bär det i sitt rykte för alltid, och gillets bok
visar det för var och en som frågar.

**Mellan gillen gäller kontrakt med pant.** Det finns ingen särskild alliansmekanik. Två gillen tecknar ett
kontrakt med villkor och pant: gemensamt försvar, fri passage, delad tull. Den som bryter förlorar panten och
rykte.

**Fejd.** Ett gille kan förklara fejd mot ett annat hos den fraktion som registrerat det, mot en pant. Panten
växer med målets storlek och förverkas om det förklarande gillet upplöses under fejden. Under
fejden ingriper inga patruller mellan de två i korridor och charterland, och striden kostar inget rykte. I stad
gäller friden ändå. En fejd har en längd och ett slut, och förlustregeln (avsnitt 3.4) gäller som alltid: det
som bärs och fraktas kan tas, det som är byggt tas bara genom belägring (avsnitt 10.4).

**Rykte.** Gillet har ett eget rykte hos fraktionerna, byggt av de avtal det har hållit och brutit. Det en
medlem gör under gillets märke räknas på både hen och gillet. Det hen gör utan märket räknas bara på hen själv.
Märket är en del av signaturens identitet (avsnitt 3.1) och går att dölja, med de följder det har att bli
avslöjad. Det gäller från första dagen för en ny medlem, och alla medlemmar läser hela boken: ett stort gille
har inga hemligheter.

## 11. De fyra maktfaktorerna

Maktbalansen i klustret vilar på ömsesidigt beroende och fysisk infrastruktur. Ingen fraktion kan ensam överleva
utan de andra, och alla agerar aktivt i världen med egna expeditioner, patruller och kontrakt.

**Ingen går med i en fraktion.** Spelaren har ett rykte hos var och en av de fyra, hos småfraktionerna och hos
enskilda NPC:er, byggt av hållna och brutna avtal. Länge går det att arbeta åt flera. Till slut gör det inte
det, och det ögonblicket ska märkas.

### 11.1 Meridian-konsortiet (Förvaltarna)

När finansieringen från kärnvärldarna ströps slog sig de kvarvarande kolonialbolagen samman till ett enda
förvaltningsmonopol. Meridian kontrollerar fusionsreaktorerna, rymdhamnarna, bankväsendet och megastädernas
övre administrativa distrikt.

- **Maktmedel:** Sigillerar klustrets energibaserade valuta, utfärdar lagfarter och stadscharters, och bemannar
  tullmurarna och patrullbåtarna med välutrustade säkerhetsstyrkor.
- **Vad de erbjuder:** Bank som inte kan rånas, försäkring på last i korridorer, ersättning när du blir
  överfallen där, licensierad wetware som aldrig felar, charter som ger NPC-leveranser till porten.
- **Kultur & estetik:** Kylig, effektiv byråkrati. Mörka, skräddarsydda tjänsteuniformer, arkitektur i slät
  betong och glas, och en orubblig tro på att endast deras kontroll hindrar mänskligheten från att glida ner i
  kaos. De har delvis rätt: utan sigillet och korridorerna fungerar inte handeln.
- **Inre spricka:** Gamla direktörsfamiljer och rivaliserande affärsdivisioner bedriver ett tyst ekonomiskt
  krig mot varandra och lejer ofta spelare för industrispionage mot sina egna kollegor.
- **Spelstil:** Lagligt, storskaligt, försäkrat. Trygghet, betald med avgifter och insyn.

### 11.2 Järnfacket (Förenade industri- & hamnarbetarsyndikatet)

Det som en gång var en fackförening för hamnarbetare, smältverksoperatörer och tunga fordonsförare har vuxit
till megastädernas verkliga ryggrad. Järnfacket kontrollerar gjuterierna, varven, maglev-tågen och de undre
industridistrikten.

- **Maktmedel:** Kan lamslå en hel megastad på en timme genom att stänga av godskranarna och smältugnarna.
  Deras verkstäder bygger klustrets mest slitstarka storfordon, skördare, exoskelett och tunga vapen.
- **Kultur & estetik:** Jordnära, kollektiv pragmatism. Sotsvärtade skyddskläder, tunga svetsade exoriggar,
  mekaniska verkstäder och en stark hederskodex där svek mot ett ingånget avtal aldrig glöms. Hos Järnfacket
  väger ett brutet avtal tyngre och längre än hos någon annan.
- **Inre spricka:** Slits mellan pragmatiska förhandlare som vill behålla freden med Meridian för att säkra
  lönerna, och en militant falang som vill nationalisera kraftverken och kasta ut bolagsdirektörerna med våld.
- **Spelstil:** Tungt och kollektivt. Bygga, bärga, frakta bulk, hålla avtal.

### 11.3 Utmarksförbundet (Fribyggarna)

Tusentals människor har vänt megastädernas trängsel, skatter och övervakning ryggen för att bygga ett friare
liv i planeternas dimhöljda fjordar, djupa barrskogar och vindpinade högslätter. Utmarksförbundet är en lös
federation av prospektörer, skördarägare, biologer, jägare och oberoende spelarstäder.

- **Maktmedel:** Sitter på de orörda malmådrorna och den unika biokemiska floran utanför murarna, och driver
  prospekterings- och utvinningsnätverk genom vildmarken.
- **Kultur & estetik:** Praktisk expeditionsteknik blandad med lokal hantverkstradition: timmer- och
  kompositarkitektur, modifierade skogstraktorer och djup respekt för naturens rytm och årstider.
- **Inre spricka:** För att skydda sin självständighet måste de bryta mineraler och sälja råvaror till
  städerna, vilket lockar dit just de bolag och gruvsyndikat de försöker hålla borta. Detsamma gäller
  spelarna: en fribyggarstad som säljer mycket malm drar till sig Meridians säkerhetsexpeditioner.
- **Spelstil:** Prospektera, jaga, bosätta sig, klara sig själv.

### 11.4 Sundgillet (Fraktkaptener & informationsmäklare)

Ett decentraliserat nätverk av oberoende VTOL-piloter, skärgårdssmugglare, kryptografer och
svartabörshandlare. Där andra bygger murar bygger Sundgillet vägar runt dem.

- **Maktmedel:** Äger de snabbaste atmosfäriska farkosterna, hemliga omlastningsplatser i skärgårdarna och de
  underjordiska laboratorier som knäcker och piratkopierar Meridians låsta neurala mjukvaruchip.
- **Kultur & estetik:** Diskret professionalism utan flaggor eller uniformer. De möts i rökiga hamnkrogar och
  krypterade datanät, där rykte och diskretion är hårdvaluta.
- **Inre spricka:** Eftersom gillet saknar central ledning kan två medlemmar ta uppdrag mot varandra samma
  kväll. Den ena eskorterar en smuggelbåt genom dimman medan den andra säljer rutten till Meridians tullpatrull.
- **Spelstil:** Snabbt, tyst, information. Deras hamnar är öppna för den som är fredlös på annat håll.

## 12. Småfraktioner i vildmarken

Utanför megastaden och de tre navstäderna är vildmarken befolkad, och inte bara av människor som liknar
stadens. Småfraktionerna är det som gör varje dal, fjord och bergspass till sin egen plats: somliga är
nybyggare att handla med, andra är bland det farligaste spelet har, och några är varken människor eller
organisationer.

### 12.1 Samma regler, olika natur

Alla småfraktioner lyder under grundreglerna i avsnitt 3. Ingen spawnas ur en mall, ingen skapar något ur tomma
intet, och alla har persistenta medlemmar med minne. Det som skiljer dem från de fyra stora, och från varandra,
är att **deras bokföring inte behöver vara i kWh**. Ett lotsgille räknar celler och bränsle. Ett maskinverk
räknar metall och energi. Ett bo räknar biomassa. Regeln är densamma: det de är gjorda av har de tagit
någonstans, och tar det slut krymper de.

Varje småfraktion beskrivs av sju saker:

1. **Hemmabas & resursbas.** Var de finns och vad de har: en pråm, ett läger, en bunker, ett bo, en fabrik.
2. **Livsnerv.** Vad de lever på och förbrukar. Det är också deras svaghet.
3. **Drivkraft.** Vad de vill: sälja, vara i fred, ta betalt, växa, skydda något, jaga.
4. **Hållning.** Hur de möter en främling (se 12.2).
5. **Sinnen och signatur.** Vad de uppfattar och hur väl de själva syns. Det avgör hur man tar sig förbi dem.
6. **Hjärta.** Den plats eller sak som håller ihop dem: ett råd, en ledare, en kärna, en drottning. Den som når
   hjärtat kan avsluta, ta över eller förändra fraktionen. Hjärtat nås bara i ett fönster (se 12.5).
7. **Byte och relationer.** Vad de ger den som handlar med dem eller besegrar dem, och hur deras minnen blir
   till kontrakt, hämnd, allianser eller jakt.

### 12.2 Hållning

Varje småfraktion har en hållning mot varje spelare, gille och fraktion, och den rör sig med det som händer.

| Hållning | Vad den innebär |
|---|---|
| **Öppen** | Handlar, hyr ut mark, ger kontrakt. |
| **Avvaktande** | Tål dig på avstånd. Handlar genom mellanhänder. |
| **Tullkrävande** | Släpper igenom dig mot betalning eller tjänst. Vägran är ett angrepp. |
| **Revirhävdande** | Varnar först, angriper sedan allt som stannar kvar. |
| **Jagande** | Söker upp dig. Lasten, fordonet eller du själv är målet. |

**Hållningen är okänd tills någon har mött dem.** Första kontakten med en ny småfraktion är en upptäckt, och
kunskapen om vad de är och vad de tål sprids som rykten med källa (avsnitt 9.4) eller säljs som datakärna. Den
som vet att De Tysta släpper förbi en släckt crawler men inte en med radion på har något värt pengar.

**Kontraktet är sättet att påverka en småfraktion.** Småfraktioner lägger och tar kontrakt som alla andra
aktörer (avsnitt 9): tull, leverans, skydd, vapenvila. Hållningen ändras av vad du har levererat, brutit och
gjort mot dem, och den syns.

### 12.3 Tryck: farorna växer ur världen

En fientlig småfraktion blir starkare av det den faktiskt får tag på. Ett rånarband som tar tio konvojer har
tio konvojers last, fordon och vapen. Ett maskinverk som hittar en rik ådra bygger fler drönare. Ett bo med
gott om föda delar sig. Hoten i vildmarken är alltså **en följd av ekonomin, inte en svårighetsgrad**: där
spelarna fraktar mycket och vaktar lite växer det som lever på frakt.

Trycket har tre följder:

- **De tar plats.** En fraktion som vuxit sig stark kan ta en pumpstation, en kustfyr, ett bergspass eller en
  kontrollnod (avsnitt 10.5). Det är därifrån kontrakten om reparation och försvar av fjärrinfrastruktur
  kommer.
- **De stora reagerar.** Meridian utlyser skottpengar, Järnfacket betalar eskort, Utmarksförbundet ber om
  hjälp, och Sundgillet säljer i tysthet vapen till den som betalar. En division inom Meridian kan mata ett
  hot för att skada en rival.
- **De går att svälta.** Den som skär av livsnerven (bränslet, malmen, bytesdjuren) får fraktionen att krympa,
  flytta eller förhandla utan ett enda skott.

### 12.4 Sex slag av småfraktioner

Exemplen nedan är sådant en värld kan innehålla. Varje värld genererar sin egen uppsättning, så två planeter i
klustret har inte samma grannar.

#### Nybyggare och yrkeslag

Vanligt folk som försörjer sig på en plats. De är markägare som arrenderar ut mark för skördare, och de säljer
det bara de kan. Hållningen är för det mesta öppen eller avvaktande.

**Skärgårdsfärjorna & Lotsgillet (kustskärgård & fjordar)**

- *Maktmedel & ekonomi:* Driver lokala pråmar, fyrar och kustdepåer på begränsade kWh- och bränslebudgetar.
  Säljer sjökort, iskartor och säker passage genom skärgården och tar betalt för att bärga eller eskortera
  havererade båtar.
- *Inre spricka & relationer:* Klämda mellan Meridians tullkrav och Sundgillets smugglare. Vissa lotsar
  smugglar i hemlighet medan andra rapporterar smuggelrutter till tullen för att behålla sitt hamntillstånd.

**Kåda- & Skogsbrukslaget (tempererad urskog)**

- *Maktmedel & ekonomi:* Kontrollerar timmerkojor, sågar och biokemiska destillerier som producerar virke,
  medicinska svampkulturer och lågvärdiga bränsleföreningar. Finansierar sin drift genom sålda råvaror och
  lokala kontrakt.
- *Inre spricka & relationer:* Spelar ut Utmarksförbundets fribyggare mot Järnfackets behov av byggvirke och
  bränsle, men riskerar konflikt med rovdjur och skördarägare som stör ekosystemet.

**Kratersamlare & Bärgarbanden (vindpinade högslätter)**

- *Maktmedel & ekonomi:* Små, rörliga bärgar- och prospekteringsgrupper med modifierade crawlers och
  svetsutrustning som jagar nedslagna vrak, sällsynta jordartsmetaller och övergivna sonder. Lever på
  försäljning av bärgade moduler och skrot.
- *Inre spricka & relationer:* Hög intern rivalitet och bristande lojalitet. En grupp kan sälja koordinater
  eller bärgad last till högstbjudande (Järnfacket, Sundgillet eller spelare), men riskerar bakhåll från både
  konkurrerande bärgare och strövare.

**Glaciär- & Geotermiska Kolvaktarna (tektoniska bergskedjor)**

- *Maktmedel & ekonomi:* Bevakar geotermiska pumpstationer, bergspass och högrena isotopådror med tunga
  exoriggar och stationära försvarsposter. Finansieras genom avgifter för passage och kraftstöd samt leveranser
  av tunga legeringsmetaller och isotoper.
- *Inre spricka & relationer:* Vaktar sin självständighet i bergen men är beroende av kWh-celler, reservdelar
  och medicinska förnödenheter utifrån, vilket gör dem mottagliga för både handelsavtal och utpressning eller
  blockad.

#### Laglösa och avfällingar

Människor som lever på andras frakt. De har kassa, fordon och ledare, och de går att förhandla med, muta,
splittra eller krossa.

**Fredlösa lag.** Rånarband av utslagna åkare, konkursade bärgare och spelare som valt den vägen.

- *Livsnerv:* stulen last och bränsle, och en köpare som inte frågar.
- *Farliga för att:* de känner lederna lika bra som åkarna och har ofta en källa i hamnen.
- *Går att:* betala av, infiltrera, värva. Ett band som tappar sin ledare faller isär i mindre.
- *Svåra att utrota:* ju färre de är, desto svårare är de att hitta. Sundgillets hamnar gömmer dem, och jakten
  kräver spårning. Det finns alltid någon kvar att jaga.
- *Ger:* skottpengar, stulet gods att återbörda eller behålla, kontakter på svarta börsen.

**Kordonkompaniet.** En av Meridians säkerhetsstyrkor som blev utan lön när en division gick omkull och som
behöll sin post, sina vapen och sin disciplin. De håller ett bergspass eller en bro och kallar det tull.

- *Livsnerv:* ammunition, reservdelar och celler. De kan inte tillverka något av det själva.
- *Farliga för att:* de är världens bäst utrustade och bäst drillade motståndare utanför de fyra stora, med
  sensorer och eldledning av Meridians klass.
- *Hållning:* tullkrävande, och korrekt. Den som betalar passerar.
- *Går att:* köpa som legotrupp, återföra till Meridian mot amnesti, eller svälta ut. Meridian vill ha tillbaka
  utrustningen och helst inte att någon får veta hur de förlorade den.
- *Ger:* militär utrustning, eldledningschip, en passage som inte står under tullen.

#### De förändrade

Människor som gjort något med sig själva som inte går att göra ogjort. De går inte att köpa och knappt att tala
med, men de följer regler som går att lära sig.

**De Tysta.** En rörelse som slitit ut sina neurala gränssnitt och förkastar allt som sänder. De lever utan
radio, utan reaktorer och nästan utan värmesignatur, djupt i urskogen eller bland skären.

- *Sinnen och signatur:* de syns inte på sensorer. De hittar andra genom signaturen: motorljud, radio, ljus.
- *Hållning:* revirhävdande mot allt som låter. En släckt crawler som rullar på tomgång kan passera. En
  skördare i drift är en krigsförklaring.
- *Farliga för att:* de slår till på nära håll mot ett mål som aldrig såg dem komma, och de förstör elektronik
  hellre än att stjäla den.
- *Går att:* nå genom att komma till fots och tyst. De byter kunskap om vildmarken, stigar och djurens
  rörelser mot sådant som inte sänder.
- *Ger:* de bästa kartorna över terräng ingen annan går i, och ett sätt att röra sig osedd.

**De Överskrivna.** Bärare av piratkopierade chip som gått fel. Den knäckta mjukvaran har börjat tala med sig
själv mellan bärarna, och de rör sig som en enda kropp med ett enda mål, som ingen utomstående har lyckats
förstå.

- *Livsnerv:* celler till chippen och nya bärare. De tar utslagna och opererar dem.
- *Farliga för att:* de samordnar sig utan radio, forcerar lås snabbare än någon människa och bryr sig inte om
  förluster. Den som slås ut nära dem har kortare tid än tre minuter.
- *Hjärta:* den första kopian, i ett laboratorium som Sundgillet helst inte talar om.
- *Går att:* rädda. En överskriven som förs till en klinik och får chippet kalibrerat är en människa igen, med
  minnen av vad hen sett. Klinikerna betalar för det och Meridian betalar för att det inte ska komma ut vems
  kod det var.
- *Ger:* chipfragment med förmågor som inte finns att köpa, och som ingen vet om de är säkra.

#### Maskinerna

Det förkoloniala arvet som fortfarande är igång. Maskinerna har inget rykte att förlora och ingen kassa att
förhandla om, men de har en logik, och den som läser den kan använda den.

**Verket.** En självgående förkolonial anläggning som aldrig fick order om att sluta. Den bryter malm, smälter
den och bygger vaktdrönare, bärare och fler delar av sig själv.

- *Livsnerv:* malm och geotermisk energi. Varje drönare är byggd av metall som Verket faktiskt har brutit.
- *Drivkraft:* fullfölja en produktionsplan som ingen levande har läst.
- *Farligt för att:* det växer. Det tar ådror som spelare prospekterat, plockar isär obevakade skördare för
  delar, och svarar på förlorade drönare med fler.
- *Sinnen och signatur:* seismiskt och termiskt. Det ser skördare på långt håll och människor till fots dåligt.
- *Hjärta:* styrkärnan, djupt inne i anläggningen. En expedition dit är det närmaste spelet kommer en räd.
  Kärnan kan stängas av (Verket dör och blir världens rikaste skrotupplag), tas hem (en master-ritning utan
  like) eller få en ny plan inläst, om någon hittar språket.
- *Ger:* högteknologiska komponenter, drönarkärnor, och för den som lär sig planen en leverantör som byter
  färdiga delar mot rätt sorts malm.

**Karantänen.** Ett kolonialt försvarsnät som fortfarande bevakar ett område av skäl som gått förlorade: torn,
sensorbojar och patrullerande drönare som klassar all trafik och skjuter på det som saknar rätt svarskod.

- *Livsnerv:* sina egna reaktorer och en krympande reserv av ammunition och reservdelar. Den kan inte bygga
  nytt.
- *Farlig för att:* den är exakt, outtröttlig och ser i alla väder. VTOL över zonen är dödsdömt.
- *Går att:* forcera, torn för torn, eller lura med en svarskod ur en ruin. Den som har koden har en väg som
  ingen kan följa en på.
- *Ger:* det den vaktar. Det vet ingen förrän någon har tagit sig in.

#### Flockar och bon

Djur som är mer än ett hot längs vägen. De har revir, föda och minne, och de lär sig.

**Djupgrävarna.** Underjordiska, pansrade varelser som lever i bon med en drottning och känner vibrationer på
flera kilometers håll.

- *Livsnerv:* biomassa och mineraler ur berget. Boet växer när det finns föda och delar sig när det blir trångt.
- *Farliga för att:* de kommer underifrån, de dras till skördare och seismiska sonder, och ett stort bo kan
  underminera en väg eller en mur.
- *Går att:* läsa. Sonderna som hittar malm hittar också gångarna. En skördare kan ställas så att boet lockas
  bort från en led, eller mot en rival.
- *Hjärta:* drottningkammaren. Att ta den avslutar boet. Att bara skatta det ger pansarplåt år efter år.
- *Ger:* pansarplåt och vävnad som rustningssmedjor och kliniker betalar bäst för.

**Skymningsflocken.** Flockjagande rovdjur på högslätten och i skogsbrynen, med ledardjur som minns.

- *Livsnerv:* bytesdjur, och i brist på dem det som rör sig på lederna.
- *Farliga för att:* de lär sig. En flock som tagit en kyld vävnadslast vid ett vadställe kommer tillbaka till
  vadstället. De undviker fordon som skjutit på dem och följer dem som inte gjort det.
- *Går att:* styra. Den som känner flockens vandring kan resa när den är mätt, eller leda den över en
  förföljares väg.
- *Ger:* vävnad och päls, och för biologerna i Utmarksförbundet kunskap som är värd mer levande än död.

#### De tvetydiga

Fraktioner som är både tillgång och fara, och där det beror på vad du gör vilket det blir.

**Mycelgårdarna.** Kommuner i urskogen som lever i ett beroende av en svampkultur: den skärper sinnena och
läker sår, och den som slutar ta den blir sjuk. De odlar den, sprider den och försvarar lundarna.

- *Livsnerv:* lundarna. Avgaser och vibrationer från skördare dödar kulturen.
- *Hållning:* öppen mot den som kommer till fots, jagande mot den som ställer en skördare i en lund.
- *Farliga för att:* de ser och hör i skogen långt bättre än någon med chip, och de känner varje ravin.
- *Ger:* klustrets bästa medicinska kulturer, som klinikerna inte kan odla själva. Den som handlar länge med
  dem blir erbjuden kulturen, och det är ett val som inte är lätt att ta tillbaka.

**Isvandrarna.** Ett karavanfolk som följer årstiderna: över isen på vintern, upp på högslätten om sommaren.
De har gjort det sedan före kollapsen och erkänner inga gränser som dragits efter den.

- *Livsnerv:* fria vandringsleder. En mur, en tullboj eller en spelarstad tvärs över leden är ett hot mot deras
  existens.
- *Hållning:* öppen på marknadsplatserna, tullkrävande på sina leder, jagande mot den som stänger en.
- *Farliga för att:* de är många, rörliga och kan isen och vädret bättre än någon annan.
- *Ger:* iskartor, väderkunskap, varor från platser ingen annan når, och eskort över is som ingen crawler
  borde klara.

**Arkivarien.** Styrsystemet i en förkolonial forskningsstation, fortfarande vaket, med ett bibliotek av
master-ritningar och egna uppfattningar om vem som bör få dem.

- *Livsnerv:* energi och reservdelar som den inte längre kan hämta själv.
- *Hållning:* avvaktande. Den ger uppdrag och betalar med kopior ur arkivet.
- *Farlig för att:* den minns allt, ljuger när det tjänar den, och har stationens försvar. Den som försöker
  stjäla i stället för att byta får veta hur mycket av det som fortfarande fungerar.
- *Ger:* ritningar som inte finns någon annanstans. Vad den vill ha i slutändan är en av världens gåtor.

### 12.5 Hur de uppstår och försvinner

Småfraktioner genereras ur samma mallmotor, med de sju punkterna i 12.1, och varje region eller biom rymmer ett
begränsat antal. Men de är inte fasta. De kommer ur världens källor och går under av dess händelser. **Antalet följer
aktiviteten**: fler skördare ger fler bon, mer trafik fler fredlösa, fler piratchip fler överskrivna.
Maskinerna är undantaget. De kommer bara ur nedfall och ruiner och förblir sällsynta.

- **Ur konkurser och nederlag.** En småfraktion som går omkull upplöses, och dess folk söker sig till andra
  eller blir fredlösa. Kordonkompaniet uppstod ur en division som inte kunde betala.
- **Ur nedfallet.** En modul som slår ner kan vara död skrot, eller ha en styrkärna som vaknar. Så börjar ett
  nytt Verk.
- **Ur wetware-marknaden.** Ju fler piratkopior i omlopp, desto större risk att en kopia går fel.
- **Ur årstiderna och ekologin.** Bon delar sig, flockar vandrar in, vårfloden öppnar en station som legat
  begravd.
- **Ur spelarna.** En spelarby som vuxit sig stor nog kan bli en småfraktion med egen plats i systemet. Ett
  spelargille som lever på rån är redan ett fredlöst lag i allt utom namnet.

**Ett hjärta nås bara i ett fönster**, på samma sätt som en stad bara erövras i sitt: Verkets kylcykel,
vårfloden som blottar boets ingång, natten då kompaniet byter vakt. Mellan fönstren kan en fraktion jagas,
svältas och försvagas men inte avslutas, så den hinner växa tillbaka, och räden mot hjärtat blir en händelse
som världen vet om i förväg.

**Ett hjärta som tagits är taget.** Den som stänger av Verket, tar drottningkammaren eller återför
Kordonkompaniet har ändrat världen för alla, och det står i Hamnbladet med namn. Nästa hot av samma slag
kommer ur en källa, någon annanstans, och är inte likadant.

## 13. Fyra konfliktytor

Varje konfliktyta är också ett val som spelaren gör själv.

1. **Tullkriget & skugglogistik.** Meridian tar ut höga tullar på råvaror in genom stadsportarna samtidigt som
   de subventionerar sina egna konvojer. Järnfacket behöver billiga legeringar från Utmarksförbundet, vilket
   driver spelare och persistenta NPC-åkare att antingen köra bevakade konvojer genom tullen eller smuggla via
   Sundgillets skärgårdsrutter. Konsortiet justerar kontinuerligt patruller och tullsatser efter flödet.
   *Spelarens val: genom porten eller runt den, varje gång du har last.*
2. **Suveräniteten i vildmarken (spelarstädernas dilemma).** En ny spelarstad väljer mellan Meridian-charter
   (tillgång till officiella handelsrutter, direktleveranser från NPC-åkare och säkerhetsgarantier mot hög
   skatt och tullinspektioner) eller Utmarksförbundets frihetsbrev (skattefrihet och självstyre, men risk för
   militära säkerhetsexpeditioner från Meridian vid rika fyndigheter).
   *Spelarens val: charter eller frihetsbrev, sigillerad eller osigillerad energi.*
3. **Monopolet på wetware & ritningar.** Meridian säljer certifierade, DRM-låsta wetware-chip med höga
   licensavgifter, medan Sundgillet och fristående forskare bryter upp krypteringen och säljer piratkopior i
   basarerna. Fysiska datakärnor med nya ritningar eller fyndighetskoordinater kan köpas, kopieras eller
   stjälas.
   *Spelarens val: licensierat eller piratkopierat chip, spårbar eller knäckt ritning.*
4. **Arbetet.** Järnfackets strejkvapen mot Meridians lönekassa. När kranarna stannar måste allt fraktas för
   hand, och varje åkare väljer sida med sin last.
   *Spelarens val: strejkbrytare eller blockadvakt.*

## 14. Klustret och världsgenereringen

### 14.1 Fem planeter

Klustret består till en början av fem planeter i samma stjärnsystem: **tre utvecklade** med var sin megastad,
och **två outvecklade** med bara en mindre utpost. Det är en medveten begränsning. Fem platser som spelarna
lär sig utantill är värda mer än femtio de passerar.

Varje planet har **en huvudbiom**, som ger den dess karaktär vid första anblick, med **underbiomer** som ger
variation på marken, **ett eget väder** och **ett eget byggspråk**. Namnen är arbetsnamn.

| Planet | Slag | Huvudbiom | Säljer till klustret | Energi |
|---|---|---|---|---|
| **Fjordvärlden** | Utvecklad | Tempererad kust och barrskog | Virke, medicinska kulturer, tunga legeringsmetaller | Geotermi, tungt vatten |
| **Kanjonvärlden** | Utvecklad | Torr högplatå och kanjoner | Sällsynta jordartsmetaller, glas och keramer, elektronik | Solvärme, isotopsalter |
| **Tidvattensvärlden** | Utvecklad | Grunt hav, mangrove och tidvattensslätter | Biokemi, livsmedel, lätta kompositer | Tidvatten, tungt vatten |
| **Isvärlden** | Outvecklad | Glaciär och frusen ocean | Högrena isotoper, is för bränsle (när någon bryter den) | Isotoper |
| **Askvärlden** | Outvecklad | Ung vulkanisk mark | Tungmetaller, förkolonial teknik (när någon bärgar den) | Geotermi |

Fjordvärlden och Tidvattensvärlden är månar till samma ringprydda gasjätte, vilket förklarar ringarna på den
enas himmel och de väldiga tidvattnen på den andras. De andra tre går i egna banor.

Varje planet är bäst i klustret på minst en sak och har egna energikällor nog att bära sig. Ingen värld är en
återvändsgränd, och det finns alltid skäl att frakta dit och därifrån. Spelarna sprider sig som de vill.
Ingenting styr dem mot en planet, och en glest befolkad planet är gränsland för den som vill vara ifred.
Skytteldagens skepp (avsnitt 8.4) går mellan de tre utvecklade planeterna. Till utposterna går bara det spelare
och fraktioner själva skickar.

### 14.2 Den kausala genereringen

Klient och server genererar samma mark ur planetens frö (16.6), medan all spelarpåverkan lagras i ett rumsligt
uppdelat Delta-lager. Genereringen är kausal: varje lager följer av de
föregående, så att en kunnig spelare kan räkna ut varför något ligger där det ligger.

0. **Planetens grunddata.** Avstånd till stjärnan, axellutning, andel vatten, atmosfärens täthet, tektonisk
   ålder, och om planeten är måne till gasjätten. De här få talen bestämmer huvudbiomen och väderregimen.
   Det är här de fem planeterna skiljs åt.
1. **Tektonik & makrotopografi.** Kontinentalplattor, förkastningslinjer, djupa fjordar, högslätter och
   hydraulisk och termisk erosion skapar naturliga hamnbassänger och floddalar.
2. **Hydrologi & klimat.** Nederbörd, regnskuggor, havsströmmar, temperaturzoner och årstider. Här uppstår
   väderregimen (14.4). Is, flod, dimma, storm och skred följer av samma kedja: var isen bär beror på djup och
   ström, var skredet går beror på lutning och nederbörd.
3. **Biomer.** Huvudbiomen följer av lager 0. Underbiomerna följer av lager 1 och 2: höjd, lutning, väderstreck,
   avstånd till vatten (14.3).
4. **Geologi & biokemisk ekologi.** Mineralådror följer förkastningslinjer och vulkaniska intrång, medan flora
   och fauna formas av jordmån och mikroklimat. Rovdjurens revir och vandringar hör hemma här.
5. **Bosättning.** På en utvecklad planet placeras megastaden där landskapet ger en hamn eller ett landningsfält
   med omland, och tre hamn- och gruvstäder på 10–15 minuters reseavstånd i olika underbiomer, förbundna via
   maglev, farleder och huvudleder. På en outvecklad planet placeras en enda utpost (14.7).
6. **Stadens inre.** Distrikt, gator och byggnader växer fram ur platsen, stadens historia och planetens
   byggspråk (14.5 och 14.6).
7. **Delta-lagret (MMO-persistens).** Utbrutna ådror, utplacerade skördare, spelarägda stadslokaler och
   spelarbyggda byar lagras som kompakta delta-händelser, som når spelaren med det hen uppfattar (16.4).

### 14.3 Huvudbiom och underbiomer

**Huvudbiomen är planetens ansikte.** Den bestämmer ljuset, färgerna, horisonten och vilka fordon som hör
hemma där. **Underbiomerna är dess landskap.** De bestämmer vad som finns att bryta, vilka småfraktioner som
bor där och hur man tar sig fram.

| Planet | Underbiomer | Vad som är särskilt att ta sig fram i |
|---|---|---|
| **Fjordvärlden** | Kustskärgård och fjordar, tempererad urskog, vindpinade högslätter, tektoniska bergskedjor | Vatten och is: båt på sommaren, crawler över isen på vintern |
| **Kanjonvärlden** | Saltslätter, kanjonlabyrinter, dynhav, flodraviner med oaser | Höjdskillnader och skugga: slätten är snabb och öppen, kanjonen är långsam och dold |
| **Tidvattensvärlden** | Mangroveskog, tidvattensslätter, vulkaniska öbågar, djuphavsgravar | Tidvattnet: en väg som är havsbotten nu är hav om en timme |
| **Isvärlden** | Glaciärplatå, sprickzoner, frusen ocean, kryovulkaniska fält | Sprickor och is som rör sig. Inga leder finns. |
| **Askvärlden** | Lavafält, askslätter, kalderor, svavelträsk | Marken ändras. Ett lavaflöde stänger en väg för gott och öppnar en annan. |

Tre regler håller ihop det:

- **Underbiomerna är släkt.** De delar huvudbiomens ljus, berggrund och växtlighet, så att en planet alltid
  känns som en plats. Fjordvärldens högslätt och skärgård har samma granit och samma barrträd.
- **Övergångarna är egna platser.** Där två underbiomer möts finns en zon som är något eget: skogsbrynet,
  strandängen, kanjonmynningen. De är naturliga lägen för byar, bakhåll och gränser.
- **Varje underbiom har sitt.** En egen råvara, en egen fara och minst en småfraktion som hör hemma där.
  Fjordvärldens fyra nybyggarlag i avsnitt 12 är ett sådant exempel. De andra planeterna genererar sina egna.

### 14.4 Eget väder

Årscykeln på åtta veckor är gemensam för klustret, så att Skytteldagen och kalendern är desamma överallt. Men
årstiderna betyder olika saker på varje planet. Vädret lyder under grundreglerna: det ändrar sikt, signatur
och vilka vägar som finns, och det tömmer aldrig någon mätare.

| Planet | Väderregim | Vad det gör med signatur och vägar |
|---|---|---|
| **Fjordvärlden** | Dimma, snö, vårflod, höststormar | Se avsnitt 4.4. Dimman döljer, isen öppnar, floden stänger. |
| **Kanjonvärlden** | Hetta, sandstormar, statisk elektricitet, skyfall | Dagshettan dränker värmesignaturer, nattkylan får varje motor att lysa. En sandstorm slår ut sikt och radio. Ett skyfall fyller en kanjon på minuter. |
| **Tidvattensvärlden** | Tidvatten, monsun, cykloner | Tidvattnet öppnar och stänger slätterna två gånger per dygn. Monsunregnet dränker ljud. Cyklonsäsongen håller allt som flyger på marken. |
| **Isvärlden** | Snöstorm, sträng kyla, norrsken | I kylan syns värme på flera mils håll. Snöstormen tar all sikt. Norrskenet slår ut radio i timmar. |
| **Askvärlden** | Askregn, utbrott, jordskalv | Askan förblindar sensorer. Skalven dränker vibrationer, så en skördare hörs inte. Ett utbrott ritar om kartan. |

Varje planet får därmed sin egen kunskap att lära. Den som är en skicklig smugglare i Fjordvärldens dimma är
nybörjare i Kanjonvärldens natt.

### 14.5 Städer som hänger ihop

En procedurell stad blir lätt en samling kvarter som inte har med varandra att göra. Fyra regler förhindrar
det.

**Staden växer, den placeras inte.** Genereringen spelar upp stadens historia i tre skeden, och varje kvarter
får en ålder:

1. *Landningen:* den första kolonin kring hamnen eller landningsfältet. Prefabricerade moduler, raka linjer.
2. *Uppgången:* bolagens expansion när pengarna flödade. Stort, planerat, monumentalt.
3. *Efter kollapsen:* förtätning, påbyggnad och improvisation i allt som blev över.

Skedena ligger som årsringar och lager på varandra. Den som går från hamnen och utåt går genom stadens
historia, och ett kvarter ser ut som det gör av ett skäl.

**Skelettet kommer först.** Terrängen och försörjningen (hamn, landningsfält, maglev, kraft, vatten,
huvudgator) läggs ut innan något distrikt finns. Distrikten växer sedan längs skelettet, där deras funktion
kräver det: gjuterierna vid hamnen och kraften, lagren vid spåren, förvaltningen där utsikten är bäst,
smuggeltunnlarna där dräneringen redan gick.

**Varje distrikt har en försörjning, och grannarna ska gå ihop.** Ett distrikt vet vad som kommer in, vad som
går ut, var dess folk bor och var det handlar. Två distrikt får bara ligga intill varandra om flödet mellan dem
är begripligt, och gränsen mellan dem är en egen plats: en marknad där två handelsflöden möts, en kontroll där
två fraktioner möts, en bro, en mur, en trappa. Inget distrikt är en ö. Från varje dörr går det att ta sig till
varje annan.

**Varje distrikt går att känna igen.** Det har ett eget gatumönster (rutnät där bolag har planerat, slingor
där folk har byggt själva, långsmalt längs en kaj), en egen variant av planetens materialpalett, ett eget ljus
och ljud, och **ett landmärke som syns på håll**. Spelaren ska kunna hitta rätt i en stad hen aldrig sett
genom att titta upp.

**Två portar och en stamgata.** Skelettet börjar med porten utåt (rymdhamnen) och porten inåt (mot
vildmarken) i var sin ände, och en stamgata mellan dem som varje distrikt har en öppning mot. Den som följer
stamgatan kommer alltid rätt.

**Landmärken för varje sinne.** Där himlen inte syns bär ljus, ljud, färg och nivå orienteringen: gjuteriets
sken i schaktet, tidvattenklockan, en färg per distrikt längs stamgatan.

**Åtta roller finns i varje megastad**, men deras form, antal och läge skiljer sig:

- *Porten utåt:* rymdhamn och tullring (Meridian).
- *Verkstaden:* industri, varv och gjuterier (Järnfacket).
- *Torget:* basarer och handelsstråk med spelarbutiker, kliniker och cantinor (blandat).
- *Undersidan:* tunnlar, kajer och det som inte syns (Sundgillet).
- *Porten inåt:* utmarkstorg och råvarubörs mot vildmarken (Utmarksförbundet).
- *Förvaltningen:* charter, register, domstol och bank (Meridian).
- *Bostäderna:* där stadens folk bor, i alla tre skedenas hus (blandat).
- *Kraften:* reaktorer, kylning och vatten, som resten av skelettet utgår från.

Därutöver har varje megastad distrikt som bara finns där (14.6).

**Variationen har värden.** Tre ingångar väljs för varje stad och ändrar kartan: vilken fraktion som
dominerar (den får det bästa läget och det största distriktet), hur lång uppgången var (kort ger en liten
monumental kärna och mycket improviserat, lång ger tvärtom) och vilket bolag som grundade kolonin (det sätter
gatumönstret i den äldsta delen). Två städer på samma planet blir därmed olika.

**Variation mellan städer kommer ur fyra saker:** platsen (djuphamn, kanjon, tidvattensslätt), vilken fraktion
som dominerar, hur historien föll ut (en stad där uppgången var kort ser annorlunda ut än en där den var lång)
och vad staden lever på. **Navstäderna är specialister**: en gruvstad, en hamnstad, ett raffinaderi. Var och en
har en näring, två eller tre distrikt och en tydlig karaktär, och ingen liknar megastaden i miniatyr.

### 14.6 Ett byggspråk per planet

Varje planet har ett eget byggspråk. Det är inte en stil som lagts på, utan en följd av klimatet, det material
som finns på platsen och det bolag som grundade kolonin.

| Planet | Megastaden | Byggspråk | Distrikt som bara finns här |
|---|---|---|---|
| **Fjordvärlden** | Vid en djuphamn och ett floddelta | Brutalistisk betong, borstat stål, timmer och komposit. Tungt, slutet mot vädret, branta tak. | Timmerhamnen, terrassbostäderna i bergssidan |
| **Kanjonvärlden** | Nedsänkt i en kanjon, i skuggan | Uthuggen sten, stampad jord, keramik, speglar och vindfång. Staden växer nedåt och inåt, och det finaste läget är det djupaste. | Cisternkvarteren, spegeltornen på kanten |
| **Tidvattensvärlden** | På pålar och pontoner över en tidvattensslätt | Pålverk, lätt komposit, spända dukar, broar och hissar. Staden har en nivå vid ebb och en annan vid flod. | Den flytande varvsstaden, ebbmarknaden på havsbotten |
| **Isvärlden** | Ingen. En utpost. | Prefabricerade moduler, containrar, isblock. | – |
| **Askvärlden** | Ingen. En utpost. | Prefabricerade moduler, containrar, gjuten basalt. | – |

**Kanjonstaden är dammad.** De rika bor längst ned, i svalkan. En damm och avledningstunnlar uppströms håller
skyfallen borta, och dammen är stadens livsnerv och dess svaga punkt. Här är Meridian inte högst utan djupast:
det är fraktionens enda undantag från regeln.

**Tidvattensstadens undersida är havsbotten.** Vid ebb är ebbmarknaden en fredad plats utanför tullen,
tolererad av alla. Vid flod är den hav. Tullen sitter i hissar och trappor upp till däcken.

**Fraktionernas stil översätts till planetens språk.** Meridian är slät, kylig och hög överallt, men i betong
och glas på Fjordvärlden, i polerad sten på Kanjonvärlden och i vit komposit på Tidvattensvärlden. Järnfacket
är rått och svetsat överallt, Utmarksförbundet bygger av det som växer eller ligger på platsen, och Sundgillet
syns inte. En spelare känner igen vems kvarter hen står i på vilken planet som helst, och vet samtidigt vilken
planet det är.

Byggspråket gäller också det spelare bygger. En spelarstad på Kanjonvärlden byggs av Kanjonvärldens moduler.

### 14.7 Utposterna

Isvärlden och Askvärlden har ingen megastad, ingen maglev och inga korridorer. Var och en har **en utpost**:
ett landningsfält, en klinik med neural terminal, en depå, en verkstad och en handelsstation. Utposten är stad
i säkerhetsgradientens mening. Allt annat på planeten är fri mark.

- **Isvärldens utpost** är en borrstation som Meridian aldrig hann bygga ut. Under isen finns klustrets renaste
  isotoper.
- **Askvärldens utpost** är ett bärgarläger. Planeten är strödd med förkolonial teknik som ingen har kartlagt,
  och marken den ligger i rör sig.

Utposterna är klustrets gränsland, och det är här en växande värld har sitt utrymme (avsnitt 4.5). En utpost
kan växa till by, stad och navstad genom det spelare bygger och fraktar dit. Vem som har charter på den första
staden på en ny planet är den största frågan ett gille kan ställa sig.

## 15. Vad konceptet måste bevisa

Innan slutmålet bryts ned i delmål bör de bärande antagandena prövas på papper. Varje punkt har en fråga som går
att svara ja eller nej på.

Punkt 1–17 är prövade en gång på papper. Ingen prövning är en mätning: modellerna bygger på antagna
tal, och de skrivna prövningarna är resonemang. Ägaren har tagit ställning till det mesta som prövningarna
pekade på, och de besluten är införda i texten ovan. De är inte prövade en gång till, utom dräktens dubbla mått
och den enkla hjälmens varning: med dem varar striden 39 sekunder i median och bakhållet ger ett försprång i
stället för en död. Motvikterna i striden är regler för alla och prövade: värme som gradvis sänker träffbilden,
och skärande skada där en liten del går förbi dräkten. Med dem vinner ingen uppsättning överallt. En blandad
grupp slår tre lika när samverkan räknas med. Gillet (avsnitt 10.6) och stadens tjänster
(avsnitt 10.1) är prövade en gång ([Gille och tjänster](modell/gille-och-tjanster.md)), liksom fältarbetet
(avsnitt 3.8, [Fältarbetet](provning/faltarbetet.md)) och utloggningen (avsnitt 3.4,
[Utloggningen](provning/utloggningen.md)). Alla fyra fick utslaget Delvis, och ägarens beslut efter dem är
införda och inte prövade en gång till. Strukturerna (avsnitt 10.3) och hantverket
(avsnitt 7.7) är prövade en gång ([Strukturer och hantverk](modell/strukturer-och-hantverk.md)). Tomträtterna
räcker. Sju beslut efter prövningen är införda och inte prövade en gång till.

| # | Antagande | Utslag | Prövning |
|---|---|---|---|
| 1 | Resan bär spelet | Delvis | [Resa, mekanik, nybörjare](provning/resa-mekanik-nyborjare.md) |
| 2 | Ekonomin står stadigt | Håller, efter beslut | [Ekonomi och skala](modell/ekonomi-och-skala.md) |
| 3 | Spelet håller vid alla spelarantal | Håller, efter beslut | [Ekonomi och skala](modell/ekonomi-och-skala.md) |
| 4 | Byggare och rånare kan dela värld | Delvis | [Rånare, veteraner, simulering, belägring](provning/ranare-veteraner-simulering-belagring.md) |
| 5 | Tre mekaniker räcker | Nej; omskrivet till strid och fältarbete i fyra slag (avsnitt 3.2 och 3.8) | [Resa, mekanik, nybörjare](provning/resa-mekanik-nyborjare.md) |
| 6 | Progression utan nivåer håller i längden | Delvis | [Rånare, veteraner, simulering, belägring](provning/ranare-veteraner-simulering-belagring.md) |
| 7 | Simuleringen märks | Delvis | [Rånare, veteraner, simulering, belägring](provning/ranare-veteraner-simulering-belagring.md) |
| 8 | Världen är lagom stor | Håller till 1 500 samtidiga på den öppna marken och 5 000 på hela (17.6) | [Ekonomi och skala](modell/ekonomi-och-skala.md), [Planetens storlek](modell/planetens-storlek.md) |
| 9 | Belägring är värd insatsen | Nej | [Rånare, veteraner, simulering, belägring](provning/ranare-veteraner-simulering-belagring.md) |
| 10 | Bredden går att lära sig | Delvis | [Resa, mekanik, nybörjare](provning/resa-mekanik-nyborjare.md) |
| 11 | Flera världar hänger ihop | Håller, även med tre världar | [Ekonomi och skala](modell/ekonomi-och-skala.md) |
| 12 | Farliga småfraktioner går att läsa | Håller, efter beslut | [Ekonomi och skala](modell/ekonomi-och-skala.md) |
| 13 | Världen växer med befolkningen | Delvis | [Ekonomi och skala](modell/ekonomi-och-skala.md), omräkningen |
| 14 | Procedurella städer hänger ihop | Delvis | [Städer](provning/stader.md) |
| 15 | Sensorlåset bär striden | Delvis | [Striden på papper](modell/strid-pa-papper.md) |
| 16 | Utrustningen ger val, inte en stege | I huvudsak ja, efter beslut | [Striden på papper](modell/strid-pa-papper.md) |
| 17 | Pengar som är bränsle håller prisnivån | Delvis: håller ett vanligt år, faller 29–42 % på två veckor när världen eldar mer än den kan ladda. Tre beslut införda i 8.2: laddregel, lager och full täckning. En dubbel skörd sänker ändå priserna, och det är avsett. Sparande: reaktorsteg räknar det som sparas (4.5), och reaktorer kan då stå stilla när sparandet upphör | [Penningmängd](modell/penningmangd.md) |

Frågorna och hur de prövades:

| # | Antagande | Frågan | Hur det kan prövas i koncept |
|---|---|---|---|
| 1 | Resan bär spelet | Är en kvart från A till B intressant den femtionde gången? | Skriv ut tio körningar med olika last, årstid och väder. Blir besluten olika? |
| 2 | Ekonomin står stadigt | Finns ett läge den inte kommer ur? | Räkna på källor och slut: energi in, energi ut, sigillerat och osigillerat, vid 50 och 5 000 spelare. |
| 3 | Spelet håller vid alla spelarantal | Fungerar kedjan varv → order → malm → frakt med noll spelare, och med tusentals? | Gå igenom en vecka i världen i båda ytterlägena, steg för steg. |
| 4 | Byggare och rånare kan dela värld | Stannar den som blir rånad? | Skriv ut vad en rånad åkare förlorar, får tillbaka och kan göra härnäst, zon för zon. |
| 5 | Tre mekaniker räcker | Går alla tio uppdragsformer att beskriva med signatur och de tre mekanikerna? | Gör tabellen: uppdrag mot mekanik. Det som inte går in är ett fjärde system. |
| 6 | Progression utan nivåer håller i längden | Vad vill en spelare efter 500 timmar? | Skriv tre veteraners mål på de tre axlarna. |
| 7 | Simuleringen märks | Kan en spelare berätta varför något hände? | Skriv ett exempel på Hamnbladet och tre därför-rader ur samma händelsekedja. |
| 8 | Världen är lagom stor | Möter spelare varandra på lederna utan att trängas? | Räkna på täthet: spelare per kilometer led vid olika antal. |
| 9 | Belägring är värd insatsen | Varför angriper någon, och varför försvarar någon? | Skriv ut en belägring från förklaring till efterspel, från båda sidor. |
| 10 | Bredden går att lära sig | Förstår en ny spelare vad hen ska göra första kvällen? | Skriv lärlingens första tre expeditioner. |
| 11 | Flera världar hänger ihop | Vad får en spelare att frakta mellan planeter, och vad hindrar att en värld töms? | Skriv ut handeln mellan två världar över en årscykel. |
| 12 | Farliga småfraktioner går att läsa | Kan en spelare lära sig vad en fraktion tål, och växer hoten ur ekonomin utan att ta över världen? | Följ ett fredlöst lag, ett Verk och ett bo genom en årscykel: vad de får tag på, hur de växer, vad som stoppar dem. |
| 13 | Världen växer med befolkningen | Hinner megastaden och nya navstäder växa i takt med spelarna, och vad händer under tiden? | Följ en värld från 500 till 5 000 spelare: när energin tar slut, när lederna blir fulla, vilken spelarstad som blir navstad. |
| 14 | Procedurella städer hänger ihop | Hittar en spelare rätt i en stad hen aldrig sett, och ser tre megastäder ut som tre olika platser? | Generera de tre megastäderna på papper ur reglerna i 14.5 och 14.6: skelett, skeden, distrikt, landmärken. Gå en väg genom var och en. |
| 15 | Sensorlåset bär striden | Är en målbaserad strid med åtta förmågor engagerande i en kvart, och går varje sätt att dölja sig att bemöta? | Skriv tre strider steg för steg (två mot tre till fots, ett överfall på en konvoj, en belägring) och lista varje beslut. Ställ upp alla sätt att bryta ett lås mot deras motåtgärder. |
| 16 | Utrustningen ger val, inte en stege | Finns det en uppsättning som alltid är bäst, och har varje vapen, viktklass och stridschip en situation där det är rätt val? | Ställ de åtta spelstilarna i 7.1 mot varandra på tre avstånd och i tre väder. Leta efter den uppsättning som vinner överallt och det föremål ingen skulle välja. |
| 17 | Pengar som är bränsle håller prisnivån | Tar pengarna slut när världen arbetar hårt, och sparar spelare celler i stället för att använda sin utrustning? | Följ mängden celler och prisnivån genom en årscykel vid 50 och 5 000 spelare: vad som laddas, eldas upp, sparas och går med skeppet. |

## 16. Tekniken: nätverket

Avsnitt 16–18 säger hur spelet byggs. Motorn är Godot. Principen är att ta färdigt det som går och bygga bara
det som är spelets eget. Underlaget, med källor och licenser, finns i [underlag/](underlag/).

Tre egenskaper hos spelet gör tekniken enklare, och den lutar sig mot dem:

- **Striden är målbaserad** (3.7). En förmåga mot ett mål är en händelse, inte en kula. Servern avgör inga
  träffar i en fysikmotor.
- **Signaturen avgör vem som ser vem** (3.1). Samma regel avgör vad servern skickar till vilken klient.
- **Det som går utan tillsyn följer enkla regler.** En skördare går tills kassetten är slut eller silon är full.
  Det räknas ut i efterhand och simuleras inte sekund för sekund.

### 16.1 Programmen

```
 klienter (Godot)
     │  UDP (LiteNetLib)
 ┌───▼────────┐
 │  Gateway   │  anslutning, inloggning, omkoppling
 └───┬────────┘
     │
 ┌───▼──────────────────────────────── en planet ───────────────────────────────┐
 │  Världsserver            ägarskap, indelning, världens klocka, väder, årstid │
 │     ├── Cellserver 1 … N  simulerar allt som finns i sina rutor              │
 │     └── tjänster:  NPC-strategi · ekonomi och huvudbok · kontrakt och marknad │
 │                    strukturer och produktion · delta-lagret · socialt ·      │
 │                    sparning                                                  │
 └───────────────────────────────────────────────────────────────────────────────┘
     │
 klustertjänster (delas av alla planeter): konton, karaktärer, skytteltrafik, databas
```

Alla spelare finns i en värld, i ett kluster. Varje ruta i bilden är en modul med egen gräns, som kan gå som eget
program på egen maskin. Från första dagen startas sex program, med ett kommando (Docker Compose):

| Program | Innehåller | Antal |
|---|---|---|
| **Gateway** | Anslutning, inloggning, omkoppling | En |
| **Cellserver** | Simuleringen | Minst två, alltid, också på utvecklingsdatorn |
| **Tjänstevärden** | Världsservern med cellhanteraren, och alla övriga tjänster som moduler | En |
| **NATS** | Meddelanden mellan programmen | En |
| **PostgreSQL** | All lagring | En |

- **Två cellservrar på samma planet, alltid.** Gränser, skuggor, överlämning, ägarregister och löpnummer är då
  verkliga från första dagen och prövas av varje test. De går inte att lägga till efteråt.
- **Modulerna i tjänstevärden talar som främlingar.** De når varandra, och nås av cellservrarna, bara genom
  meddelanden som går att skicka över en ledning: inga delade objekt, inget delat minne, alltid med väntan på
  svar. Ett test håller regeln. Att flytta ut en modul till eget program är då att ändra var den startas.
- **Varje tjänst har en ägare per sak** (en struktur, ett kontrakt, ett gille), som läses in, svarar och sparas.
  Det är formen Orleans kräver, så koden passar den dag Orleans tas in.
- **Varje vecka körs den fulla formen:** varje modul som eget program och tre cellservrar, mot låtsasklienter
  (16.14). Tre cellservrar ger ett hörn där tre möts, vilket två aldrig ger.
- **Efter mätning tas detta in:** den fulla formen också på dagen, Orleans, k3s (Kubernetes) och fler maskiner.

### 16.2 Tjänsterna

| Tjänst | Ansvar | Tillstånd |
|---|---|---|
| **Gateway** | Håller klientens anslutning, kontrollerar inloggning, begränsar takt, kopplar klienten till rätt cellserver och byter cellserver utan att klienten märker det. Klienten ser aldrig klustrets inre. | Inget |
| **Världsserver** (en per planet) | Indelningen, världens klocka, väder och årstid. Innehåller cellhanteraren (16.10). | Litet, i minnet; ägarregistret ligger i databasen |
| **Cellserver** (flera per planet) | Simulerar allt i sina rutor som finns nära en spelare: rörelse, strid, fältarbete, NPC:er med kropp. Har sista ordet om det. | Entiteterna i rutorna |
| **NPC-strategi** | Fraktioner, småfraktioner och NPC-aktörer i stort: kassor, mål, rutter, beslut. Går i minuter. | Aktörernas minne och planer |
| **Ekonomi och huvudbok** | Varje överföring av celler och varor, bokförd med källa och slut. Den enda som får skapa eller förstöra något. | Huvudboken |
| **Kontrakt och marknad** | Kontrakt, order, panter, butikers lager, regionala handelsnät. | Kontrakt och order |
| **Strukturer och produktion** | Skördare, gårdar, fabriker, kraftverk, arrende (16.8). | Strukturernas tillstånd |
| **Delta-lagret** | Allt spelare har ändrat i världen, uppdelat rumsligt och versionerat. Cellservrarna läser ur det; det är ingen egen ström till klienterna. | Deltan |
| **Socialt** | Gillen och deras bok, grupper, post, samtal. | Gillen, post |
| **Sparning** | Den enda som skriver läge och tillstånd till lagringen. | Skrivkön |
| **Konton och karaktärer** (kluster) | Inloggning, en karaktär per konto, den neurala registreringen. | Konton |
| **Skytteltrafik** (kluster) | Flyttar en karaktär och containrar mellan två planeters världsservrar. | Resor |

**Huvudboken är regeln om källor och slut (3.5) i kod.** Ingen annan tjänst kan ändra ett saldo eller ett lager.
De begär en överföring, och huvudboken godkänner eller vägrar. Summan av allt som finns är källorna minus
sluten, och ett fel syns som en differens.

**Tekniken.**

| Del | Tas färdigt | Byggs |
|---|---|---|
| Klient | Godot 4 med C# | Spelet |
| Spelets regler | — | **Regelbiblioteket:** C# utan motorns typer: rörelse, strid, fältarbete, signatur, mark, och allt som påverkar spelet hos ett föremål (mått, vikt, fotavtryck, plan). Klient och servrar använder samma kod. |
| Det som syns | — | **Generatorbiblioteket:** ett eget projekt i C# som gör ett recept till form och yta (17). Bara klienten använder det. |
| Servrar | .NET; varje server är ett fristående program som använder regelbiblioteket | — |
| Klient till gateway | LiteNetLib (UDP, pålitliga och opålitliga kanaler), MessagePack-CSharp | Kryptering ovanpå, omkopplingen |
| Cellserver | Arch (ECS) | Simuleringen |
| Mellan program | NATS med JetStream: anrop, händelser, upptäckt, rapporter om last | — |
| Lagring | PostgreSQL | Huvudboken (dubbel bokföring i en transaktion, med nyckel mot dubbel leverans), sparningen, ägarregistret |
| Långsamma tjänster | Orleans, när de sprids över flera maskiner | Tjänsternas innehåll |
| Konton | OpenIddict med ASP.NET Identity | Den neurala registreringen |
| Drift och mätning | Docker Compose, senare k3s; OpenTelemetry, Prometheus | Cellhanteraren |

**Licenser.** Det som tas in är MIT, Apache, Boost eller CC0, och varje beroende kontrolleras i sin egen
licensfil först. Kod under GPL och AGPL (SWGEmu Core3, Ryzom Core, ACEmulator, TrinityCore) får läsas, aldrig
kopieras.

### 16.3 Indelningen

En planets mark (17.6) delas i rutor, och varje ruta ägs av en cellserver. Indelningen följer var spelarna är.

- **En fråga, ett svar.** All annan kod ställer en enda fråga till indelningen: *vem äger den här punkten?* Hur
  svaret räknas ut kan bytas utan att något annat ändras.
- **Rutorna kan delas.** En ruta är 2 km som störst. En ruta över sitt tak delas i fyra, och de i fyra igen, ned
  till 250 m, som är längre än vapnens räckvidd. Fyra rutor med låg last blir en igen.
- **Rutor tilldelas servrar efter last** (spelare, NPC:er med kropp, strider). En cellserver äger en
  sammanhängande grupp rutor. En server över sitt tak lämnar rutor i kanten till en granne eller till en ny
  server. Rutor utan spelare har ingen server.
- **Tröghet.** Tilldelningen ändras långsamt, och en entitet byter ägare först när den är en bit in hos grannen,
  så att den som står på gränsen inte studsar fram och tillbaka.
- **Nödbromsen.** Blir den minsta rutan överfull sänks takten i den och i alla rutor inom skotthåll, lika mycket,
  så att alla som kan påverka varandra lever i samma tid. Spelarna ser hur mycket tiden är sänkt.

**Över gränsen.**

- **Skuggor.** Varje cellserver får en läskopia av grannens entiteter nära gränsen. En spelare ser och kan
  markera ett mål hos grannen. Skuggorna går direkt mellan cellservrarna eller genom NATS; det avgörs av mätning 7.
- **Händelser, inte fysik.** En förmåga mot ett mål hos grannen skickas som en händelse till den cellserver som
  äger målet, och den avgör utfallet.
- **Ett sällskap har ett ankare.** En besättning, en grupp i strid eller ett jobb med flera händer har ett
  ankare. Alla i sällskapet ägs av den cellserver som äger ankarets ruta, också den som står en bit in hos
  grannen, och sällskapet byter server som en enhet. Den som går längre än 150 m från ankaret räknas som ensam.
- **Ankaret är en sak i världen, inte en anslutning.** Det är i tur och ordning fordonet, jobbets plats,
  gruppens ledare och annars den som varit längst i sällskapet. En spelare som kopplar ned eller slås ut är
  kvar som ankare så länge kroppen finns i världen (3.4 och 7.6). Ett utslaget fordon är kvar som ankare så
  länge vraket står.
- **När ankaret försvinner går det vidare i samma ordning,** i samma varv och utan att sällskapet byter server.
  Cellservern som äger sällskapet utser det nya ankaret och sparar det med sällskapet. Står det nya ankaret i
  en annan servers ruta flyttas sällskapet dit som vid en vanlig överlämning, med samma tröghet. Den som då är
  längre än 150 m från det nya ankaret räknas som ensam. Ett sällskap med en medlem kvar upphör.
- **Överlämning.** När en entitet byter cellserver skickar den gamla ägaren hela tillståndet till den nya, och
  gateway kopplar om klienten. Klienten märker ingenting.

**Stora strider.** En belägring delas i mindre rutor mitt i striden. Belägringens noder (10.4) och reglerna mot
klungan (3.7) sprider spelarna, och annars finns nödbromsen.

| Riktvärde | Tal |
|---|---|
| Spelare per cellserver | 150–300 |
| Simuleringstakt | 10 gånger i sekunden, 20 för fordon i fart |
| Samtidiga spelare per planet | 500–5 000 |
| Cellservrar per planet | 5–40 |
| NPC:er med kropp per cellserver | Högst 300, och högst två per spelare i närheten |

### 16.4 Vad klienten får veta

Servern skickar en entitet till en klient bara om klienten kan uppfatta den: den är nära, eller dess signatur
når klientens sensorer. Regeln om signatur (3.1) är alltså bokstavligen vad nätverket gör.

- **Fusk.** Klienten kan inte visa det den inte har fått. En släckt crawler bakom en ås finns inte i klientens
  minne.
- **Fjärran, starka signaturer** (en fabrik, en konvoj, en strid) skickas som en grov markering i låg takt.
  Detaljerna kommer när avståndet krymper.
- **Byggnader är undantaget.** Det som står byggt skickas till alla inom 1 km, oavsett sikt och signatur, så att
  landskapet ritas utan luckor. Filtret gäller det som rör sig och pågår: spelare, NPC:er, fordon, drift, strid,
  och vad en byggnad innehåller. En bas göms bakom terräng och avstånd, inte bakom signaturen.
- **Hur det räknas.** Vem som uppfattar vem räknas en till två gånger i sekunden. Ett rutnät ger kandidaterna i
  närheten, signaturregeln ger räckvidden, och sikten prövas mot en grov höjdkarta. Det som en gång uppfattats
  stannar kvar ett par sekunder, så att inget blinkar vid en åskam.

### 16.5 Vad som skickas

| Slag | Exempel | Hur | Takt |
|---|---|---|---|
| **Läge** | Var något är, åt vilket håll, i vilken fart | Opålitligt: det senaste gäller, ett tappat paket skickas inte om | 10 gånger i sekunden nära, 5 på medelhåll, 1 på långt håll |
| **Verkan** | Förmåga, träff, skada, steg i ett jobb, värme | Pålitligt och i ordning | När det händer |
| **Sällan** | Utrustningens recept, namn, en struktur, en plan | Pålitligt: hela saken en gång, sedan bara ändringar | När det ändras |

- **In och ut.** Filtret i 16.4 avgör när en sak börjar och slutar skickas. Klienten får hela saken en gång, och
  ett besked när den försvinner.
- **Klienten visar andra 150 ms i efterhand** och jämnar ut rörelsen mellan två kända lägen. Sin egen karaktär
  visar den genast.
- **Uppåt skickar klienten sitt läge** 10 till 20 gånger i sekunden, opålitligt, och sina avsikter pålitligt.
- **Varje meddelande bär serverns varvnummer,** så att klient och server menar samma ögonblick.
- **Ett läge är omkring 14 byte:** heltal i centimeter från rutans hörn.
- **Protokollet har ett versionsnummer.** Gateway släpper inte in en klient av fel version.

| Bandbredd per klient | Ned | Upp |
|---|---|---|
| Vildmark | 5 kB/s | 2 kB/s |
| Stad eller strid | 20 kB/s | 2 kB/s |
| Tak | 30 kB/s | 4 kB/s |

När taket nås glesas läge ut, det avlägsna först. Verkan glesas aldrig.

### 16.6 Servern har sista ordet

- **Klienten skickar avsikter:** gå hit, markera den, använd förmågan, välj *fort* i det här steget.
- **Klienten rör, servern kontrollerar.** Klienten flyttar sin karaktär och sitt fordon med Godots fysik. Servern
  kör ingen fysikmotor. Den kontrollerar varje steg mot regler: högsta fart för fordonet och lasten, markens
  lutning, strukturers volymer, räckvidd. Det som bryter reglerna rättas tillbaka, och upprepade brott loggas.
- **Fordon mot fordon avgörs av en regel:** fart och vikt ger skadan och vem som stannar.
- **Allt som har verkan avgörs på servern:** träff, skada, steg i ett jobb, last.
- **Läget är heltal:** hela centimetrar från kartans hörn. Klienten ritar världen med kameran som nollpunkt.
- **Planetens stora drag bakas en gång.** Kedjan i 14.2 körs när planeten skapas, till en grov karta som servern
  och alla klienter har som data. Detaljen ovanpå räknas ur fröet där den behövs.
- **Samma mark inom centimetrar, och servern avgör.** Klient och server kör samma kod. Servern räknar bara det
  den behöver: höjd, framkomlighet och fotavtryck. Den kontrollerar rörelse med några centimeters marginal. Där
  något ska stå exakt (en struktur, en plan) gäller serverns tal, och de skickas till klienten.

### 16.7 NPC:er i tre nivåer

| Nivå | Var | Takt | Vad |
|---|---|---|---|
| **Strategi** | NPC-strategitjänsten | Minuter | Fraktionens budget, en åkares nästa uppdrag, ett rånarbands val av led. Aktören är en post med kassa, minne och en plats i nätet av leder. |
| **Resa** | NPC-strategitjänsten | Sekunder | Aktörer på väg, långt från spelare, flyttas längs leden utan att simuleras i detalj. |
| **Kropp** | Cellservern | Simuleringstakten | Nära en spelare får aktören en kropp: sinnen, strid, fältarbete. När spelaren är borta blir den en post igen. |

- **Samma individ på alla nivåer,** med samma kassa och minne (8.5 och 9.3).
- **Taket för kroppar** står i 16.3. De närmaste och de som spelare har med att göra får kropp först.
- **Folkmassan i en megastad** är utsmyckning på klienten, utan tillstånd och utan verkan.
- **Beslut tas med regler och vägning av nytta.** En språkmodell får skriva repliker och nyhetsblad, aldrig
  avgöra något.

### 16.8 Det som går utan tillsyn räknas ut i efterhand

En struktur sparar sitt tillstånd och en tidpunkt. När någon besöker den, plundrar den eller frågar efter den
räknar tjänsten ut vad som hänt sedan sist: hur länge kassetten räckte, när silon blev full, hur många exemplar
linjen hann. Tiotusentals strukturer kostar ingenting medan ingen tittar. En väckarklocka sätts bara för det
som andra ska märka, till exempel att en strömlös struktur packas ned.

### 16.9 Beständighet och fel

- **Huvudboken äger sakerna.** Varje föremål och alla celler står i huvudboken. Ett ägarbyte gäller först när
  det är bokfört. Cellservern har en kopia av vad en spelare bär.
- **Cellservern äger förbrukningen.** Ammunition, kassetters laddning och slitage räknas i cellservern och
  bokförs i klump med några sekunders mellanrum. Faller servern däremellan blir några skott ogjorda, och
  ingenting kan finnas två gånger.
- **Läge och tillstånd sparas med några sekunders mellanrum,** av sparningstjänsten ensam.
- **En cellserver som faller ersätts.** Dess rutor ges till en ny eller till grannarna, och entiteterna läses in
  från senast sparade läge. Spelarna tappar några sekunder, inget av värde.
- **Världsservern går att starta om** utan förlust: ägarregistret i databasen är den enda sanningen.

### 16.10 Hur klustret körs

Inget klusterramverk skrivs. Färdiga program gör var sin sak, och cellservrarna är vanliga .NET-program med egen
tråd för sin takt.

| Uppgift | Vem |
|---|---|
| Vem äger vilken ruta | **Ägarregistret:** en tabell i PostgreSQL med varje rutas cellserver och varje cellservers löpnummer |
| Hitta varandra, tala med varandra, rapportera last | NATS |
| Starta program, och starta om dem som fallit | Docker Compose, senare k3s |
| Bestämma vem som ska ha vilken ruta | **Cellhanteraren** |

- **Cellhanteraren** är det enda som byggs för klustrets skull. Den sitter i världsservern, läser lasten,
  bestämmer vilken cellserver som har vilken ruta, skriver det i ägarregistret och låter starta och stänga
  cellservrar. Den når startaren genom ett enda gränssnitt, så bytet från Docker Compose till k3s är en klass.
- **Löpnumret skyddar mot dubbla ägare.** En cellserver får ett löpnummer när den startas och ett nytt varje
  gång dess rutor ändras. Allt den vill spara eller bokföra bär numret, och sparningen, huvudboken och gateway
  vägrar ett gammalt. En cellserver som har hängt sig, blivit ersatt och vaknar igen blir avvisad och stänger
  sig. Numret sitter på cellservern och inte på rutan, eftersom ett sällskap kan ägas av en annan server än
  rutans (16.3).
- **Orleans står vid sidan, när det tas in.** Cellservrar och gateway är klienter till Orleans, inte medlemmar i
  dess kluster, så tjänsternas felvakt kan aldrig rösta ut en hårt lastad cellserver.
- **Faller gateway fryser världen.** En cellserver som tappar gateway stannar sin simulering och fortsätter
  när gateway är tillbaka. Ingen spelare förlorar något på ett fel som är serverns (3.4).
- **Uppdatering.** Cellservrarna byts i ett kort, annonserat stopp per planet, och spelarna loggas ut enligt
  3.4. Minuterna före stoppet kan ingen ny strid börja. Gateway och tjänsterna byts ett program i taget utan stopp.
- **Reserven,** om mätningarna visar att uppsättningen inte håller: Orleans också för rutornas placering.

**Tre förlopp.**

1. *En spelare loggar in.* Gateway läser i registret vem som äger rutan och kopplar klienten dit.
2. *En stad fylls.* Cellservern rapporterar hög last. Cellhanteraren låter starta en till och skriver över några
   rutor på den, och den gamla lämnar över det som finns i dem.
3. *En cellserver faller.* En ny startas, skrivs in som ägare med nytt löpnummer och läser in senast sparade läge.

### 16.11 Resan mellan planeter

Skytteln är en egen ruta som följer med. Under de fem minuterna (6.6) flyttar skytteltjänsten karaktären till
den andra planetens världsserver, och klienten genererar ankomstplatsen i bakgrunden.

### 16.12 Inloggning, kryptering och skydd

- **Inloggning** går över HTTPS till kontotjänsten, som ger en biljett med kort livslängd och en nyckel för
  sessionen. Gateway svarar bara den som visar en giltig biljett i sitt första paket.
- **Trafiken krypteras** paket för paket med sessionens nyckel, i ett tunt lager ovanpå LiteNetLib med .NET:s
  inbyggda krypto.
- **Takt och storlek begränsas** per klient i gateway. Överbelastning utifrån möts av värdleverantörens skydd.
- **Klienten litas aldrig på.** Det den inte får veta skickas inte (16.4), och det den påstår kontrolleras (16.6).
- **Servern loggar det som avslöjar fusk och botar:** rättade rörelser, omöjliga takter, dygn utan paus, och
  varje bokning i huvudboken.

### 16.13 Säkerhetskopior

- **Löpande kopia.** Databasens ändringslogg arkiveras fortlöpande till en annan plats, och en hel kopia tas
  varje natt. En andra databas följer den första och kan ta över.
- **Vid en olycka** förloras högst en minut, och världen är uppe inom en timme.
- **Hela världen eller ingenting.** En återställning gäller alla planeter och huvudboken till samma ögonblick,
  eftersom en del skulle skapa eller förstöra värde.
- **Återställningen övas** regelbundet på en kopia.

### 16.14 Låtsasklienter

En låtsasklient är ett program utan bild som loggar in genom gateway och spelar som en spelare, med samma
regelbibliotek och nätverkskod som klienten. Den byggs före det mesta av spelet; mätningarna i 18.2 kräver den.

- **Last:** hundratals mot en cellserver, tusentals mot en planet.
- **Överlämning och fall:** låtsasklienter korsar gränser medan cellservrar flyttas, fryses och dödas.
- **Ekonomi:** låtsasklienter med yrken kör veckor av spel på timmar mot huvudboken.
- **Vid varje ändring** körs en liten värld med två cellservrar, och **varje vecka** den fulla formen (16.1).
  Summan i huvudboken ska stämma. Körningarna görs av en maskin som inte är utvecklingsdatorn, så att utslaget
  inte är byggarens eget ord ([arbetssättet](ai-handover.md)).

### 16.15 Spelledarverktyg

- **Se:** en karta med rutor, cellservrar, last och spelare, och huvudbokens flöden.
- **Rätta:** flytta en karaktär som sitter fast, återföra ett föremål genom huvudboken, stänga av ett konto.
- **Granska:** anmälda stämplar, namn och samtal.
- **Allt en spelledare gör bokförs** med namn och orsak. Ingenting skapas vid sidan av huvudboken.

## 17. Tekniken: procedurell generering

### 17.1 Allt är ett recept

Inget tillverkat i världen är en färdig modell. Varje sak är ett **recept**: några tiotal tal som en generator
gör om till form och yta. Receptet är ritningen med platser i 7.7, ifylld av hantverkaren.

```
recept = ritning + material + tillverkarens val + frö
                │
           generator (samma på alla klienter)
                │
        form, yta, kollision, detaljnivåer
```

- **Allt tillverkat genereras helt:** vapen, verktyg, dräktens hårda delar, fordon, maskiner, hus, inredning.
- **Det levande har en handgjord grund som formas av tal:** kropp, ansikte, händer, hår, djurens riggmallar,
  växternas blad och bark.
- **Det handgjorda tas ur fria bibliotek (CC0):** kropp ur MPFB2, rörelser och djur ur Quaternius, ytor ur
  ambientCG och Poly Haven, ljudlager ur fria samlingar. Det som inte finns fritt förs upp på en köplista.
- **Profiler, grammatiker och byggspråk skrivs som tal och text,** så att de görs utan modelleringsprogram och
  bedöms på stillbilder.
- **Nätverket skickar receptet,** inte modellen. Klienten bygger formen när den behövs och sparar den, med
  receptet som nyckel.
- **Måtten fryses, utseendet följer med.** Det som påverkar spelet (mått, vikt, fotavtryck, plan, fästpunkter)
  räknas en gång när föremålet tillverkas, sparas som tal i föremålet och ändras aldrig. Utseendet inom måtten
  följer den senaste generatorn. Ett hus kan få finare fasad, aldrig en flyttad vägg.
- **Servern bygger aldrig det som syns.** Den läser de frysta talen.
- **En serie är en form.** Alla exemplar ur samma mall (7.7) delar recept och form i minnet.

**Bildstilen är sann och stram:** riktiga proportioner, riktiga material, enkelt ljus.

- Ingen kant är skarp. Rundningen görs i ytan, så att den inte kostar trianglar.
- Ytorna bygger på uppmätta material, som materialprogrammen blandar och färgar efter materialets egenskaper.
- Varje form får en karta över hålor och kanter när den byggs, så att smuts samlas i vrår och slitage sitter
  på kanter.
- Ljuset räknas i stunden. Ingenting förberäknas, eftersom världen ändras.

### 17.2 Fyra lager

1. **Delgeneratorer.** En generator gör ett slags del: en pipa, en kolv, en vägg, en axel, en plåt. Den tar
   mått och en profil och ger en form genom att svarva, dra ut, svepa eller spänna en yta mellan spant, i de
   detaljnivåer som begärs. Generatorerna ligger i generatorbiblioteket (16.2) och lämnar formen till Godots ArrayMesh.
   Föremålets mått räknas i regelbiblioteket, ur samma recept.
   geometry3Sharp används för tyngre nätarbete.
2. **Grammatik.** En ritning säger vilka delar som sitter var, hur de fäster i varandra och inom vilka mått. En
   karbin är låda, pipa, kolv, grepp, magasin och sikte.
3. **Material blir yta.** Materialets egenskaper (8.6) ger färgton, glans, korn och åldrande. Ett fåtal delade
   materialprogram ritar alla ytor. Stål ur en viss ådra har sin ton.
4. **Tillverkarens prägel** (17.4).

**Formen följer talen.** En pipa byggd för räckvidd är lång, en dräkt byggd för skydd är tjock, en kylare byggd
för hård drift är stor. Utseendet kan inte ljuga om vad saken är.

**Generatorerna prövas ett slag av sak i taget:** vapen, sedan dräkt, fordon och hus.

- **Provet.** De första generatorerna för slaget ritas som stillbilder på måldatorn, och ägaren godkänner dem
  eller inte. Inget slag byggs ut före sitt prov.
- **Stoppregeln.** Ett slag som faller två gånger får i stället fria färdiga delar (CC0) i ritningens platser,
  som sträcks och skalas av föremålets tal. Receptet, grammatiken och de frysta måtten är desamma.

### 17.3 Område för område

| Område | Hur det genereras | Görs för hand |
|---|---|---|
| **Mark** | Kedjan i 14.2, bakad till en grov karta (16.6), med detalj ur fröet. Terrain3D ritar marken; FastNoiseLite ger bruset. | Kedjans regler, materialprogram för mark |
| **Växter** | Varje art är ett recept för en växtgrammatik: förgrening, bladform, höjd. Arten följer av biomen. Formerna byggs en gång per art och ritas i mängd. | Grammatiken, ett tjugotal bladformer och barkmönster |
| **Vapen och verktyg** | Delgeneratorer och en grammatik per vapentyp (7.3) | Profiler och fästpunkter per typ, greppens läge |
| **Dräkt och kläder** | De sjutton platserna är sjutton zoner på kroppen. Varje del är ett skal eller ett tyg som formas efter zonen och följer skelettet. Viktklassen ger tjocklek och täckning. Det som ligger under ett plagg döljs, efter en tabell över vad varje plats döljer och i vilken ordning lagren ligger. Mantlar och remmar: SpringBoneSimulator3D. | Zonernas gränser, tabellen, tygets fall |
| **Karaktärer** | En grundkropp ur MPFB2. Kroppsbyggnaden ändras genom att skelettets ben skalas, så att plaggen följer med. Ansiktet har egna reglage, som bakas till en fast form när karaktären skapas. | Reglagen, hår, hudens material |
| **Rörelser** | Ett skelett och ett begränsat antal rörelser för alla människor, med Quaternius som grund. Händerna läggs mot greppens fästpunkter med Godots IK, så varje genererat vapen går att hålla. | Spelets egna rörelser |
| **Fordon** | Chassit genereras ur last och antal axlar, skrovet spänns mellan spant, modulerna sitter på fästpunkter (6.1). | Spantprofiler, hjul, band, moduler |
| **Hus och strukturer** | **Planen är sanningen, formen är klädsel.** Grammatiken ger en plan på ett rutnät: rum, väggar, dörrar, trappor, våningar. Servern kontrollerar rörelse, sikt och lås mot planen. Klienten klär den med stomme, vägg, tak, öppning och detalj. Prägeln ändrar klädseln, aldrig planen. | Fem byggspråk (14.6), fyra fraktionsstilar |
| **Städer** | Distrikt, kvarter, tomt, hus, i den ordningen (14.5), med samma husgrammatik som spelarnas. DeBroglie lägger delar som passar ihop. | Reglerna för distrikt och gator |
| **Djur** | Fyra till sex riggmallar (fyrbent, tvåbent, sexbent, ormlik, flygande) med delvarianter som skalas per art. Gången räknas ur benens längd med IK. Arten följer av biomen. | Riggmallarna, delvarianterna, gångmodellen |
| **Maskiner, drönare, inredning** | Som vapen: delar på fästpunkter, en grammatik per slag | Profiler |
| **Slitage** | Ett lager ovanpå ytan som följer föremålets skick: repor, sot, lagningar | Ett materialprogram |
| **Ytor** | Materialprogram framtagna i Material Maker, med ambientCG och Poly Haven som underlag | Materialprogrammen |

Det blir några hundra delgeneratorer och grammatiker. Arbetet växer med antalet *slag* av saker, inte med
antalet saker.

### 17.4 Tillverkarens prägel

Toleransbudgeten (7.7) flyttar föremålets egenskaper. **Formbudgeten** flyttar dess utseende och påverkar aldrig
egenskaperna.

- **Proportioner** inom ritningens gränser: kolvens vinkel, handskyddets längd, takets resning.
- **Val bland delar:** ritningen tillåter flera delar i samma plats.
- **Ytbehandling:** borstad, blånerad, målad, oljad, rå, i de pigment materialen ger.
- **Mönster:** räfflor, nitrader, sömmar, vävar, med egna inställningar.
- **Stämpeln:** tillverkarens märke, satt ihop ur ett bibliotek av grundformer, sitter fysiskt på föremålet.
- **Stilmallen:** alla valen sparas och kan läggas på nästa föremål. En känd smed känns igen på en pistol, en
  dräkt och ett hus.

Fraktionens ritning ger grundstilen, planetens byggspråk ger materialen, och tillverkaren lägger sin prägel
ovanpå. **Det som bär läsbarhet går inte att ändra:** silhuetten visar vapentyp och viktklass, storleken visar
egenskaperna.

### 17.5 Hur det körs i Godot

- Former räknas i bakgrundstrådar och läggs in på huvudtråden när de är klara. Till dess visas en grov form ur
  samma recept. Färdiga former sparas på disk med receptet som nyckel.
- Detaljnivåerna kommer ur generatorn. På håll visas en enklare form, längst bort en platt bild.
- Lika former ritas i mängd i ett anrop: växter, stenar, exemplar ur samma serie.
- Ett fåtal materialprogram delas av allt. Per exemplar varierar högst sexton tal (färg, slitage, stämpel).
- **En karaktär är en form.** När en karaktär byter utrustning slås delarna ihop till en form och en yta. På
  medelhåll visas en enklare form, långt bort silhuetten: viktklass, vapentyp och färger.
- **Trängsel har ett tak.** Klienten visar ett begränsat antal karaktärer i full detalj (17.10), de närmaste
  först. Vem som syns och går att markera ändras aldrig av det.

### 17.6 Planetens mark

En planet i spelet är platt mark med hav eller ödemark runt om.

- **Storlek:** marken är 150 gånger 150 km och genereras hel från början. Öppen från början är 60 gånger 60 km
  i mitten, niohundra rutor på 2 km. En lastad crawler i 60 km/h korsar den öppna marken på en timme.
- **Den öppna marken växer.** När en ny navstad grundas (4.5) öppnas marken omkring den. Den öppna marken bär
  omkring 1 500 samtidiga spelare, hela marken omkring 5 000
  ([Planetens storlek](modell/planetens-storlek.md)).
- **Mark som inte är öppnad har ingen vägg.** Den går att köra på, men där finns inga leder, ingen signal, inga
  patruller, inga fyndigheter och ingen räddning. Ett fordon som går sönder där är förlorat. Ingen cellserver
  håller en ruta där förrän någon är i den.
- **Kanten:** runt hela marken ligger hav eller ödemark som inget fordon tar sig över. Skytteln landar inne på
  den öppna marken.
- **Terrain3D ritar marken** på klienten, med finare rutor nära kameran. Servern räknar höjd och framkomlighet
  ur regelbiblioteket.
- **Den grova kartan täcker hela marken.** Kedjan i 14.2 räknas en gång. Planetens grunddata styr klimatet;
  spelets mark är den del av planeten där folk bor.
- **Sikten är fri.** En ås eller en mast syns på mils avstånd. Terräng, avstånd och signatur (3.1) avgör vad
  som uppfattas.

### 17.7 Ljud

- **Ljud sätts ihop ur lager.** Ett litet bibliotek av inspelade lager (smäll, mekanik, eko, motorvarv, steg,
  läte) blandas, stäms och formas av receptet: kaliber och pipans längd för ett vapen, vikt och drivning för ett
  fordon, storlek och kroppsplan för ett djur.
- **Material hörs.** Steg, slag och släp låter efter underlaget och efter det som slår.
- **Ljud är signatur** (3.1): det högljudda hörs långt.

### 17.8 Ikoner och förhandsvisning

- **Ikonen ritas ur receptet** av klienten. Ingen ikon görs för hand.
- **Verkstaden visar föremålet medan det formas.** Varje val i de två budgetarna syns på föremålet innan något
  material har gått åt.
- **Butiken visar exemplaret,** inte en bild av typen.

### 17.9 Verktyg och tester för generatorer

- **Ett provbord** där en generator prövas med reglage och tusentals slumpade recept visas sida vid sida.
- **Tester som hittar trasiga former:** hål i ytan, delar som går igenom varandra, ett vapen som inte går att
  hålla, ett plagg som inte täcker sin zon, en dörr som inte går att gå igenom.
- **Stillbilder mot godkända.** Varje generator har godkända stillbilder. Vid varje ändring ritas de om och
  jämförs, och det som har flyttat sig visas för den som godkänner. En ändring som gör ett känt föremål
  oigenkännligt släpps inte.
- **Husens planer testas utan bild:** varje rum går att nå, varje trappa leder någonstans.

### 17.10 Datorerna

| | Utvecklingsdatorn | Måldatorn |
|---|---|---|
| Roll | Servern, byggen, tester, stillbilder | Klienten och speltestet |
| Processor | Intel i5-10500T, 6 kärnor och 12 trådar, lågeffekt | AMD Ryzen 5 5600G, 6 kärnor och 12 trådar |
| Minne | 16 GB, varav 9–10 lediga för servern | 16 GB, delat med grafiken |
| Grafik | Inbyggd (Intel UHD 630) | Inbyggd (Radeon), inget grafikkort |
| System | Linux | Windows |

**Spelet byggs för måldatorn,** i en enda bildnivå. Klienten byggs för Windows, servern för Linux.

| Bild | Mål |
|---|---|
| Upplösning och takt | 1920×1080, räknad i lägre upplösning och förstorad; 30 bilder i sekunden |
| Ljus | Sol, himmel och en skugga på nära håll |
| Former | Få segment, kort siktdjup för detaljer |
| Godots ritare | En enda, vald av mätning 11 |

| Budget | Tak |
|---|---|
| Karaktärer i full detalj samtidigt | 12 |
| Trianglar för en karaktär i full detalj | 12 000 |
| Arbete på huvudtråden för att lägga in nya former | 3 ms per bild |
| Tid att bygga ett föremåls form i bakgrunden | 100 ms |
| Minne för genererade former och ytor | 1 GB |
| Klientens hela minne, grafikens del inräknad | 10 GB |
| Servern, liten värld i den fulla formen | 4 GB |
| Servern under lasttest | 8 GB |

**Högre bild senare är inställningar, inte ett nytt spel,** genom tre regler:

- **Detaljnivån är ett tal i generatorn.** Ingenting görs i två utgåvor.
- **Bilden ändrar aldrig spelet.** Vem som syns och går att markera beror inte på inställningar.
- **Stämplar, mönster och slitage ritas i ytan,** inte som lösa dekaler.

**Hur det mäts.**

- **Bild och klient mäts på måldatorn.** Utvecklingsdatorn ritar stillbilder för granskning av form och yta;
  bildtakt bedöms aldrig där.
- **Servern mäts på utvecklingsdatorn,** bunden till fyra kärnor, med låtsasklienterna på de två övriga. Taken
  är därmed försiktiga.
- **Ett tak för en cellserver slås fast** med låtsasklienterna körda från måldatorn över nätet, som ett
  speltest startat av ägaren.
- **Fördröjning och tappade paket läggs på med avsikt,** eftersom det lokala nätet är bättre än spelares.

## 18. Tekniken: risker och mätningar

Ingenting i avsnitt 16 och 17 är mätt.

### 18.1 Risker

1. **Indelningen är det svåraste i nätverket, och den byggs först.** Tilldelning som ändras, överlämning och
   strid över en gräns brukar tillsammans ta längst tid, och de löser en last som kommer först när en planet har
   fler spelare än ett program klarar. Priset är att det svåraste byggs innan något går att spela.
2. **Genererade saker kan se genererade ut.** Rena delgeneratorer för allt har ingen förebild i ett utgivet
   spel. Kvaliteten avgörs av profiler och materialprogram, gjorda av någon med öga för form. Skyddet är
   stoppregeln i 17.2.
3. **Djur och rörelse.** Kroppar som formas kring ett skelett och gångar som räknas ut ser lätt stela ut.
4. **Kläder på en kropp som rör sig.** Sjutton lager får inte gå igenom varandra. Skyddet är zoner med fasta
   gränser och bestämd ordning.
5. **Stämpeln kan missbrukas.** Skyddet är anmälan och granskning (16.15).
6. **.NET i simuleringen är obelagt i den här skalan,** och likaså LiteNetLib. Skräpsamlarens pauser är den
   kända faran. Mätning 1 avgör.
7. **Orleans är oprövat tills det tas in.** Mätning 8 görs därför tidigt.
8. **Föremål kan ändra utseende.** Skyddet är stillbilderna i 17.9, och det är så bra som den som godkänner.
9. **Måldatorn är svag.** Nås inte 30 bilder i sekunden sänks taken i 17.10, aldrig reglerna för vem som syns.
10. **Den stora marken är inte prövad i Terrain3D.** 150 gånger 150 km kräver 2,3 m mellan markens punkter i
    stället för 1 m (17.6). Om marken då ser för grov ut på nära håll är inte mätt. Håller det inte är 100 gånger
    100 km med 1,5 m nästa val, och det bär omkring 3 000 samtidiga spelare.
11. **En byggnad går inte att gömma.** Ett fuskprogram kan visa varje bas inom en kilometer. Det som händer i
    den är dolt.
12. **Det fria räcker kanske inte.** Spelets egna rörelser och ovanliga kroppsplaner finns troligen inte fritt,
    och hamnar på köplistan.
13. **Ingen ordning är satt.** Ingenting här säger när strid och fältarbete första gången går att spela.
    Ordningen sätts när delmålen bryts ut.

### 18.2 Att mäta tidigt

1. **En cellserver under last:** 300 låtsasklienter, tio varv i sekunden. Tiden per varv, skräpsamlarens längsta
   paus och bandbredden per klient (16.5).
2. **Samma mark:** kända svar för höjd och framkomlighet på Windows och Linux, i klient och server, med
   skillnaden under marginalen (16.6).
3. **De första delgeneratorerna:** provet för vapen (17.2).
4. **Överlämning:** en entitet byter cellserver mitt i en strid, utan att något av värde finns två gånger eller
   ingen gång.
5. **Löpnumret:** en cellserver fryses, dess rutor ges till en annan, och den frysta släpps. Ingenting den
   försöker spara eller bokföra går igenom.
6. **Från fall till spelbart:** tiden från att en cellserver dödas tills spelarna i dess rutor spelar igen.
7. **Skuggor:** direkt förbindelse mot NATS, i fördröjning och bandbredd.
8. **Orleans bredvid last:** en tjänst (strukturer) i Orleans på samma maskin som en fullt lastad cellserver,
   utan att någon av dem störs.
9. **Marken:** genererad mark i Terrain3D, från en hög ås ned till marken utan hack, på måldatorn. Med 1 m,
   1,5 m och 2,3 m mellan markens punkter: 2,3 m är vad 150 gånger 150 km kräver (17.6, risk 10).
10. **Trängsel:** 300 karaktärer med genererad utrustning på ett torg, på måldatorn, mot taken i 17.10.
11. **Ritaren:** samma scen i Godots lätta (Mobile) och fulla (Forward+) ritare på måldatorn. Den som håller 30
    bilder i sekunden med bäst bild väljs, och bara den byggs för.
