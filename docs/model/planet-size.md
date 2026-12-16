# Planetens storlek på papper

Prövning av risk 10 i avsnitt 18.1 i [spelkonceptet](../spelkoncept.md): räcker 60 × 60 km (3 600 km²) per
planet, som avsnitt 17.6 säger? Prövningen tar också punkt 8 i avsnitt 15 (*Världen är lagom stor*) en gång till,
nu med en karta som har en kant.

- Modellen: [`planetmodell.py`](planetmodell.py). Körs med `python3 docs/modell/planetmodell.py`.
- Utdata som texten bygger på: [`utdata-planet.txt`](utdata-planet.txt).
- Befolkning, skördare och NPC:er läses ur [ekonomimodellen](ekonomi-och-skala.md), så att talen går att jämföra
  med punkt 8.

## Vad det här är och inte är

**Det här är räkning på antagna tal, inte en mätning.** Konceptet säger inte hur stor megastaden är, hur stor en
tomt är, hur fort ett fordon kör i terräng eller på vilket avstånd två sällskap märker varandra. De talen har jag
satt, och de står under *Antaganden*. Modellen visar vad som följer av konceptets egna minuter och spelarantal,
och vilka slutsatser som står kvar när mina tal ändras. Ingen slump: ytor räknas på ett rutnät, möten som
väntevärden.

## Frågan

Ryms det som konceptet lägger på en planet på 60 × 60 km: megastad, tre navstäder, korridorer, vildmark med
underbiomer, småfraktioner och spelarnas bosättningar, vid 50, 500 och 5 000 samtidiga spelare? Och om inte,
vilken storlek behövs?

## Svaret

**Delvis.** 60 × 60 km håller från 50 till ungefär 1 500 samtidiga spelare på planeten. Det håller inte för
5 000, som avsnitt 16.3 anger som övre riktvärde. För 5 000 behövs omkring 150 × 150 km.

| Fråga | Svar |
|---|---|
| Får megastaden och tre navstäder plats? | Ja, med god marginal. En kvart i 60 km/h är 12,5 km. |
| Är vildmarken djup ("fortsätter i timmar", 4.5)? | Ja, om megastaden ligger vid kusten: 53 km till den djupaste punkten, knappt två timmar i terräng. Med megastaden mitt på kartan: 34 km, en timme. |
| Möts spelare på lederna utan att trängas? | Det avgör inte kartan. Lederna är lika långa på varje karta, eftersom minuterna mellan städerna sätter dem. Vid 5 000 behövs 24 städer i stället för fyra. |
| Finns långa, lugna sträckor? | Vid 50: ja. Vid 500: på gränsen. Vid 5 000: nej. |
| Går det att vara ensam? | Vid 500: på halva den fjärran vildmarken. Vid 5 000: ingenstans. |

Tre tal bär svaret:

1. **60 × 60 km bär omkring 1 450 samtidiga** innan mindre än en fjärdedel av den fjärran vildmarken är fri från
   byggen inom en kilometer.
2. **Vid 5 000 på 60 × 60 km** har ingen plats i den fjärran vildmarken ett tomt område på en kilometer runt sig,
   och ett sällskap i rörelse möter ett annat fem gånger per kvart.
3. **Lederna bär 19 fordon per kilometer vid 5 000** med fyra städer, oavsett kartans storlek. De 24 städer som
   behövs täcker hela 60 × 60 km.

Det stämmer med punkt 8: ekonomimodellen fann att världen var lagom stor för 50–1 500 och inte för 5 000.

---

## Vad konceptet säger

Allt i konceptet som anger ett avstånd, en yta, en restid eller en täthet.

