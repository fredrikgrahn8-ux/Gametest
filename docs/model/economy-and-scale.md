# Ekonomi- och skalmodellen: vad den visar

Prövning på papper av fem av antagandena i [spelkonceptet](../spelkoncept.md), avsnitt 15: ekonomin (2),
spelarantalet (3), världens storlek (8), handeln mellan världar (11) och småfraktionernas tryck (12).

- Modellen: [`ekonomimodell.py`](ekonomimodell.py). Körs med `python3 docs/modell/ekonomimodell.py`.
- Utdata från körningen som den här texten bygger på: [`utdata.txt`](utdata.txt).

## Vad modellen är och inte är

**Alla tal i modellen är mina antaganden, inte mätningar.** Det finns inget spel att mäta på. Modellen kan därför
inte säga vad en skördare ska ge eller vad en cell ska vara värd. Det den kan göra är att hitta strukturella
fel: dödlägen, tillväxt som skenar och storheter som inte följer med när spelarantalet ändras. En slutsats
räknas som strukturell när den står kvar även om ett antagande halveras eller fördubblas, och jag säger för
varje fynd om den gör det.

Modellen är sju fristående delar (A–G), inte en sammanhängande simulering. *N* betyder samtidiga spelare vid
topp. Per samtidig spelare räknar jag med sex aktiva konton och nio spelade timmar per dygn.

## Svar i korthet

| Punkt | Fråga | Svar |
|---|---|---|
| 2 | Finns ett läge ekonomin inte kommer ur? | **Ja, ett.** Megastaden fastnar efter en blockad om dess egna fasta kostnader beror på handeln. Två regler tar bort det (fynd 4). Dessutom finns en inbyggd malmflod (fynd 2). |
| 3 | Fungerar det vid noll spelare och vid tusentals? | **Vid noll till ungefär tusen: ja.** Över ungefär tusen tar megastadens fasta resurser slut en efter en, och världen blir en annan sorts ekonomi (fynd 1 och 3). |
| 8 | Är världen lagom stor? | **För 50–1 500 samtidiga: ja.** För 5 000 i en värld: nej, inte med en megastad och tre navstäder på en kvarts avstånd (fynd 3). |
| 11 | Hänger flera världar ihop utan att en töms? | **Ja**, om lastrummet är stort nog och varje värld har något den är bäst på (fynd 7). |
| 12 | Växer hoten ur ekonomin utan att ta över? | **De tar inte över.** Risken är den motsatta: de försvinner. Fredlösa utrotas om jakten är för effektiv, och ett hot med hjärta överlever inte en månad över några hundra spelare (fynd 5 och 6). |

Det viktigaste enskilda resultatet: **"ska fungera vid alla spelarantal" håller inte inom en och samma värld.**
Det håller om svaret på fler spelare är fler planeter, vilket konceptet redan har.

---

## Fynd 1: Megastadens energi räcker till ungefär tusen spelare

Världens energibehov växer i takt med spelarna. Megastadens egna källor (grundlast och högrena isotoper ur
bergen) är fasta. Någonstans tar de slut.

| Samtidiga spelare | 0 | 50 | 500 | 1 500 | 5 000 |
|---|---|---|---|---|---|
| Energibehov (celler/dygn) | 39 000 | 45 000 | 97 000 | 233 000 | 834 000 |
| Varav megastadens grunddrift | 76 % | 67 % | 31 % | 13 % | 4 % |
| Täcks av Meridian (sigillerat) | 100 % | 100 % | 100 % | 73 % | 20 % |
| Täcks av spelarkraftverk (osigillerat) | 0 % | 0 % | 0 % | 27 % | 80 % |
| Skördare på låggradigt bränsle | 0 | 0 | 0 | 1 050 | 11 100 |

**Brytpunkten ligger vid 1 130 samtidiga spelare** med mina tal. När ett antagande i taget halveras eller
fördubblas hamnar den mellan 480 och 2 200. Att det finns en brytpunkt är alltså strukturellt. Var den ligger
är en inställning.

