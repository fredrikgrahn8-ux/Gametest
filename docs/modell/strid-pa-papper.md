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

Ägaren har tagit ställning till alla nio. Besluten är införda i konceptet, och modellen är körd om med dem
(se *Omkörning med besluten* nedan).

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

## Omkörning med besluten

Modellen är körd om med de beslut som går att räkna på: tåligare dräkt i skydd, låsets tak, första salvan,
tappat lås vid träff, stopp för *Rusning*, kostnad för öppen mark och att varje vapen äger sitt avstånd.
Varje beslut går att slå av och på för sig. Talen bakom besluten är fortfarande mina antaganden. Utdata
finns under rubriken "OMKÖRNING" i [`utdata-strid.txt`](utdata-strid.txt).

### Svaren efter omkörningen

| Punkt | Före | Efter |
|---|---|---|
| 15. Sensorlåset bär striden | Delvis | **Delvis.** Bakhållet och hjälmen fungerar nu, men för hårt. Fyra av sju beslut märks knappt i en öppen strid. |
| 16. Utrustningen ger val, inte en stege | Nej | **I huvudsak ja.** Ingen uppsättning vinner överallt. Varje avstånd har sin vinnare, och vem som är bäst totalt beror på talen. Stridens längd når fortfarande inte målet. |

### Fynd 8. Varje avstånd har nu sin vinnare

| Spelstil | Vinster före | Vinster efter | Bäst på |
|---|---|---|---|
| Bålverk | 49 | 46 | 100 m |
| Anfallare | 53 | 41 | 20 m |
| Prickskytt | 27 | 37 | 300 m, i alla väder |
| Störare | 36 | 34 | – |
| Prospektör i fält | 33 | 31 | – |
| Pansarjägare | 18 | 24 | – |
| Sjukvårdare | 17 | 20 | – |
| Skugga | 19 | 19 | – |

Spridningen har gått från 53–17 till 46–19, och de tre främsta har var sitt avstånd. I känslighetsprövningen
byter förstaplatsen ägare mellan Bålverk och Prickskytt när talen ändras. Det betyder att balansen nu är en
fråga om tal och inte om reglernas form, vilket är vad punkt 16 kräver.

Farhågan att Prickskytten skulle ta över besannades inte. Hen vinner allt på 300 m och nästan inget på 20 m.

### Fynd 9. Två beslut gör arbetet, fyra märks knappt

Del G2 slår på ett beslut i taget och tar bort ett i taget:

- **Varje vapen äger sitt avstånd** är det som bryter Anfallarens övertag. Utan det beslutet har Anfallaren
  51 vinster, med det 41.
- **Tåligare dräkt i skydd** förlänger striden och avgör vem som är främst. Utan det går Prickskytten upp
  till 46.
- **Tappat lås vid träff** har en liten verkan (Bålverket 49 utan, 46 med).
- **Låsets tak, första salvan, öppen mark och stoppet för Rusning** ändrar som mest en eller två vinster.

De fyra sista handlar om bakhåll, smygande och förflyttning under eld. Modellen börjar varje strid med att
båda vet om varandra och låser samtidigt, så den kan inte visa deras värde. Stoppet för *Rusning* verkar
inte alls, eftersom rusningen sker i stridens första sekund, innan någon har ett lås att hålla ned med.

**Förslag:** *Rusning* ska inte gå att använda förrän striden har pågått några sekunder, eller så ska
nedhållande eld gå att lägga utan lås.

### Fynd 10. Striden är fortfarande för kort

Medianen har gått från 19 till 23 sekunder, och 27 % av striderna hamnar inom 30–90 sekunder. Två lika
spelare i medeldräkt som båda står i skydd på 100 m går ner efter 28 sekunder.

Beslutet att en medeldräkt tål 25–30 sekunder i skydd ger alltså strider på 25–30 sekunder som längst. För
att nå 30–90 sekunder behöver dräkten tåla ungefär det dubbla, 50–60 sekunder i skydd. Med halverad skada
blir medianen 38 sekunder och 64 % hamnar inom målet.

**Förslag:** Ändra måttet till 50–60 sekunder i skydd och omkring 20 i det öppna, eller sänk målet till
20–60 sekunder.

### Fynd 11. Bakhållet dödar nu på en salva