| Avsnitt | Vad det står | Vad det betyder här |
|---|---|---|
| 17.6 | "60 gånger 60 km. En lastad crawler i 60 km/h korsar den på en timme. Med rutor på 2 km är det niohundra rutor." | Måttet som prövas. 60 km/h är den enda fart konceptet anger. |
| 17.6 | "hav, eller ödemark som inget fordon tar sig över" | Kartan har en fast kant. |
| 17.6 | "En ås eller en mast syns på mils avstånd." | Platt och öppet: det byggda syns långt. |
| 4 | "tre mindre hamn- och gruvstäder på 10–15 minuters reseavstånd" | 10–15 km i 60 km/h, 11,7–17,5 km i 70 km/h. |
| 14.2 | "tre hamn- och gruvstäder på 10–15 minuters reseavstånd i olika underbiomer" | Fyra städer i minst tre underbiomer. |
| 3.1 | "en kvart mellan två städer är en kvart av beslut" | Restiden, inte kartan, sätter avståndet. |
| 15, p. 1 | "Är en kvart från A till B intressant den femtionde gången?" | Samma kvart. |
| 15, p. 8 | "Möter spelare varandra på lederna utan att trängas?" | Frågan som prövas igen. |
| 4.5 | "En kvart är avståndet mellan två grannar i nätet av städer, inte världens storlek." | Nätet ska kunna växa. |
| 4.5 | "Bortom navstäderna fortsätter den i timmar. Ju längre ut, desto mer fri mark, rikare fyndigheter och färre patruller." | Krav på djup. Tätheten avtar utåt. |
| 4.5 | "Nya navstäder uppstår." "Gränslandet flyttar utåt" | Fler städer med fler spelare. Krockar med en fast kant. |
| 4.2 | "Långa sträckor är lugna och storslagna." | Krav på glesa möten i vildmarken. |
| 4.2 | Fjordvärlden har "fyra underbiomer" | Fyra landskap ska rymmas. |
| 14.3 | "En egen råvara, en egen fara och minst en småfraktion som hör hemma där." | Varje underbiom är stort nog för en fraktion. |
| 14.3 | "Övergångarna är egna platser." | Gränszoner mellan underbiomer. |
| 3.3 | Fyra zoner: stad, korridor ("Maglev, huvudleder, farleder, tullstationer"), charterland ("Skyddszonen kring spelarstäder"), fri mark ("Allt annat") | Korridor och charterland tar yta från den fria marken. |
| 3.3 | Fri mark: "Här finns de rikaste fyndigheterna, de kortaste smuggelvägarna och ruinerna." | Den fria marken måste finnas kvar. |
| 3.7 | "Ingen kan vara osynlig inom några tiotal meter" | Närmaste skala. |
| 3.7 | "Många på samma plats syns och hörs på långt håll" | Täthet höjer signatur. |
| 7.3 | Vapnens avstånd 0–3 m till 100–800 m (robotvapen) | Allt under en kilometer. |
| 3.8 | "Helt fort tar det två och hörs tre kilometer." | Hörselavstånd för ett högljutt jobb: 3 km. |
| 3.8 | "En crawler syns på åsen, fyra minuter bort." | Ett fordon märks på några km. Jag sätter 2 km. |
| 3.8 | En *Brytladdning* "hörs över hela dalen" | En dal är några km. |
| 5 | Skördaren "syns på rivalers långdistanssensorer" | Skördare syns på håll. |
| 5 | "ett hårt tak på 2–3 aktiva skördare" | Antal skördare per spelare. |
| 12.4 | Djupgrävarna "känner vibrationer på flera kilometers håll" | Ett bo märker skördare på km-avstånd. |
| 14.4 | Isvärlden: "I kylan syns värme på flera mils håll." | Signatur kan nå tiotals km. |
| 16.4 | "Det som står byggt skickas till alla inom 1 km" | Jag använder 1 km som gräns för "ensam". |
| 18.1, risk 11 | "Ett fuskprogram kan visa varje bas inom en kilometer." | Samma kilometer. |
| 10.3 | "Spärrat är marken nära megastäder, leder, ruiner och utposter." | Spärrad mark kring städer, leder och ruiner. |
| 10.3 | "Tio tomträtter"; by "Minst fem hushåll", stad "Minst tjugofem hushåll" | Bosättningarnas storlek. |
| 10.3 | "Nätet når en viss sträcka från kraftverket, och det som ligger inom den sträckan är byn." | Byns yta. Sträckan är inte satt. |
| 10.3 | "En by syns på långt håll" och "den som vill vara i fred bor ensam" | Det ska gå att bo ensam. |
| 10.4 | "En stad har tre till fem noder"; angriparen håller "en majoritet av dem i tio minuter i sträck" | Belägringen sker inom staden. |
| 10.5 | "Runt megastaden och längs huvudlederna finns 6–8 strategiska kontrollnoder" | Punkter, ingen yta. |
| 12.5 | "varje region eller biom rymmer ett begränsat antal" och "Antalet följer aktiviteten" | Fler spelare ger fler hot, som behöver revir. |
| 14.5 | En navstad "har en näring, två eller tre distrikt" | Navstäderna är små. Megastadens storlek står inte. |
| 4.1 | Megastaden växer "kring en naturlig djuphamn, ett floddelta och ett landningsfält" | Megastaden ligger vid vatten. |
| 4.4 | "Bergspassen snöar igen", "Vadställen försvinner", "Sensorräckvidden krymper" | Årstiden stänger vägar. Omvägar behöver mark. |
| 4.4 | "Ett dygn är fyra timmar." | En kväll rymmer dag och natt. |
| 2.2 | "En halvtimme till en kväll: en hel expedition" | Djupaste vildmarken ska nås och lämnas på en kväll. |
| 2.4 | "Ensam, en timme då och då" | Den korta spelaren måste nå något på en timme. |
| 14.1 | "en glest befolkad planet är gränsland för den som vill vara ifred" | Glesheten finns på någon planet. |
| 16.3 | "En ruta är 2 km som störst ... ned till 250 m" och "Samtidiga spelare per planet: 500–5 000" | Övre riktvärdet som prövas. |
| 18.1, risk 10 | "3 600 km² ska rymma megastad, tre städer, vildmark, leder, upp till 5 000 spelare och tiotusentals strukturer." | Frågan. |
| Ekonomimodellen, fynd 3 | "Tolv och en halv minut i 70 km/h är 14,6 km. Tre ekrar och en ring mellan navstäderna är 120 km huvudled." 30 % av spelarna i stad, 30 % på led, 40 % i vildmark. Vildmark som cirkel med radie 25 km (1 963 km²) eller 80 km (20 106 km²). | Punkt 8:s antaganden. 60 × 60 km ligger mellan dem, som en cirkel med radie 34 km. |