Vad det betyder:

- **Under brytpunkten är Meridians monopol verkligt.** All energi är sigillerad, och spelarkraftverk fyller
  ingen ekonomisk funktion annat än att slippa avgift.
- **Över brytpunkten bär den osigillerade energin världen.** Vid 5 000 spelare kommer fyra femtedelar från
  spelarkraftverk, och megastadens egen drift är fyra procent av allt. Megastaden har blivit en liten kund.
- Det är en egenskap man kan vilja ha: *glesa världar är Meridians, trånga världar är fribyggarnas.* Men det
  ska vara ett val, inte något som händer.

**Ditt beslut om sigillet visar sig vara det som låter ekonomin växa över brytpunkten.** Utan osigillerad
energi hade världen blivit energifattig vid drygt tusen spelare.

## Fynd 2: Skördarna ger mycket mer malm än världen kan göra av med

| Samtidiga spelare | 0 | 50 | 500 | 1 500 | 5 000 |
|---|---|---|---|---|---|
| Malmbehov, alla avlopp (ton/dygn) | 3 200 | 3 400 | 4 600 | 7 500 | 18 500 |
| Kapacitet (skördare som inte går på energi) | 11 600 | 15 700 | 52 500 | 113 900 | 207 600 |
| Kapacitet / behov | 3,6× | 4,6× | 11× | 15× | 11× |

Överskottet står kvar mellan 6× och 23× vid 500 spelare när antagandena halveras och fördubblas. Orsaken går
inte att ställa in bort: **skördare arbetar dygnet runt, slitage uppstår bara när någon spelar.** Med
konceptets tak går det 11 skördartimmar på varje spelad timme, oavsett spelarantal. Varje spelad timme måste
alltså förbruka vad elva skördartimmar ger, annars blir det över.

Vad det betyder:

- **Bulkmalm blir nästan värdelös.** Priset faller mot vad det kostar att bryta och köra den. Konceptets
  mening om att bulk är "ryggraden i fraktjobben" och ger nybörjaren en inkomst håller inte som det står.
- **NPC-prospektörerna blir arbetslösa.** Vid noll spelare behövs 30 % av deras skördare. Redan vid 50 spelare
  behövs ingen, om spelare alltid går först. En NPC utan inkomst hamnar i fraktionens tjänstekontrakt, och
  kostnaden hamnar hos fraktionen.

Vad modellen inte fångar: den räknar malm som en enda vara. Konceptets sex materialegenskaper gör att bara en
liten del av fyndigheterna duger till en given sak, och den delen är knapp. Det mildrar problemet för
hantverket men inte för bulken.

## Fynd 3: Geografin bär 50 till ungefär 1 500 spelare

Tolv och en halv minut i 70 km/h är 14,6 km. Tre ekrar och en ring mellan navstäderna är 120 km huvudled.

| Samtidiga spelare | 0 | 50 | 500 | 1 500 | 5 000 |
|---|---|---|---|---|---|
| Möte på huvudled var | 61 s | 53 s | 25 s | 11 s | 4 s |
| Fordon per km huvudled | 0,8 | 1,0 | 2,1 | 4,6 | 13,4 |
| Närmaste spelare i vildmarken, radie 25 km | – | 5,0 km | 1,6 km | 0,9 km | 0,5 km |
| Skördare per km², radie 25 km | 0,3 | 0,4 | 1,4 | 3,5 | 11 |
| Närmaste spelare, radie 80 km | – | 16 km | 5,0 km | 2,9 km | 1,6 km |
| Skördare per km², radie 80 km | 0,03 | 0,04 | 0,13 | 0,34 | 1,1 |

- **I den tomma änden fungerar det.** Hundra NPC-åkare på lederna ger ett möte i minuten även utan spelare.
  Pulsådrorna lever.
- **Vid 500 är det tätt men rimligt**: ett fordon var tjugofemte sekund på huvudleden, en annan spelare inom
  en och en halv kilometer i vildmarken.