Med graderad varning och 50 % extra på första salvan, prickskytt på 300 m mot ett mål i det öppna:

| Mål | Enkel hjälm | Sensorhjälm |
|---|---|---|
| Lätt dräkt | Varning 0,8 s före skottet. 134 % av allt på tre sekunder. | Varning 6 s före. 55 %. |
| Medeldräkt | Varning 0,5 s före. 98 %. | Varning 4 s före. 39 %. |
| Tung dräkt | Varning 0,3 s före. 68 %. | Varning 3 s före. 26 %. |

- En varning vid 80 % lås kommer mindre än en sekund före skottet. Det är i praktiken ingen varning.
- Första salvans bonus läggs ovanpå precisionsgevärets första skott. Den som bär enkel hjälm och medeldräkt
  går ner på tre sekunder utan att ha kunnat göra något.
- Sensorhjälmen är inte längre gratis: bäraren låses två till fem sekunder fortare och tar ändå 26–55 %.

**Förslag:** Låt den enkla hjälmen varna vid omkring 50 %, och låt första salvans bonus inte gälla
förmågor som redan har ett starkt första skott.

### Fynd 12. Bålverket är starkast, men inte av ett enda skäl

Tre Bålverk slår en blandad grupp (Prickskytt, Bålverk, Sjukvårdare) på 100 m. Del G9 ändrar en sak i taget:
med karbin, i medeldräkt, utan chip eller med svagare kulspruta har Bålverket fortfarande 43–44 vinster. Det
enda som tar ned det är att kulsprutan blir bra först från 100 m.

Det tunga byggets nackdelar (långsamt, hörs, drar celler, dyrt) kostar inget i en strid som redan har börjat.
I modellen kan ingen heller flankera. Det här är alltså delvis en gräns i modellen.

**Förslag:** Ge kulsprutan en uppställningstid, så att den måste stå i stöd några sekunder innan den ger
full verkan och förlorar den när bäraren flyttar sig.

### Fynd 13. Närstrid fungerar i trånga lägen, men hagelgeväret är bättre

När striden börjar på 3 m används både klinga och kraftverktyg. Anfallaren vinner ändå 21 av 21 med
hagelgeväret, och Skuggan med klinga vinner 9. Beslutet om närstridens plats ger alltså vapnen en
användning, men inte ett övertag.

**Förslag:** *Tyst nedläggning* mot ett mål som inte har upptäckt dig ska slå ut direkt. Det är närstridens
enda egna värde, och det ligger före striden, där modellen inte räknar.

### Fynd 14. Reglerna mot klungan håller nu

| Regler | Mot 24 | Mot 20 | Mot 15 |
|---|---|---|---|
| Inga | Klungan, 9 kvar | Klungan, 13 kvar | Klungan, 18 kvar |
| Klungan syns | De spridda, 11 kvar | De spridda, 6 kvar | Klungan, 5 kvar |
| Syns och svagare ytvapen | De spridda, 15 kvar | De spridda, 10 kvar | Klungan, 4 kvar |
| Dessutom: klungan delar ett lås på alla | De spridda, 19 kvar | De spridda, 14 kvar | De spridda, 5 kvar |

Med ytvapen på en tredjedel av den tidigare styrkan varar slaget 33–51 sekunder i stället för 10–20. Regeln
om delat lås drabbar nu bara den som delar ett lås på trettio. En klok ledare delar upp sig i grupper om fem,
och det är precis vad regeln ska åstadkomma.

### Fynd 15. Hälften bättre utrustning ger samma bild

En veteran med 50 % bättre vapen och dräkt slår en nybörjare med hälften kvar och förlorar mot två. Besluten
ändrade inte förhållandet, bara stridens längd.

### Vad som återstår efter omkörningen

| # | Fråga | Från |
|---|---|---|
| 1 | Dräktens mått: 50–60 sekunder i skydd, eller ett lägre mål för stridens längd | Fynd 10 |
| 2 | Den enkla hjälmens varning är för sen, och första salvan staplas på första skottet | Fynd 11 |
| 3 | *Rusning* i stridens första sekund går inte att stoppa | Fynd 9 |
| 4 | Kulsprutan behöver en nackdel som märks i striden | Fynd 12 |
| 5 | *Tyst nedläggning* behöver slå ut direkt för att närstrid ska ha ett eget värde | Fynd 13 |
| 6 | Bakhåll, flank och smygande är inte prövade i räkning, bara i de skrivna striderna | Fynd 9 |