Konceptet anger inga farter i avsnitt 6, bara ord: band är "tysta men långsamma", VTOL "syns på långt håll".

---

## Fynd 1: Städerna får plats, och vildmarken är djup nog

Megastad och tre navstäder 12,5 km bort (en kvart i 60 km/h). Två lägen: megastaden vid kusten, där djuphamnen är
(4.1), och mitt på kartan.

| Sida | 40 km | 60 km | 100 km | 150 km |
|---|---|---|---|---|
| Yta | 1 600 km² | 3 600 km² | 10 000 km² | 22 500 km² |
| Korsa kartan i 60 km/h | 40 min | 60 min | 100 min | 150 min |
| **Megastaden vid kusten** | | | | |
| Djupaste punkt från närmaste stad | 31 km | 53 km | 98 km | 154 km |
| Samma i terräng, 30 km/h | 63 min | 107 min | 196 min | 307 min |
| Tur och retur dit i terräng | 2,1 h | 3,6 h | 6,5 h | 10,2 h |
| Mark mer än 15 km från en stad | 34 % | 65 % | 88 % | 94 % |
| Mark mer än 30 km från en stad | 0 % | 32 % | 70 % | 87 % |
| **Megastaden mitt på kartan** | | | | |
| Djupaste punkt från närmaste stad | 21 km | 34 km | 62 km | 97 km |
| Samma i terräng, 30 km/h | 42 min | 69 min | 124 min | 195 min |
| Mark mer än 30 km från en stad | 0 % | 2 % | 51 % | 78 % |

- **Städerna får plats på varje storlek.** Minuterna i 4 och 14.2 kräver bara 25–30 km.
- **"Fortsätter i timmar" håller på 60 km om megastaden ligger vid kusten**: knappt två timmar i terräng till
  den djupaste punkten. Med megastaden i mitten är det en timme, och bara 2 % av marken ligger mer än 30 km från
  en stad. Läget i 14.2 avgör alltså lika mycket som storleken.
- **En kväll räcker** till den djupaste punkten och hem på 60 km (3,6 timmar). På 150 km gör den inte det (10
  timmar).