- **Vid 5 000 är huvudlederna en kö** (13 fordon per kilometer) och vildmarken en skog av skördare (11 per
  km², en var trehundrade meter). Den stillsamma vildmarken finns inte kvar.
- **En djupare vildmark löser hälften.** Med 80 km radie, drygt en timme från megastaden till kanten, är
  vildmarken vid 5 000 spelare lika gles som den är vid 500 med 25 km. Men huvudlederna är lika långa och lika
  fulla, och det behövs 11 000 platser för låggradigt bränsle där en liten värld har 1 000.

**Tre saker tar slut vid ungefär samma spelarantal**: megastadens energi (1 130), en fast patrullbudget (runt
1 000, fynd 5) och huvudledernas utrymme. Att de sammanfaller är delvis mina tal. Mönstret är strukturellt:
allt som megastaden tillhandahåller i en fast mängd ger en gräns när spelarna blir fler.

## Fynd 4: Megastaden har ett dödläge, och två regler tar bort det

Jag lät en blockad halvera leveranserna i trettio dagar och tömma megastadens kassa, och såg om handeln kom
tillbaka.

| Fall | Handel efter 100 dagar | Återhämtad |
|---|---|---|
| a) Alla intäkter beror på handeln | 0 % | aldrig |
| b) Som a, plus maktskifte med nytt kapital | 120 % | 9 dagar efter blockaden |
| c) Grundlast som täcker två tredjedelar av de fasta kostnaderna | 0 % | aldrig |
| d) Som c, plus maktskifte | 120 % | 9 dagar |
| e) Grundlast som täcker hela de fasta kostnaderna | 120 % | 4 dagar |

Spiralen ser ut så här: tom kassa, staden kan inte bjuda ett pris som bär leverantörernas kostnad, ingen
levererar, inga intäkter, kassan förblir tom. Simuleringen visar egentligen bara en olikhet:

> **Megastaden kommer tillbaka av egen kraft om och bara om dess intäkter som inte beror på handeln täcker dess
> fasta kostnader.**

Två tredjedelar räcker inte (fall c). Maktskiftet i konceptet fungerar (fall b och d), men bara om någon har
kapital att skjuta till och staden går med vinst i normalläget. Vid noll spelare finns ingen sådan köpare
utom de andra fraktionerna.

Skytteldagen är inte med i den här simuleringen. Min bedömning är att skeppet inte räddar en stad i det här
läget på egen hand, eftersom en stad utan handel inte har något att sälja till det.

## Fynd 5: De fredlösa tar inte över, men de kan försvinna

Förlust till fredlösa lag som andel av all handel, medel över de två sista årscyklerna:

| Fall | 0 | 50 | 500 | 1 500 | 5 000 |
|---|---|---|---|---|---|
| Fast patrullbudget, ingen reagerar | 0 % | 0 % | 0 % | 6,7 % | 14,9 % |
| Fast patrullbudget, världen svarar, de fredlösa kan gömma sig | 0 % | 0 % | 0 % | 1,2 % | 3,1 % |
| Patruller betalda med halva tullen, ingen reagerar | 9,6 % | 9,6 % | 9,6 % | 9,6 % | 9,6 % |
| Patruller betalda med halva tullen, svar, lätt jakt | 0 % | 0 % | 0 % | 0 % | 0 % |
| Patruller betalda med halva tullen, svar, de kan gömma sig | 1,7 % | 1,7 % | 1,7 % | 1,7 % | 1,7 % |

"Svar" är konceptets tre mekanismer: NPC-åkarnas riskminne, köpt eskort och skottpengar.

- **Med en fast patrullbudget finns inga fredlösa alls upp till 500 spelare.** Patrullerna är för starka för en
  så liten handel. Vid 5 000 utan motåtgärder tar de 15 % av handeln och är starka nog att hålla en nod 87 %
  av tiden. Trycket följer alltså inte spelarantalet på ett bra sätt.