## Andra omkörningen: dubbla dräkten och hjälmens varning vid 50 %

Två beslut prövade: dräktens mått dubblas (i modellen tål dräkten tre gånger grundvärdet i stället för 1,22), och den
enkla hjälmen varnar när låset mot bäraren nått 50 % i stället för 80 %. Allt annat är som i första omkörningen.

### Fynd 16. Stridens längd når målet

| | Första omkörningen | Andra omkörningen |
|---|---|---|
| Median | 23 s | 39 s |
| Andel strider mellan 30 och 90 s | 27 % | 66 % |
| Kortast och längst | – | 9 s och 139 s |

De korta striderna som återstår är trånga lägen och ojämna möten. Målet 30–90 sekunder håller.

### Fynd 17. Bakhållet dödar inte längre, men sensorhjälmen gör nästan ingen skillnad

Prickskytt i bakhåll mot ett mål i det öppna, klart väder, 300 m:

| Mål | Hjälm | Varning före skottet | Skada första tre sekunderna, andel av allt målet tål |
|---|---|---|---|
| Lätt | enkel | 5,8 s | 31 % |
| Lätt | sensor | 6,1 s | 31 % |
| Medel | enkel | 3,5 s | 19 % |
| Medel | sensor | 4,2 s | 19 % |
| Tung | enkel | 2,3 s | 24 % |
| Tung | sensor | 3,1 s | 12 % |

Bakhållet ger ett försprång på en femtedel till en tredjedel, inte en död. Det är rätt nivå. Men hjälmarna skiljer
sig nu bara för den tunga dräkten, där den enkla hjälmens varning (2,3 s) är kortare än reaktionstiden (3 s). Sensorhjälmen
behöver ett eget värde utöver tidigare varning – i konceptet har den redan riktning och låsets fart; modellen räknar
inte med dem.

### Fynd 18. Bålverket är fortfarande starkast

Vinster av 63 möten: Bålverk 46, Anfallare 38, Störare 34, Prickskytt 33, Prospektör 31, Skugga 27, Pansarjägare 24,
Sjukvårdare 19. Bålverket är nu bäst även på 300 m i klart väder (7 av 7; Prickskytten 6), eftersom den tåligare
dräkten ger kulsprutan tid att låsa. I dimma och storm på 300 m vinner Prickskytten. På 20 m vinner Anfallaren, och i
trånga lägen (3 m) vinner Anfallaren 20 av 21 och Skuggan 10. Tre Bålverk slår fortfarande en blandad grupp.
En veteran med hälften bättre vapen och dräkt slår en nybörjare med 53 % kvar och förlorar mot två.

### Fynd 19. Fyra motvikter som gäller alla, prövade var för sig

Motvikter som regler för alla, inte undantag på enskilda förmågor (modellens del K):

- **Värme.** Varje skott och varje rusning värmer dräkten. Värme är signatur, och en överhettad dräkt måste svalna
  innan vapnen går igen. Tunga dräkter svalnar långsammast.
- **Hanteringstid.** Varje vapen tar tid från att bäraren stannat till full verkan: pistol 0,3 s, karbin 1,2 s,
  precisionsgevär 3 s, kulspruta och robot 4 s.
- **Rörelse syns.** Den som rör sig i det öppna låses 2,5 gånger fortare och med högre tak.
- **Närzon.** Inom 3 m följer målföljare dåligt: alla skjutvapen utom pistol får högst 30 % lås.

| Regler utöver besluten | Prickskytt | Anfallare | Bålverk | Skugga | Störare | Sjukvårdare | Pansarjägare | Prospektör | Median | 30–90 s |
|---|---|---|---|---|---|---|---|---|---|---|
| Inga | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66 % |
| Värme | 36 | 39 | 15 | 32 | 35 | 26 | 29 | 40 | 45 s | 63 % |
| Hanteringstid | 12 | 52 | 41 | 17 | 44 | 15 | 12 | 30 | 46 s | 74 % |
| Rörelse syns | 29 | 36 | 48 | 25 | 34 | 18 | 29 | 33 | 35 s | 53 % |
| Närzon | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66 % |
| Alla fyra | 12 | 51 | 14 | 22 | 46 | 24 | 17 | 39 | 47 s | 63 % |