- **40 km är för litet**: ingen mark ligger mer än 30 km från en stad.

## Fynd 2: Lederna beror på minuterna, inte på kartan

Samma räkning som punkt 8: 30 % av spelarna på huvudled, 100 NPC-åkare där.

| Samtidiga spelare | 50 | 500 | 1 500 | 5 000 |
|---|---|---|---|---|
| 70 km/h, megastaden i mitten (punkt 8): 120 km led, fordon per km | 1,0 | 2,1 | 4,6 | 13,4 |
| Mötande fordon var | 53 s | 25 s | 11 s | 4 s |
| 60 km/h, megastaden vid kusten: 84 km led, fordon per km | 1,4 | 3,0 | 6,5 | 19,0 |
| Mötande fordon var | 44 s | 20 s | 9 s | 3 s |
| Städer som behövs för högst 2,5 fordon per km | 4 | 6 | 10 | 24 |

- **Kartans storlek ändrar ingenting här.** Lederna går mellan städerna, och avståndet mellan städerna sätts i
  minuter. Inte heller farten ändrar hur ofta man möter någon: snabbare fordon ger längre leder i samma takt.
- **Vid kusten blir lederna kortare**, eftersom navstäderna ligger närmare varandra. Vid 500 är det 3 fordon per
  km, mot 2,1 som punkt 8 kallade "tätt men rimligt".
- **Det enda som hjälper är fler städer** (4.5). Vid 5 000 behövs 24. På ett nät med 12,5 km mellan grannarna tar
  de omkring 3 250 km², nästan hela 60 × 60 km. Då finns ingen djup vildmark kvar (fynd 5).

## Fynd 3: Ytan räcker vid 500 men inte vid 5 000

Vad som tar mark, i km². Megastaden vid kusten, fyra städer.

| Sida | 40 | 60 | 60 | 60 | 100 | 150 |
|---|---|---|---|---|---|---|
| Samtidiga spelare | 500 | 50 | 500 | 5 000 | 5 000 | 5 000 |
| Vatten och brant (15 %) | 240 | 540 | 540 | 540 | 1 500 | 3 375 |
| Megastad med spärrad mark | 64 | 64 | 64 | 64 | 64 | 64 |
| Tre navstäder med charterland | 151 | 151 | 151 | 151 | 151 | 151 |
| Korridorer längs huvudlederna | 168 | 168 | 168 | 168 | 168 | 168 |
| Ruiner med spärr | 14 | 31 | 31 | 31 | 87 | 196 |
| Småfraktioners områden | 240 | 240 | 240 | 240 | 240 | 240 |
| Bonas revir | 90 | 90 | 90 | 714 | 714 | 714 |
| Spelarstäder med charterland | 66 | 7 | 66 | 663 | 663 | 663 |
| Byar inom elnätet | 37 | 4 | 37 | 368 | 368 | 368 |
| Ensamma gårdar och depåer | 38 | 4 | 38 | 375 | 375 | 375 |
| Skördare på egna tomter | 54 | 16 | 54 | 432 | 432 | 432 |
| **Fri mark kvar** | **27 %** | **63 %** | **59 %** | **−4 %** | **52 %** | **70 %** |
| Om spelarnas ytor är hälften | 34 % | 64 % | 62 % | 21 % | 62 % | 74 % |
| Om spelarnas ytor är dubbla | 15 % | 63 % | 54 % | −55 % | 34 % | 62 % |

- **Vid 5 000 tar det byggda all mark på 60 km.** Med hälften så stora tomter finns en femtedel kvar som fri mark.
  Det är 30 000 konton, omkring 12 000 byggda platser och 21 000 spelarägda skördare.
- **Bona växer med spelarna.** Ekonomimodellen fann att ett bo tål ungefär 105 samtidiga spelare innan det jagas
  ut (fynd 6). Vid 5 000 behövs 48 bon, och deras revir tar 714 km².
- **Underbiomerna är stora nog på 60 km.** Varje underbiom får 765 km² byggbar mark. Som en fläck är den 28 km
  bred, 55 minuter i terräng. Delad i tre fläckar är varje fläck 16 km bred, en dryg halvtimme. Det räcker för en
  plats med egen fraktion och egna omvägar när ett pass snöar igen (4.4).