- **Betalas patrullerna med en andel av tullen blir trycket detsamma vid alla spelarantal.** Det knyter också
  ihop med tullkriget: mer smuggling ger mindre tull, färre patruller och fler fredlösa.
- **Om jakten är lika lätt hur få de än är utrotas de.** Varje cell i skottpengar förstör då mer av de
  fredlösas kapital än en cell i byte bygger upp. Trycket försvinner helt.
- **Om få fredlösa är svåra att hitta lägger sig förlusten på ett par procent**, med en topp under
  sommardimman.
- **I inget fall där världen svarar blir de starka nog att ta en nod.** Konceptets "de tar plats" händer bara
  där ingen betalar för att stoppa dem.

## Fynd 6: Ett hot med hjärta överlever inte en månad över några hundra spelare

Bestånd efter två år (andel av fullt) och dagen då beståndet är under tio procent, så att hjärtat ligger
blottat:

| | 50 | 500 | 1 500 | 5 000 | Gräns |
|---|---|---|---|---|---|
| Verket, ett, 400 drönare | 79 %, aldrig | 8 %, dag 28 | 8 %, dag 6 | 7 %, dag 0 | N = 220 |
| Bon, sex om 300 djur | 95 %, aldrig | 50 %, aldrig | 8 %, dag 42 | 8 %, dag 6 | N = 630 |
| Bon, sextio (värld med 80 km radie) | 99 %, aldrig | 95 %, aldrig | 85 %, aldrig | 50 %, aldrig | N = 6 300 |

Gränsen är spelarantalet där efterfrågan på bytet (drönarkärnor, vävnad) överstiger det beståndet som mest kan
återväxa. Efterfrågan växer med spelarna, återväxten gör det inte.

- **Vid 50 spelare är Verket ett fast inslag i landskapet.** Ingen kommer åt det.
- **Vid 500 är det nedjagat på fyra veckor**, vid 1 500 på en vecka.
- **Ett pristak räddar inte hjärtat.** Om Skytteldagen säljer samma vara sätter importpriset ett golv för hur
  långt jakten lönar sig (8 % av beståndet i stället för 1 %), men golvet ligger under den nivå där hjärtat är
  blottat.
- **Antalet räddar.** Sextio bon i en stor värld klarar 5 000 spelare.

Med regeln "ett hjärta som tagits är taget" är allt unikt i en värld med 1 500 spelare borta den första veckan.

## Fynd 7: Handeln mellan världar jämnar ut priserna, och ingen värld töms

Två världar, två varor, ett skepp i veckan som flyttar gods från den billigare världen till den dyrare.

| Fall | Prisgap malm | Prisgap komponenter | Pengar A / B |
|---|---|---|---|
| A rik på malm, B på komponenter, stort lastrum | 100 % → 12 % | 100 % → 12 % | 0,99 / 1,01 |
| Samma, litet lastrum | 100 % → 163 % | 100 % → 11 % | 0,61 / 1,39 |
| B rikare på båda varorna | 100 % → 11 % | 100 % → 12 % | 0,46 / 1,54 |
| B rikare, men mest på komponenter | 41 % → 4 % | 158 % → 12 % | 0,45 / 1,55 |

- **Med stort lastrum faller prisgapet till fraktkostnaden** (12 %), och pengarna stannar jämnt fördelade.
- **Med litet lastrum jämnas bara den dyra varan ut.** Pengarna samlas i världen som säljer den, och den andra
  världens priser faller över hela linjen. Lastrummets storlek avgör alltså om det lönar sig för spelare att
  frakta själva: ett litet skepp lämnar stora marginaler åt dem.
- **En värld som är fattigare på allt töms inte.** Den förlorar ungefär hälften av sina pengar, sedan har dess
  priser fallit så långt att handeln stannar eller går åt andra hållet.

En sak modellen inte räknar på, och som är särskild för det här spelet: **pengarna är energi.** En värld som
förlorar hälften av sina celler har inte bara lägre priser, den har mindre att köra på, eftersom en skördare
drar lika många celler oavsett prisnivå. En värld med underskott betalar i praktiken med energi, och måste
kunna ladda den själv. Spelare som flyttar mellan världar är inte heller med.