- **Värme är den enda som träffar rätt.** Den tar ner Bålverket och lyfter alla andra, och spridningen blir jämnast
  (26–40 för sju stilar). Med de här talen faller Bålverket för långt, till 15; det är en fråga om tal, inte om regel.
- **Hanteringstid slår fel.** Den straffar Prickskytten och Pansarjägaren hårdare än Bålverket och gör Anfallaren till
  ny etta (52).
- **Rörelse syns ändrar nästan ingenting**, och kortar striden. *Rusning* i första sekunden sker innan någon har lås,
  så regeln når den inte.
- **Närzon ändrar ingenting i modellen.** I trånga lägen vinner Anfallaren ändå 20 av 21; hagelgeväret behöver inget
  lås för att slå klingan.
- Tre Bålverk slår den blandade gruppen även med alla fyra reglerna (132 s, 46 % kvar).

Öppet efter den här omkörningen: *Rusning* i första sekunden, närstrid mot hagelgevär på 3 m, och tre lika mot en
blandad grupp. Ingen av de fyra reglerna löser dem.

## Tredje omkörningen: värme, beredskap och skärande skada

Besluten efter andra omkörningen, prövade var för sig och tillsammans (modellens del L). Värmen prövas med talen från
fynd 19 i full styrka och mildrade. Beredskap: den som stått stilla i två sekunder har 60 % lås direkt mot den som
rör sig in i vapnets räckvidd, och *Rusning* bryter inte det låset. Skärande skada: 40 % av skadan från klinga och
kraftverktyg går förbi dräkten.

| Regler utöver besluten | Prickskytt | Anfallare | Bålverk | Skugga | Störare | Sjukvårdare | Pansarjägare | Prospektör | Median | 30–90 s |
|---|---|---|---|---|---|---|---|---|---|---|
| Inga | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66 % |
| Värme 100 % | 36 | 39 | 15 | 32 | 35 | 26 | 29 | 40 | 45 s | 63 % |
| Värme 60 % | 34 | 40 | 39 | 29 | 35 | 18 | 24 | 33 | 40 s | 65 % |
| Värme 40 % | 33 | 38 | 45 | 28 | 34 | 18 | 24 | 32 | 39 s | 66 % |
| Beredskap | 29 | 36 | 48 | 26 | 36 | 20 | 25 | 32 | 34 s | 54 % |
| Skärande | 33 | 38 | 46 | 27 | 34 | 19 | 24 | 31 | 39 s | 66 % |
| Alla tre, värme 70 % | 30 | 37 | 37 | 28 | 36 | 19 | 25 | 40 | 37 s | 54 % |
| Alla tre, värme 60 % | 30 | 37 | 42 | 27 | 37 | 19 | 25 | 35 | 36 s | 55 % |

### Fynd 20. Värmen fungerar, men som en brant kant

Vid 60 % av talen märks värmen knappt (Bålverk 39), vid 80 % faller Bålverket till 29 och vid 100 % till 15. Runt
70 % står Bålverk och Anfallare lika (37). Kanten kommer av att en överhettad dräkt inte kan skjuta alls: antingen hinner
kulsprutan avgöra före överhettningen eller inte. En värme som sänker verkan gradvis vore lättare att ställa in.
Med alla tre och värme 60 % har varje avstånd sin vinnare: Anfallaren på 20 m, Bålverket på 100 m i klart väder,
Prickskytten på 300 m i alla väder.

### Fynd 21. Beredskap hjälper den som står stilla, och det är Bålverket

Beredskap ändrar inte Anfallarens läge på 20 m (21 av 21): där står Anfallaren redan inom sitt avstånd och behöver
inte rusa. Det tidigare fyndet om *Rusning* i första sekunden gäller alltså striden som börjar nära, inte rusningen.
På 100 m ger beredskap försvararen lås direkt, vilket gynnar den som står stilla med långt vapen: Bålverket går från
46 till 48, och striderna blir kortare (54 % inom 30–90 sekunder mot 66 %).

### Fynd 22. Klingan slår redan hagelgeväret; det var dräkten som förlorade