## Fynd 4: Vildmarken vid 50, 500 och 5 000

*Nära zon* är mark inom en kvart (15 km) från en stad. *Fjärran vildmark* är allt bortom. Tätheten där är en
fjärdedel av den nära zonens ("ju längre ut, desto mer fri mark", 4.5). Ett *möte* är att två sällskap kommer
inom 2 km av varandra, för ett sällskap som kör i 30 km/h. Fyra städer, megastaden vid kusten.

**60 × 60 km** (nära zon 1 246 km², fjärran vildmark 2 354 km²):

| Samtidiga spelare | 50 | 500 | 1 500 | 5 000 |
|---|---|---|---|---|
| Byggda platser på planeten | 316 | 1 356 | 3 669 | 11 762 |
| Nära zon: möten per kvart | 2,0 | 3,7 | 7,4 | 20 |
| Fjärran: skördare per km² | 0,13 | 0,43 | 1,1 | 3,5 |
| Fjärran: närmaste sällskap | 4,1 km | 3,0 km | 2,1 km | 1,3 km |
| Fjärran: möten per kvart, kör tyst (0,5 km) | 0,13 | 0,23 | 0,46 | 1,3 |
| Fjärran: möten per kvart, fordon (2 km) | 0,51 | 0,93 | 1,9 | 5,1 |
| Fjärran: kvartar utan möte | 60 % | 39 % | 16 % | 1 % |
| Fjärran: sällskap som hör ett fort jobb (3 km) | 0,4 | 0,8 | 1,5 | 4,2 |
| Fjärran: mark utan bygge inom 1 km | 85 % | 51 % | 16 % | 0 % |
| Fjärran: mark utan bygge inom 2 km | 53 % | 7 % | 0 % | 0 % |
| Andel spelare bland sällskapen (resten NPC) | 9 % | 50 % | 75 % | 91 % |

Samma rader för andra storlekar, fjärran vildmark:

| | 40 km | 60 km | 100 km | 150 km |
|---|---|---|---|---|
| Möten per kvart (fordon), 500 | 1,4 | 0,93 | 0,50 | 0,26 |
| Möten per kvart (fordon), 5 000 | 7,9 | 5,1 | 2,7 | 1,4 |
| Mark utan bygge inom 1 km, 500 | 35 % | 51 % | 69 % | 83 % |
| Mark utan bygge inom 1 km, 5 000 | 0 % | 0 % | 4 % | 19 % |

- **Vid 50 är vildmarken lugn på varje storlek**, men nästan bara av NPC:er: nio av tio sällskap där är NPC.
  Två spelarsällskap möts i den fjärran vildmarken ungefär en gång på fem timmar. Det beror inte på kartan.
  Fynd 3 i punkt 8 såg samma sak på lederna: NPC-åkarna bär den tomma änden.
- **Vid 500 är 60 km på gränsen.** Fyra kvartar av tio går utan möte, och halva den fjärran vildmarken saknar
  bygge inom en kilometer. Den som kör tyst möter nästan ingen.
- **Vid 5 000 finns ingen lugn sträcka och ingen ensam plats.** Varje kvart ger fem möten. Ett fort jobb hörs av
  fyra sällskap, så valet mellan fort och tyst (3.8) har bara ett svar. Inte heller den som kör tyst får lugn.
- **Med jämn täthet** (inget avtagande utåt), som värsta fall på 60 km, är det 1,9 möten per kvart vid 500 och
  10 vid 5 000.

## Fynd 5: Hur många spelare varje sida bär

Här får navstäderna bli fler med spelarna (4.5), så att lederna aldrig har fler än 2,5 fordon per km. Tabellen
visar det största spelarantalet där varje krav håller, i steg om 50.

