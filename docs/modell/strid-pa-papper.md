# Striden på papper

Prövning av punkt 15 (*Sensorlåset bär striden*) och punkt 16 (*Utrustningen ger val, inte en stege*) i
[spelkonceptet](../spelkoncept.md), avsnitt 15. Den består av en räknemodell och tre strider skrivna steg för
steg.

- Modellen: [`stridsmodell.py`](stridsmodell.py), körs med `python3 docs/modell/stridsmodell.py`.
- Utdata som den här texten citerar: [`utdata-strid.txt`](utdata-strid.txt).

## Vad modellen är och inte är

Modellen ställer de åtta spelstilarna i avsnitt 7.1 mot varandra, en mot en, på tre avstånd (20, 100 och
300 m) och i tre väder (klart, dimma, storm): 252 strider. Den räknar lås, signatur, skydd, rörelse, skada
mot dräkt och kropp och de flesta chipförmågorna. Dessutom räknar den på hjälmen, klungan och på utrustning
som är 50 % bättre.

**Alla tal är antaganden.** Inget vapen har en bestämd skada i konceptet, så modellen kan inte säga vilket
vapen som är för starkt. Den kan säga vad som följer av reglernas form, och vilka slutsatser som står sig när
talen ändras. Den räknar med väntevärden utan slump, med ett enda avstånd mellan två sidor och utan annan
terräng än "i skydd" eller "i det öppna". Båda sidor vet om varandra från början. Dräktmodulerna (rök,
kylpuls) är inte med. Flank, höjd och bakhåll prövas därför i de skrivna striderna och inte i modellen.

## Svaren i korthet

| Punkt | Svar |
|---|---|
| 15. Sensorlåset bär striden | **Delvis.** De skrivna striderna ger många verkliga beslut, och nästan varje sätt att bryta ett lås har en motåtgärd. Men i modellen avgör låset för lite: det är klart på några sekunder, och sedan vinner den som gör mest skada. |
| 16. Utrustningen ger val, inte en stege | **Nej, inte ännu.** En uppsättning (Anfallaren) vinner 53 av 63 möten och är bäst i sju av nio lägen. Närstridsvapnen används aldrig. Avvägningarna i 7.3 verkar före och efter striden men inte i den. |

## Fynd

### Fynd 1. Striden blir för kort med rimliga tal

Med modellens tal varar en strid i median 19 sekunder, och bara 17 % hamnar inom de beslutade 30–90
sekunderna. Halverad skada ger median 30 sekunder och 54 % inom målet.

**Följd:** För att en strid ska vara 30–90 sekunder måste en medeldräkt tåla omkring 25–30 sekunder
välriktad eld från ett vapen på dess bästa avstånd. Det är ett tal att bygga vapen och dräkter efter.

### Fynd 2. Låset avgör för lite när striden väl har börjat

Ett lås på 100 m är fullt efter ungefär fem sekunder. Resten av striden är skadeutbyte. Dubbel eller halv
låsfart ändrar inte vem som vinner (del E: Anfallaren har 53 vinster i båda fallen).

Det här är en verklig spänning mellan två beslut: *striden avgörs före första skottet* och *striden varar
30–90 sekunder med dräkten som tar skadan först*. Ju mer dräkten tål, desto mindre betyder det vem som låste
först.

**Förslag att ta ställning till:**

- **Signaturen sätter ett tak för låsets kvalitet**, inte bara dess fart. Ett svalt, tyst mål på långt håll
  går aldrig att låsa bättre än till exempel 60 %, så länge det inte skjuter. Då betyder signaturen något
  under hela striden.
- **Första salvan mot ett mål som inte har låst tillbaka gör mer skada.** Bakhållet får ett försprång som
  syns i siffrorna.
- **Låset sjunker när den som låser blir träffad.** Den som tar eld tappar sitt lås, så att den som sköt
  först behåller övertaget en stund.

### Fynd 3. Anfallaren vinner nästan överallt

| Spelstil | Vinster av 63 | Bäst i |
|---|---|---|
| Anfallare | 53 | Alla lägen på 20 och 100 m, och 300 m i storm |
| Bålverk | 49 | 300 m i klart väder |
| Störare | 36 | – |
| Prospektör i fält | 33 | – |
| Prickskytt | 27 | 300 m i dimma |
| Skugga | 19 | – |
| Pansarjägare | 18 | – |
| Sjukvårdare | 17 | – |

Del F tar bort en sak i taget för att se vad som bär:

- Utan *Rusning* faller Anfallaren från 53 till 41. Det är den enskilt största orsaken.
- Utan *Nödlagning* och *Adrenalstyrning*: 45. Utan *Riktad laddning*: 51.
- Lägre skada på kulsprutepistol och hagelgevär ändrar nästan ingenting (52 och 53).
- Bålverket i medeldräkt har fortfarande 46 vinster. Det är alltså kulsprutan som bär, inte den tunga dräkten.
- Sänks de korta vapnen och tas Nödlagningen bort går Bålverket om (52 mot 44). Någon vinner alltid stort.

**Vad det betyder:** Ingen enskild justering löser det. I en öppen strid där båda vet om varandra vinner den
som gör mest skada per sekund och kan ta sig till sitt avstånd. Det som enligt 7.3 ska kosta (vikt,
signatur, celler, ammunition) kostar före och efter striden, inte i den.

**Förslag:**

- ***Rusning* behöver en motåtgärd.** Den är den enda förmåga som bryter eller fryser lås utan att något
  svarar på den (se tabellen nedan). Förslag: *Nedhållande eld* och *Spärreld* stoppar en rusning.
- **Att röra sig i det öppna under eld ska kosta mer.** I modellen kostar det bara skyddet. Förslag: den som
  springer mot någon som har fullt lås tar extra skada, så att avståndet är värt något.
- **Långa vapen ska vinna på långt håll med marginal.** Prickskytten vinner bara sex av sju på 300 m i klart
  väder, där hen borde vara ohotad.
- Sjukvårdaren, Pansarjägaren och Störaren ska vara svaga en mot en. Deras värde ligger i gruppen och mot
  fordon, vilket modellen inte prövar. Skuggan ska förlora en strid som börjar öppet.

### Fynd 4. Närstridsvapnen används aldrig

Klinga och kraftverktyg avfyrades inte i någon av de 252 striderna. Ingen hinner fram, och den som har ett
skjutvapen har ingen anledning att försöka. Robotvapnet användes inte heller, vilket är avsett: det är till
för fordon.

**Förslag:** Skriv ut att närstrid hör hemma där striden börjar på noll avstånd (tunnlar, ruiner, stadens
undersida, ombord på fordon) och före striden, som *Tyst nedläggning* mot ett mål som inte har upptäckt dig.
Kraftverktyget är i första hand ett verktyg.

### Fynd 5. Sensorhjälmen är inget val, den är ett måste

Ett precisionsgevär i bakhåll gör omkring 99 i skada på tre sekunder mot ett mål i det öppna med enkel
hjälm. Det är hela den lätta dräkten och kroppen, 71 % av en medeldräkt och 50 % av en tung. Med
sensorhjälm, som varnar medan låset byggs, hinner målet i skydd och tar 11–22 %.

Skillnaden mellan att dö och att bli skråmad är för stor för att någon ska välja den enkla hjälmen.

**Förslag:** Gör varningen graderad. Varje hjälm varnar vid en viss låsnivå (en enkel vid 80 %, en
sensorhjälm vid 30 %), och sensorhjälmens pris i signatur ska vara så stort att den som bär den blir låst
märkbart fortare.

### Fynd 6. Reglerna mot klungan fungerar, men ytvapnen gör för mycket

Trettio i klunga mot färre i spridda grupper om fem:

| Regler | Mot 24 | Mot 20 | Mot 15 |
|---|---|---|---|
| Inga | Klungan vinner, 9 kvar | Klungan, 13 kvar | Klungan, 18 kvar |
| Bara: klungan syns | De spridda, 11 kvar | De spridda, 6 kvar | Klungan, 5 kvar |
| Bara: delat lås sämre | Klungan, 18 kvar | Klungan, 22 kvar | Klungan, 26 kvar |
| Bara: ytvapen | De spridda, 16 kvar | De spridda, 10 kvar | Klungan, 10 kvar |
| Alla tre | De spridda, 16 kvar | De spridda, 9 kvar | Klungan, 15 kvar |

- Utan regler vinner antalet alltid, som väntat.
- **Att klungan syns är den regel som gör mest nytta.** Den ensam låter 20 spridda slå 30 i klunga.
- **Att delat lås är sämre hjälper klungan**, tvärt emot avsikten. Regeln drabbar båda sidor lika, och då
  väger antalet tyngre. Den måste skrivas så att den drabbar stora grupper mer än små.
- **Ytvapnen avgör slaget på 10–20 sekunder.** Det är för fort. Riktningen är rätt, styrkan är för hög med
  modellens tal.