## Fynd 8: Sparande är en kostnad, inte en fara

Pengar som läggs på hög måste laddas som energi som aldrig förbrukas. Sparar spelarna 10 % av sin omsättning
måste 7–9 % mer energi laddas. Vid 30 % är det 22–27 %, och brytpunkten i fynd 1 flyttas från 1 130 till 825
spelare. Högarna står still om löpande avgifter (hyra, licens, arrende) tar 0,2–0,5 % av förmögenheten per
dygn. Det finns ingen spiral här.

---

## Förslag till ändringar i konceptet

Tabellen är förslagen som de såg ut efter körningen. Vad som beslutades står i avsnittet *Beslut* nedanför.

| # | Förslag | Svarar på | Kostnad |
|---|---|---|---|
| 1 | **Ett tak per värld på omkring 1 000–1 500 samtidiga spelare. Fler spelare betyder fler planeter.** | Fynd 1, 3, 6 | "Alla spelarantal" gäller då klustret, inte den enskilda världen. |
| 2 | **Megastadens grundlast täcker dess egen fasta drift.** Geotermin och reaktorreserven räcker till patruller och grundindustri utan handel. | Fynd 4 | Megastaden kan inte svältas ut helt genom blockad. |
| 3 | **En köpare i sista hand vid konkurs.** Förslagsvis rederiet bakom Skytteldagens skepp, som tar över tillgångar ingen annan bjuder på. | Fynd 4 | En yttre aktör med kapital. Den finns redan i berättelsen. |
| 4 | **Patrullerna betalas med en andel av tullen.** | Fynd 5 | Ingen. Det knyter trycket till tullkriget. |
| 5 | **Få fredlösa är svåra att hitta.** Sundgillets hamnar gömmer dem, och jakten kräver spårning. | Fynd 5 | Prisjakt blir mer arbete, vilket konceptet redan vill. |
| 6 | **Skördarens avkastning bestäms av avloppen, inte tvärtom**, och bulken får avlopp som går dygnet runt: arrende betalt i malm, skördarens eget slitage, underhåll av murar och vägar. | Fynd 2 | Skördare ger mindre än man väntar sig av en maskin som går dygnet runt. |
| 7 | **"Spelare först" gäller kontrakt, inte NPC:ernas egna fyndigheter.** NPC-prospektörer har arrenden som spelare inte kan ta, och megastadens grundbehov är dimensionerat efter dem. | Fynd 2 | En del av marknaden är inte öppen för spelare. |
| 8 | **Ett hjärta nås bara i ett fönster**, på samma sätt som en belägring: Verkets kylcykel, vårfloden som blottar boets ingång. Mellan fönstren kan beståndet jagas men inte avslutas. | Fynd 6 | Ett hot går inte att avsluta när som helst. |
| 9 | **Antalet hot följer aktiviteten.** Fler skördare ger fler bon, mer trafik fler fredlösa, fler piratchip fler överskrivna. Maskinerna är undantaget och förblir sällsynta. | Fynd 6 | Ingen. Det står till största delen redan i avsnitt 12.5. |
| 10 | **Varje värld genereras med minst en sak den är bäst på i klustret, och med egna energikällor.** | Fynd 7 | En regel till i världsgenereringen. |

Förslag 1 är det som avgör mest. Tar du det faller flera av de andra problemen bort av sig själva, och resten
blir inställningar. Tar du det inte måste megastadens energi, patruller, leder och behov alla växa med
spelarantalet, och konceptets fasta geografi (en megastad, tre navstäder, en kvart emellan) måste ge vika.

## Beslut

Ägaren tog ställning till de tio förslagen. Besluten är införda i `spelkoncept.md`.