| Sida | 40 | 60 | 80 | 100 | 120 | 150 |
|---|---|---|---|---|---|---|
| Städerna som lederna kräver får plats | 1 500 | 4 850 | > 6 000 | > 6 000 | > 6 000 | > 6 000 |
| Djup vildmark (minst 30 km från en stad) | 350 | 3 300 | > 6 000 | > 6 000 | > 6 000 | > 6 000 |
| Lugna sträckor, strängt (högst 0,7 möten per kvart) | 0 | 250 | 650 | 1 150 | 1 700 | 2 800 |
| Lugna sträckor, om man kör tyst | 1 200 | 4 650 | > 6 000 | > 6 000 | > 6 000 | > 6 000 |
| Lugna sträckor, milt (högst 1,5 möten per kvart) | 850 | 1 700 | 2 950 | 4 300 | > 6 000 | > 6 000 |
| Lugna sträckor, strängt, med halva terrängfarten | 700 | 1 550 | 2 500 | 3 900 | 5 500 | > 6 000 |
| Ensam plats (en fjärdedel utan bygge inom 1 km) | 900 | 1 450 | 2 200 | 3 200 | 4 200 | > 6 000 |
| Ensam plats, om spelarna bygger hälften | 1 200 | 4 350 | > 6 000 | > 6 000 | > 6 000 | > 6 000 |

- **60 km bär ungefär 1 500.** Det är där den ensamma platsen försvinner (1 450) och där de lugna sträckorna tar
  slut med det milda kravet (1 700).
- **5 000 kräver omkring 150 km**: där håller den ensamma platsen och de lugna sträckorna med det milda kravet.
  Med det stränga kravet krävs 200 km.
- **100 km bär ungefär 3 000.**
- **Det stränga kravet är det känsligaste talet i modellen.** Det beror på mitt signaturavstånd, min terrängfart
  och på 100 NPC-sällskap i vildmarken. Därför vilar svaret på den ensamma platsen och på det milda kravet.
- **Två krav med olika antaganden ger samma gräns för 60 km.** Den ensamma platsen beror på hur mycket spelarna
  bygger, de lugna sträckorna på hur de rör sig. Bygger spelarna hälften så mycket håller den ensamma platsen till
  4 350, men då tar de lugna sträckorna slut vid 1 700, och den djupa vildmarken vid 3 300 när städerna blivit
  fler. 5 000 ryms inte på 60 km med något av mina tal.

## För trångt och för tomt

| Spelare | 40 × 40 | 60 × 60 | 100 × 100 | 150 × 150 |
|---|---|---|---|---|
| 50 | Lugnt, men ingen djup vildmark | Lugnt | Lugnt. Spelare ser sällan varandra utanför lederna. | Tomt på spelare utanför lederna, men så är det på varje storlek vid 50 |
| 500 | Trångt, ingen djup vildmark, 27 % fri mark | Tätt men rimligt, på gränsen för lugna sträckor | Bra | Bra. Den fjärran vildmarken är mest NPC:ers. |
| 1 500 | För trångt | På gränsen: ensam plats försvinner | Bra | Bra |
| 5 000 | Ryms inte | För trångt: ingen ensam plats, fem möten per kvart, ingen fri mark kvar | Trångt: den ensamma platsen tar slut vid 3 200 | Håller med milt krav |

Tabellen förutsätter att navstäderna blir fler med spelarna, som i fynd 5. Med bara fyra städer är lederna för
trånga vid 1 500 och 5 000 på varje storlek.

## Det som också påverkas

- **Den fasta kanten krockar med 4.5.** "Gränslandet flyttar utåt" går inte på en karta med hav runt om, om inte
  kanten flyttas. Det är ett beslut oavsett storlek.
- **Terrain3D.** Verktyget ritar högst 65,5 × 65,5 km med en meter mellan hörnen
  ([underlaget](../underlag/procgen_environments.md)). Enligt samma underlag kan avståndet mellan hörnen ökas. Då
  bär det 100 km med 1,5 m och 150 km med 2,3 m, med grövre mark nära kameran. Det är inte prövat. Annars krävs
  flera sammanfogade terränger eller en egen ritare. Mätning 9 i 18.2 bör pröva den storlek som väljs.
- **Servern bryr sig inte om storleken.** Rutor utan spelare har ingen server (16.3). 150 km är 5 625 rutor om 2 km
  i stället för 900, men bara de med spelare kostar.
- **Belägringen beror inte på storleken.** Hur fort en försvarare kommer tillbaka sätts av minuterna mellan
  städerna, inte av kartan.
- **Farten löser inte trängseln.** Halva terrängfarten ger fler lugna sträckor (1 550 på 60 km mot 250), men
  ändrar inte hur tätt det byggda står eller hur fulla lederna är.