- Två mot en i antal vinner fortfarande. Det är rimligt: reglerna ska ge den mindre sidan en chans, inte
  göra antal värdelöst.

Den fjärde regeln, flera noder att hålla, går inte att räkna i den här modellen. Den prövas i den skrivna
belägringen nedan.

### Fynd 7. Hälften bättre utrustning är mycket en mot en och lite mot två

| Möte | Utfall |
|---|---|
| Standard mot standard | Jämnt |
| Veteran med 50 % bättre vapen mot en nybörjare | Veteranen vinner med 33 % kvar |
| Veteran med 50 % bättre vapen och dräkt mot en nybörjare | Veteranen vinner med 49 % kvar |
| Samma veteran mot två nybörjare | Nybörjarna vinner med 50 % kvar |
| Samma veteran mot tre nybörjare | Nybörjarna vinner med 78 % kvar |

En nybörjare har ingen chans ensam mot fullt utrustad veteran, men två nybörjare vinner klart. Den flacka
maktkurvan håller i den meningen att antal slår utrustning. Beslutet om 50 % går att leva med, så länge
det gäller ett fåtal föremål och inte hela uppsättningen på en gång.

## Lås och motåtgärder

| Sätt att bryta eller hindra ett lås | Motåtgärd | Håller? |
|---|---|---|
| Skydd | Flank, *Riktad laddning*, granatkastare, kraftverktyg på nära håll | Ja |
| Rök | *Sensorpuls*, *Lyssna i marken*, ytvapen in i röken, vänta ut den | Ja |
| Dimma, storm, natt | Gå närmare, *Sensorpuls*, *Lyssna i marken* | Ja |
| *Släck* | *Märk*, *Beräknad bana*, nära håll | Ja, men bara Prickskytten har *Märk* bland exemplen |
| *Störning* | *Beräknad bana*, ett nytt lås | Ja |
| *Kylpuls* | De fyra andra kanalerna | Ja |
| Stänga av allt och stå still | *Sensorpuls*, nära håll, *Jägarsinnets* spår | Ja |
| Avstånd, ur räckvidd | Fart, fordon, längre vapen | Ja |
| *Rusning* (lås står stilla under förflyttning) | **Ingen** | **Nej** |
| *Nedhållande eld*, pulsvapen (sänker låsfart) | Skydd, flytta sig | Ja |

## Tre strider steg för steg

Varje beslut är numrerat. Tiderna kommer ur modellens tal.

### Strid 1. Två mot tre till fots

*Läge:* Två spelare (Prickskytt och Anfallare) bär en datakärna genom urskog i dimma. Tre fredlösa
(karbiner, medeldräkt, enkla hjälmar) ligger i bakhåll på en höjd.

1. **Upptäckten.** Prickskyttens sensor ger tre svaga värmeutslag på 250 m. I dimma går inget lås att få
   över 200 m, åt något håll. *Beslut 1: gå runt, vänta eller ta striden.* De tar striden.
2. **Uppställningen.** *Beslut 2: var.* Prickskytten väljer en rotvälta på 180 m: inom låsbart avstånd,
   utanför karbinernas bästa. *Beslut 3: dela på sig.* Anfallaren går mot flanken i en bäckfåra, vilket tar
   en minut under tystnad.
3. **Låset.** Prickskytten markerar. Mot stilla mål i dimma tar fullt lås omkring tio sekunder. *Beslut 4:
   skjuta på halvt lås eller vänta.* De fredlösa har enkla hjälmar och varnas inte. Hen väntar.
4. **Första salvan.** *Riktat skott* tar hela dräkten på den första. Skottet röjer Prickskytten. Två karbiner
   låser tillbaka på omkring fyra sekunder. *Beslut 5: stanna i skydd och fortsätta, eller flytta.*
5. **Motdraget.** De fredlösa kastar rök och går framåt. *Beslut 6: Sensorpuls (lås genom röken, men röjer
   läget för alla), flytta, eller vänta.* Hen använder pulsen och får fem sekunders eld.
6. **Flanken.** Anfallaren är framme. *Beslut 7: Rusning rakt in, eller vänta på att de fredlösa binds av
   Prickskytten.* Hen rusar, och från sidan räknas inte deras skydd. Två går ner på omkring tio sekunder.
7. **Slutet.** Den tredje stänger av allt och springer. *Beslut 8: förfölja med Märk, eller säkra kärnan.*

*Längd:* två minuters förberedelse, omkring 45 sekunders eldstrid. *Åtta beslut*, varav fyra före första
skottet. Knapptryck under eldstriden: ungefär ett var femte sekund.