| # | Fråga | Beslut | Var i konceptet |
|---|---|---|---|
| 1 | Tak per värld | **Inget tak.** Världen växer med befolkningen: megastaden bygger ut och nya navstäder uppstår. | 1, 4.5 |
| 2 | Megastadens grundlast | Täcker hela grunddriften. | 8.3 |
| 3 | Konkurs utan köpare | Rederiet bakom Skytteldagen är köpare i sista hand. | 8.3 |
| 4 | Patruller | Betalas med en andel av tullen. | 9.2 |
| 5 | Fredlösa | Svåra att hitta när de är få. | 12.4 |
| 6 | Malmfloden | **Kassetterna sätter gränsen**: en skördare går ett till två dygn per laddning. | 5, 8.7 |
| 7 | NPC:ernas försörjning | Egna arrenden, och de som blir över byter yrke till tjänster. | 8.5 |
| 8 | Hjärtan | Nås bara i ett fönster. | 12.1, 12.5 |
| 9 | Antal hot | Följer aktiviteten, utom maskinerna. | 12.5 |
| 10 | Världarna | Varje värld har en exportfördel och egen energi. | 14 |

Två av besluten går utöver vad modellen har prövat:

- **Beslut 1 avviker från förslaget.** Modellen visar att fasta resurser ger en gräns vid ungefär tusen spelare.
  Beslutet tar bort gränsen genom att låta resurserna växa. Om megastaden och navstäderna hinner växa i takt
  med spelarna, och vad som händer under tiden, är inte räknat på. Det är punkt 13 i konceptets avsnitt 15.
- **Beslut 6 ändrar förutsättningen för fynd 2.** Med kassetter som räcker ett till två dygn följer utvinningen
  besöken i stället för antalet ägare, och de 11 skördartimmarna per spelad timme gäller inte längre. Hur stort
  överskottet blir då beror på hur ofta ägare laddar om, och det är inte räknat på.

En följd som jag fick avgöra själv: en skördare med tomma kassetter är strömlös, och konceptet lät allt som
stått strömlöst i 48 timmar på fri mark bli bärgningsgods. Jag har gett skördare som väntar på kassetter en
frist på två veckor, och ingen frist alls så länge arrendet är betalt. Ändra det om du tänkt annorlunda.

## Omräkning efter besluten

Tre saker var inte räknade efter besluten: en värld som växer (beslut 1, punkt 13), kassetterna (beslut 6) och
tre utvecklade världar i stället för två. De är räknade i [`ekonomimodell2.py`](ekonomimodell2.py), som läser
antagandena ur den första modellen. Utdata: [`utdata2.txt`](utdata2.txt). Alla nya tal är antaganden.

| Punkt | Svar efter omräkningen |
|---|---|
| 13. Världen växer med befolkningen | **Delvis.** Megastaden hinner med en tillväxt på omkring hundra samtidiga spelare i veckan. Växer världen fortare uppstår energibrist i månader. Ett bygge i taget är ett tak i förklädnad. |
| 2 och 3. Ekonomin och spelarantalen, med kassetter | **Håller.** Malmöverskottet minskar men försvinner inte. |
| 11. Flera världar hänger ihop, med tre världar | **Håller.** Ingen värld töms, och den glest befolkade världen blir rikast per spelare. |

### Fynd 9. Megastaden hinner med hundra nya spelare i veckan, inte fler

En värld går från 500 till 5 000 samtidiga spelare. Megastaden beslutar om ett nytt reaktorsteg när dess egen
energi är utnyttjad till 85 %. Ett steg ger 50 000 celler per dygn, kräver 20 000 ton och tar minst tre veckor.

| Tillväxt till 5 000 på | Dygn med energibrist | Största brist |
|---|---|---|
| 4 veckor | 261 | 68 % |
| 13 veckor | 254 | 52 % |
| 26 veckor | 232 | 30 % |
| 52 veckor | 0 | 0 % |

- Behovet växer med omkring 165 celler per dygn för varje ny samtidig spelare. Ett steg var tredje vecka räcker
  till ungefär hundra nya spelare i veckan.