## Alternativ för ägaren

1. **Behåll 60 × 60 km och sänk riktvärdet i 16.3 till omkring 1 500 samtidiga per planet.** Fler spelare går
   till fler planeter, som punkt 8 redan föreslog. Terrain3D räcker med en meter mellan hörnen. Följden: de tre
   utvecklade planeterna bär tillsammans omkring 4 500, och planet nummer fyra och fem behövs tidigare.
2. **Gör planeten 150 × 150 km från början, och låt navstäderna bli fler med spelarna (4.5).** Det bär 5 000.
   Följden: Terrain3D med 2,3 m mellan hörnen, eller en egen ritare. Kartan tar 2,5 timmar att korsa. Vid 50–500
   spelare är den fjärran vildmarken nästan bara NPC:ers. 100 × 100 km är ett mellanläge som bär omkring 3 000.
3. **Generera 150 × 150 km men öppna bara 60 × 60 km i början.** Ödemarken vid kanten drar sig tillbaka när en ny
   navstad grundas. Det är 4.5:s "gränslandet flyttar utåt" gjort bokstavligt. Följden: samma tekniska pris som
   alternativ 2, och en regel för när kanten flyttas. Tätheten vid 50–500 blir som på 60 km.

---

## Antaganden

Mina, om inte annat sägs. Alla står överst i `planetmodell.py`.

| Antagande | Värde | Vad som hänger på det |
|---|---|---|
| Crawler på led | 60 km/h (17.6) | Avståndet mellan städerna, 12,5 km. |
| Fordon i terräng | 30 km/h | Djupet i minuter och mötena. Halverad: se fynd 5. |
| Konton per samtidig spelare, skördare | 6; 40 % äger 2,5, 70 % i drift (ekonomimodellen) | Allt byggt. |
| Spelare i stad, på led, i vildmark | 30, 30 och 40 % (ekonomimodellen) | Leder och möten. |
| NPC | 100 åkare på led (ekonomimodellen), 100 sällskap i vildmarken, 600 NPC-skördare | Den tomma änden. |
| Sällskap | 2 spelare; hälften rör sig | Mötena. |
| Signaturavstånd | Tyst 0,5 km, fordon 2 km, fort jobb 3 km (3.8), högljudd 4 km | Mötena. |
| Hushåll i vildmarken | Ett per två konton; hälften ensamma, en fjärdedel i byar om 8, en fjärdedel i städer om 40 | Ensam plats och yta. |
| Skördare | Hälften står fritt, tre per ådra | Ensam plats. |
| Ytor | Megastad radie 2,5 km plus 2 km spärr; navstad med charterland radie 4 km; korridor 2 km bred; spelarstad radie 1,5 km; by radie 0,5 km; gård 0,05 km²; skördare 0,02 km² | Fynd 3. |
| Småfraktioner | Tre per underbiom, 20 km² var; bon max(6, N/105), 15 km² revir | Fynd 3. |
| Vatten och brant | 15 % | Fynd 3. |
| Nära zon | 15 km (en kvart) från en stad; täthet bortom är en fjärdedel | Fynd 4 och 5. |
| Krav | Led högst 2,5 fordon per km; djup minst 30 km; lugnt högst 0,7 möten per kvart (en kvart utan möte minst varannan gång), milt 1,5; ensam minst 25 % utan bygge inom 1 km | Svaret. |

## Begränsningar

- **Det byggda ligger slumpvis**, i klungor bara så långt som by, stad och ådra räknas som en plats. I världen
  följer det förkastningslinjer, vatten och vägar. Det lämnar större tomma fickor än modellen ser.
- **Städerna ligger på ett regelbundet nät.** Verkliga navstäder växer där spelarstäder råkar ligga.
- **Tätheten avtar i ett steg** vid 15 km, inte jämnt.
- **Terräng saknas.** En ås skymmer, en dal samlar. Signaturavstånden är ett tal, inte en siktlinje.
- **Vad som är roligt räknas inte.** Hur tätt det får vara är en fråga om smak. Kraven ovan är mina och går att
  ändra i modellens topp.
- **Modellen är körd, inte granskad.**