*Vad striden visar:* Förberedelsen bär upplevelsen, och den enkla hjälmen är det som gör bakhållet möjligt
(fynd 5). *Luckor:* Det står inte hur spelaren ser att hen är i skydd och från vilket håll skyddet gäller.
Det står inte om egna ytvapen skadar kamrater.

### Strid 2. Överfall på en konvoj

*Läge:* Fyra spelare (Pansarjägare, Störare, Skugga, Sjukvårdare) ska ta lasten ur en crawler med två
eskortfordon på en huvudled genom en kanjonmynning, i korridor.

1. **Valet av plats.** *Beslut 1: var.* Kanjonmynningen tvingar konvojen att sakta in, och väggarna ger
   skydd. Korridoren betyder att patrullen kommer. *Beslut 2: hur lång tid de ger sig.* De sätter fyra
   minuter.
2. **Förberedelsen.** Skuggan forcerar en relämast så att larmet fördröjs. Det tar tre minuter och höjer
   signaturen. *Beslut 3: tyst och långsamt, eller fort och hört.*
3. **Stoppet.** Pansarjägaren låser crawlern. Ett varmt fordon ger fullt lås på två sekunder. *Beslut 4:
   robot mot drivningen (kostar som en veckas arrende, stoppar säkert) eller Riktad laddning på vägen
   (billig, kräver att någon står nära).* Hen skjuter roboten.
4. **Eskorten.** Vapentornen låser Pansarjägaren direkt, eftersom en robot syns på flera kilometer. Störaren
   bryter ett lås och slår ut det ena tornet med pulsvapnet. *Beslut 5: vilket torn.*
5. **Besättningen.** Skytten och två vakter kliver ur. *Beslut 6: slå ut dem eller hålla dem nere.* Målet är
   lasten, så Sjukvårdarens karbin håller dem i skydd medan Skuggan går mot lastluckan.
6. **Lasten.** Luckan forceras och två lådor lastas om. Det tar en och en halv minut, och under tiden står
   alla stilla och syns. *Beslut 7: ta en låda till, eller gå.* Patrullen är trettio sekunder bort.
7. **Reträtten.** *Beslut 8: vilken väg.* De som bär lådor är tunga och långsamma.

*Längd:* tio minuters förberedelse, fyra minuters överfall, varav omkring en minuts eldstrid. *Åtta beslut.*

*Vad striden visar:* Alla tre kärnmekanikerna används i samma händelse, och klockan (patrullen) ger
spänningen mer än eldstriden. Sjukvårdaren, Störaren och Pansarjägaren, som är svaga en mot en, är de som
gör överfallet möjligt. *Luckor:* Strid mot och från fordon är inte beskriven i 3.7 utöver "samma regler".
Det saknas vad ett fordon tål, vad besättningen kan göra inifrån och om passagerare kan skjuta under färd.
Kalkylen behöver också gå ihop: två lådor måste vara värda mer än en robot.

### Strid 3. Belägring av en spelarstad

*Läge:* Fyrtio angripare mot tjugofem försvarare under stadens tretimmarsfönster. Tre noder ska hållas
samtidigt i tio minuter: kraftstationen, slussen och relämasten.

1. **Uppdelningen.** *Beslut 1 (ledarna): hur fyrtio delas på tre noder.* En klunga på fyrtio tar en nod
   lätt men kan inte hålla tre. De väljer 15, 15 och 10.
2. **Försvararnas svar.** *Beslut 2: försvara alla tre tunt, eller två ordentligt.* De väljer två, med tolv
   på varje, och en rörlig grupp.
3. **Framryckningen.** Femton angripare över öppen mark är en stor signatur, och försvararna låser dem på
   långt håll. *Beslut 3 (varje grupp): rök och fort, eller spritt och långsamt.*
4. **Noden.** Vid kraftstationen står femton mot tolv i skydd. Försvararnas två granatkastare straffar den
   som står tätt. *Beslut 4 (varje spelare): var jag står, vem jag markerar.* Gruppledarens *Eldledning*
   räcker till fem.
5. **Den tomma noden.** Relämasten tas utan strid. *Beslut 5 (försvararna): skicka den rörliga gruppen eller
   låta den gå.* Går två noder samtidigt är klockan igång.
6. **De utslagna.** Den som går ner har tre minuter på sig att bli rest. Den som dör rekonstrueras i en
   allierad stad och har tio minuters neural chock. *Beslut 6: resa kamrater eller hålla linjen.*
7. **Utgången** avgörs av om försvararna kan bryta en av två noder inom tio minuter.