- Det som begränsar är byggtiden och att megastaden bygger ett steg i taget. Materialet räcker: malmöverskottet
  fyller ett steg på några dygn. Med 60 dygns byggtid blir bristen 58 % och varar mer än ett år.
- Att megastaden beslutar tidigare eller ser framåt hjälper lite (232 dygn blir 196–211). Det ändrar inte
  takten.
- Spelarnas kraftverk kan inte fylla gapet. Geografin ger omkring tusen platser för låggradigt bränsle, och de
  täcker som mest 20 % av behovet. Nya navstäder som vidgar den brukade ytan hjälper, men inte nog.

**Vad det betyder:** Beslutet "inget tak" håller vid lugn tillväxt. Vid en rusning, till exempel en lansering,
får världen en energibrist på upp till två tredjedelar av behovet. Då stiger priset på celler, och den som har
ett kraftverk tjänar på det. Det kan vara en bra historia om den varar veckor, och en dålig om den varar ett år.

**Förslag:** Låt megastaden driva flera byggen samtidigt när bristen är stor, så att takten följer behovet. Ge
också spelare och fraktioner en väg att skynda på ett bygge med material och arbete, så att bristen blir något
att göra och inte något att vänta ut.

### Fynd 10. En utbyggd värld som krymper står med sex gånger för mycket energi

Efter utbyggnaden har megastaden omkring en miljon celler per dygn. Faller världen tillbaka till 1 000
samtidiga utnyttjas 15 %. Avsnitt 4.5 säger att världen kan krympa, men inte vad en reaktor som ingen behöver
kostar, eller vem som stänger den.

**Förslag:** Skriv ut att ett reaktorsteg kostar underhåll i delar och att megastaden lägger steg i malpåse
när de inte bär sig. Annars sjunker priset på celler mot noll i en värld som tappar spelare.

### Fynd 11. Kassetterna minskar malmfloden men stoppar den inte

En skördare går 1,5 dygn per laddning. Hur mycket som bryts beror på hur ofta ägaren kommer förbi:

| Ägaren besöker var | Drifttid | Malm, kapacitet mot behov (500 samtidiga) | (5 000 samtidiga) | Andel av ägarens speltid |
|---|---|---|---|---|
| 1,5 dygn | 100 % | 11,4 gånger | 23 gånger | 33 % |
| 3 dygn | 50 % | 6,8 gånger | 12 gånger | 17 % |
| 7 dygn | 21 % | 4,2 gånger | 5,3 gånger | 7 % |
| 14 dygn | 11 % | 3,2 gånger | 2,9 gånger | 4 % |

- Även om ägarna bara kommer varannan vecka finns tre gånger mer malmkapacitet än behov. Vid 500 spelare står
  NPC-prospektörernas skördare för det mesta av det.
- Att hålla 2,5 skördare i gång utan avbrott tar en tredjedel av en genomsnittlig ägares speltid. Det är inte
  närvaroplikt i regelns mening, eftersom inget förloras, men det är en syssla.
- Megastadens byggen (fynd 9) är ett nytt stort avlopp för malm. Ett steg kräver 20 000 ton, och en värld på
  väg mot 5 000 spelare behöver ett femtontal.

**Vad det betyder:** Beslutet gör det som var avsett. Överskottet som finns kvar är inget dödläge: det pressar
priset på bulkmalm, och det är megastadens byggen och spelarnas egna byggen som ska ta emot det.

### Fynd 12. Tre världar: ingen töms, och den glesa världen blir rikast per spelare

Tre världar med var sin exportfördel, ett skepp i veckan. Pengar per spelare efter trettio år, där 1,00 är
utgångsläget:

| Fördelning av spelarna | Största världen | Mellersta | Minsta |
|---|---|---|---|
| Lika | 1,00 | 1,00 | 1,00 |
| 60 / 30 / 10 % | 0,91–0,94 | 0,92–0,97 | 1,44–1,76 |
| 90 / 8 / 2 % | 0,95–0,97 | 0,98–1,39 | 1,51–2,61 |