Fynd 13 var fel läst. Med samma dräkt och samma chip slår klingan hagelgeväret på 3 m även utan skärande skada
(18 s, 21 % kvar). Skuggan förlorar i trånga lägen för att den bär lätt dräkt, inte för att klingan är svag.

Skärande skada med 40 % förbi dräkten ändrar inga vinster i rutnätet, men gör striden på 3 m mycket kort: ett
Bålverk eller en Prospektör med kraftverktyg slår ut en Skugga på 4 sekunder, och en klinga slår ut ett Bålverk på
4 sekunder. Kroppen tål 50, och 40 % av 30 skada i sekunden tömmer den på fyra sekunder oavsett dräkt. Det bryter
målet 30–90 sekunder. Andelen behöver vara liten (omkring 10–15 %) om regeln ska stå kvar.

### Fynd 23. En blandad grupp vinner när modellen räknar med samverkan

Modellen har hittills inte räknat med något som en blandad grupp har och tre lika saknar. Med två saker ur konceptet
inlagda (Sjukvårdaren lagar dräkt på den mest skadade, och den som har *Märk* delar 70 % av sitt lås med gruppen)
slår den blandade gruppen (Bålverk, Prickskytt, Sjukvårdare) tre av samma i alla åtta fall, tre Bålverk på 112 s.
Utan samverkan förlorar den mot tre Bålverk, tre Pansarjägare och tre Prospektörer. Att tre lika vann var alltså en
brist i modellen, inte i reglerna. Talen för lagning och delat lås är antagna.

### Vad som återstår efter tredje omkörningen

- Värmens form: tvärstopp vid överhettning eller gradvis sämre verkan.
- Skärande skada: andelen förbi dräkten, eller om regeln behövs alls.
- Beredskap: regeln gör inte det den var tänkt för.
- Robotvapnet prövas inte i rutnätet (inga fordon), och strålkarbinen bärs inte av någon av de åtta uppsättningarna.

## Fjärde omkörningen: gradvis värme, liten skärande andel, ingen beredskap

Besluten efter tredje omkörningen (modellens del M): värmen stoppar inte vapnet utan sänker verkan gradvis, ned till
40 % vid full värme; 12 % av skärande skada går förbi dräkten; beredskap är struken.

| Värmens styrka | Prickskytt | Anfallare | Bålverk | Skugga | Störare | Sjukvårdare | Pansarjägare | Prospektör | Median | 30–90 s |
|---|---|---|---|---|---|---|---|---|---|---|
| 60 % | 36 | 39 | 31 | 29 | 35 | 18 | 24 | 40 | 40 s | 63 % |
| 100 % | 37 | 34 | 26 | 32 | 36 | 16 | 30 | 41 | 48 s | 69 % |
| 150 % | 43 | 35 | 39 | 39 | 43 | 12 | 15 | 26 | 58 s | 62 % |
| 200 % | 45 | 37 | 39 | 41 | 44 | 11 | 10 | 25 | 65 s | 62 % |

### Fynd 24. Gradvis värme tar bort kanten, och ingen vinner överallt

Mellan 60 och 100 % ligger sex av åtta uppsättningar inom 26–41 vinster, och Bålverket är inte längre etta. Ingen
styrka på värmen ger ett tvärt fall som i fynd 20. Vid 150 % och mer straffas i stället de som skjuter länge med
karbin (Pansarjägare, Prospektör, Sjukvårdare), och de svala (Prickskytt, Skugga, Störare) tar över; värmen ska alltså
ligga i den nedre delen. Sjukvårdaren är svagast i varje rad, vilket är väntat för en uppsättning byggd för grupp.

### Fynd 25. Tolv procent skärande skada ändrar inte stridens längd

På 3 m är kortaste strid 4,5 s och medianen 20 s, lika med och utan regeln; 7 av 84 strider är under tio sekunder
i båda fallen (med 40 % var det 10, och kortast 3 s). De korta striderna på 3 m är lätt dräkt mot närstridsvapen,
och de fanns före regeln.

### Vad som återstår efter fjärde omkörningen

- Värmens tal är antagna; formen håller i modellen.
- Strid på 3 m varar 20 s i median, under målet 30–90 sekunder. Det är inte prövat om det är fel.
- Robotvapnet och strålkarbinen är inte prövade.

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