*Längd:* en kväll, med många eldstrider på under en minut vardera. *Sex slags beslut*, de flesta hos
gruppledare.

*Vad striden visar:* Regeln om flera noder är den som faktiskt delar klungan. Den enskilde spelarens beslut
är få och enkla, vilket passar en målbaserad strid med många deltagare. *Luckor:* Tio minuters neural chock
betyder att en spelare som dör tidigt är ute ur en stor del av slaget. Det behöver bestämmas om det är
avsett. Det står inte heller hur många noder en belägring har eller hur länge de ska hållas.

## Sammanfattning av vad som behöver ändras

| # | Ändring | Från |
|---|---|---|
| 1 | En medeldräkt ska tåla 25–30 sekunder välriktad eld | Fynd 1 |
| 2 | Signaturen ska betyda något under hela striden, inte bara för låsets fart | Fynd 2 |
| 3 | *Rusning* behöver en motåtgärd, och rörelse i det öppna under eld ska kosta | Fynd 3 |
| 4 | Närstridens plats ska skrivas ut | Fynd 4 |
| 5 | Hjälmens varning ska vara graderad | Fynd 5 |
| 6 | Regeln om delat lås ska drabba stora grupper mer än små, och ytvapnen ska vara svagare än i modellen | Fynd 6 |
| 7 | Strid mot och från fordon ska beskrivas | Strid 2 |
| 8 | Belägringens noder och neural chock under belägring ska bestämmas | Strid 3 |
| 9 | Gränssnittet ska visa skydd och dess riktning, och det ska stå om ytvapen skadar egna | Strid 1 |

## Beslut

Ägaren har tagit ställning till alla nio. Besluten är införda i konceptet, men modellen är inte körd om med
dem.

| # | Beslut | Var i konceptet |
|---|---|---|
| 1 | En medeldräkt tål 25–30 sekunder välriktad eld i skydd och omkring tio i det öppna | 3.7 |
| 2 | Signaturen sätter låsets tak, första salvan mot ett mål som inte låst tillbaka gör mer, och den som träffas tappar lås | 3.7 |
| 3 | Nedhållande eld stoppar *Rusning*, öppen mark under eld kostar, och varje vapen äger sitt avstånd | 3.7, 7.1, 7.3 |
| 4 | Närstrid är trång och tyst: för noll avstånd och för mål som inte har upptäckt dig | 3.7, 7.3 |
| 5 | Hjälmens varning är graderad: enkel vid omkring 80 % lås, sensorhjälm vid omkring 30 % | 3.7, 7.3 |
| 6 | Ett delat lås blir sämre ju fler som delar det. Ytvapen har lång omladdning och dyr ammunition | 3.7 |
| 7 | Ett fordon är ett mål med ett skydd, som slås ut när pansaret är slut | 3.7 |
| 8 | En stad har tre till fem noder, majoriteten ska hållas i tio minuter, och neural chock är tre minuter under belägring | 10.4, 7.6 |
| 9 | Skydd tas utan knapptryck och visas i riktning. Ytvapen skadar alla, även de egna | 3.7 |

Beslut 7 avviker från rekommendationen (delar som slås ut en i taget). Det betyder att ett överfall inte kan
välja att stoppa drivningen eller öppna lastluckan. Strid 2 ovan är skriven med det antagandet och stämmer
inte längre i steg 3 och 4.

## Antaganden

Alla tal finns överst i `stridsmodell.py`. De viktigaste:

- Lås: 0,20 per sekund mot signatur 1 inom 150 m i klart väder, avtagande med avståndet.
- Väder: dimma halverar låsfarten och tillåter lås till 200 m. Storm ger 30 % och 100 m.
- Dräkt: lätt 50, medel 90, tung 150. Kropp 50. Signatur 0,6, 1,0 och 1,5.
- Skada per sekund på bästa avstånd: karbin 16, kulsprutepistol 20, kulspruta 24, hagelgevär 26,
  precisionsgevär 18 plus 45 i första skottet.
- Skydd halverar skadan. Den som rör sig har inget skydd.

## Begränsningar

- Ingen terräng, höjd eller flank, och ett enda avstånd mellan sidorna.
- Båda sidor vet om varandra från början, så bakhåll och smygande finns bara i del B och i de skrivna
  striderna.
- Dräktmodulerna, ammunitionens kostnad, de tre skadesorterna och fordon är inte med.
- Spelarna i modellen följer enkla regler och gör inga misstag.
- De skrivna striderna är ett resonemang, inte en mätning.