- Ingen värld förlorar mer än en tiondel av sina pengar. I modellen med två världar förlorade den fattigare
  hälften. Med en exportfördel var är handeln ömsesidig.
- Den minsta världens specialvara är en bristvara i hela klustret, så de få som bor där får bra betalt.
  Ekonomin drar alltså själv spelare mot den glesa planeten. Det stöder beslutet att inte styra spelarna.
- Med litet lastrum ökar prisskillnaderna mellan världarna i stället för att minska. Lastrummet på
  Skytteldagens skepp avgör hur mycket det lönar sig att frakta själv.

### Fynd 13. Tre megastäder bär fler spelare, men bara om de sprider sig

En megastads egen energi räcker till omkring 1 130 samtidiga. Med tre megastäder och jämn fördelning behöver
ingen bygga ut förrän klustret har 3 400. Med 90 % på en planet når den sin gräns redan vid 1 260. En megastad
utan en enda spelare går runt: dess energibehov är 39 000 celler per dygn, och grundlasten täcker det.

### Vad som återstår efter omräkningen

| # | Fråga | Från |
|---|---|---|
| 1 | Ska megastaden kunna bygga flera steg samtidigt, och ska spelare kunna skynda på? | Fynd 9 |
| 2 | Vad kostar outnyttjad energi, och vem stänger en reaktor i en värld som krymper? | Fynd 10 |
| 3 | Är det avsett att full drift av skördarna tar en tredjedel av ägarens speltid? | Fynd 11 |
| 4 | Hur stort lastrum ska Skytteldagens skepp ha mot vad spelare fraktar själva? | Fynd 12 |

## Antaganden

De viktigaste. Alla står med kommentar överst i `ekonomimodell.py`.

| Antagande | Värde | Slutsatser som hänger på det |
|---|---|---|
| Konton per samtidig spelare, spelade timmar per dygn | 6 och 9 | Alla. Förhållandet 11 skördartimmar per spelad timme följer av de här två och konceptets tak. |
| Andel konton med skördare, skördare per ägare, andel i drift | 40 %, 2,5, 70 % | Fynd 2 och 3. |
| Energi per spelad timme | 12 celler | Fynd 1: brytpunkten går från 2 170 till 580 när talet går från 6 till 24. |
| Megastadens grundlast och högrena isotopplatser | 20 000 celler/dygn, 150 platser | Fynd 1. |
| Malm per skördare och dygn | 20 ton | Fynd 2: överskottet går från 6× till 23×. |
| NPC-aktörer | 300 prospektörer, 200 åkare, 100 övriga | Fynd 2 och 3. |
| Fart och restid | 70 km/h, 12,5 min | Fynd 3. |
| Fredlösas och hotens tillväxt, jaktens effektivitet | se koden | Fynd 5 och 6. Nivåerna är godtyckliga, trösklarna och riktningarna är det inte. |

## Begränsningar

- **Delarna är inte kopplade.** Fredlösas byte påverkar inte megastadens kassa, energibristen påverkar inte
  malmpriset. En sammanhängande simulering skulle kunna visa växelverkan som den här inte ser.
- **Megastaden är en enda kassa.** Konflikten mellan Meridian och Järnfacket, och möjligheten att den ena går
  omkull medan den andra är rik, är inte med.
- **Beteendereglerna är mina.** Hur leverantörer svarar på pris, hur jägare svarar på skottpengar och hur
  åkare svarar på risk är rimliga gissningar. Simuleringen i fynd 4 är byggd för att visa en olikhet och visar
  inget utöver den.
- **Malm är en vara.** Materialegenskaperna är inte med.
- **Spelares val är inte med**: vad som är roligt, vem som slutar när hen blir rånad, vem som flyttar till en
  annan värld. Det är punkt 4 i avsnitt 15 och går inte att räkna på.
- **Modellen är körd, inte granskad.** Jag hittade och rättade ett avrundningsfel i sökningen efter
  brytpunkten under arbetet. Ingen annan har läst koden.
